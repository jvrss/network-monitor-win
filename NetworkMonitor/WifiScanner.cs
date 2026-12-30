using ManagedNativeWifi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;

namespace NetworkMonitor;

public class WifiNetworkInfo : System.ComponentModel.INotifyPropertyChanged
{
    private static readonly SolidColorBrush BlueBadge = CreateFrozenBrush(Color.FromRgb(0x21, 0x96, 0xF3));
    private static readonly SolidColorBrush TealBadge = CreateFrozenBrush(Color.FromRgb(0x00, 0x96, 0x88));
    private static readonly SolidColorBrush PurpleBadge = CreateFrozenBrush(Color.FromRgb(0x9C, 0x27, 0xB0));

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var b = new SolidColorBrush(color);
        b.Freeze();
        return b;
    }

    public string Ssid { get; set; } = string.Empty;
    public int SignalQuality { get; set; } // 0 a 100 (%)
    public int Rssi { get; set; } // dBm (ex: -35)
    public int Channel { get; set; }
    public int Band { get; set; } // 2 = 2.4GHz, 5 = 5GHz, 6 = 6GHz
    public int Frequency { get; set; } // kHz (ex: 2437000)

    public string DisplaySsid => string.IsNullOrWhiteSpace(Ssid) ? "[Rede Oculta]" : Ssid;
    public double FrequencyMhz => Math.Round(Frequency / 1000.0, 1);
    public string DetailsText => $"Ch {Channel}  •  {Rssi} dBm";

    public string BandLabel => Band switch
    {
        6 => "6 GHz",
        5 => "5 GHz",
        _ => "2.4 GHz"
    };

    public string BandBadgeText => Band switch
    {
        6 => "6G",
        5 => "5G",
        _ => "2.4G"
    };

    public Brush BandBadgeBrush => Band switch
    {
        6 => PurpleBadge,
        5 => TealBadge,
        _ => BlueBadge
    };

    // Propriedades pré-computadas para renderização visual dos gráficos
    public Geometry? CurveGeometry { get; set; }
    public Brush StrokeBrush { get; set; } = Brushes.Gray;
    public Brush FillBrush { get; set; } = Brushes.Transparent;
    public double LabelLeft { get; set; }
    public double LabelTop { get; set; }
    public double PeakX { get; set; }
    public double PeakY { get; set; }

    private bool _isHighlighted;
    public bool IsHighlighted
    {
        get => _isHighlighted;
        set
        {
            if (_isHighlighted != value)
            {
                _isHighlighted = value;
                OnPropertyChanged(nameof(IsHighlighted));
            }
        }
    }

    private bool _isDimmed;
    public bool IsDimmed
    {
        get => _isDimmed;
        set
        {
            if (_isDimmed != value)
            {
                _isDimmed = value;
                OnPropertyChanged(nameof(IsDimmed));
            }
        }
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
}

public class WifiScanner
{
    // Força o Windows a fazer uma nova varredura (EnumerateBssNetworks apenas lê o cache do sistema)
    public Task RequestScanAsync() => NativeWifi.ScanNetworksAsync(TimeSpan.FromSeconds(10));

    public List<WifiNetworkInfo> GetAvailableNetworks()
    {
        var networks = new List<WifiNetworkInfo>();
        try
        {
            var bssNetworks = NativeWifi.EnumerateBssNetworks();
            
            foreach (var bss in bssNetworks)
            {
                // Detecção precisa de banda usando bss.Band e bss.Frequency
                int detectedBand = 2;
                if (bss.Band >= 5.9f || bss.Frequency >= 5925000)
                    detectedBand = 6;
                else if (bss.Band >= 4.9f || bss.Frequency >= 4900000)
                    detectedBand = 5;
                else
                    detectedBand = 2;

                string ssid = bss.Ssid.ToString();

                // Procura duplicados na mesma banda, canal e SSID
                var existing = networks.FirstOrDefault(n => n.Ssid == ssid && n.Channel == bss.Channel && n.Band == detectedBand);
                if (existing == null)
                {
                    networks.Add(new WifiNetworkInfo
                    {
                        Ssid = ssid,
                        SignalQuality = bss.LinkQuality,
                        Rssi = bss.Rssi,
                        Channel = bss.Channel,
                        Band = detectedBand,
                        Frequency = bss.Frequency
                    });
                }
                else
                {
                    // Mantém o sinal mais forte se houver repetidores/múltiplos BSSIDs
                    if (bss.Rssi > existing.Rssi || bss.LinkQuality > existing.SignalQuality)
                    {
                        existing.SignalQuality = bss.LinkQuality;
                        existing.Rssi = bss.Rssi;
                        existing.Frequency = bss.Frequency;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro no scan Wi-Fi: {ex.Message}");
        }
        return networks;
    }
}
