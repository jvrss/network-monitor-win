using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Media;

namespace NetworkMonitor;

/// <summary>
/// Agrupa todos os pontos de acesso/bandas que anunciam o mesmo SSID.
/// </summary>
public class SsidGroup : INotifyPropertyChanged
{
    public SsidGroup(string ssid, IEnumerable<WifiNetworkInfo> networks)
    {
        Ssid = ssid;
        Networks = networks
            .OrderBy(n => n.Band)
            .ThenByDescending(n => n.SignalQuality)
            .ToList();
    }

    public string Ssid { get; }
    public List<WifiNetworkInfo> Networks { get; }

    public string DisplaySsid => string.IsNullOrWhiteSpace(Ssid) ? "[Rede Oculta]" : Ssid;
    public WifiNetworkInfo Best => Networks.OrderByDescending(n => n.SignalQuality).First();
    public int BestSignalQuality => Best.SignalQuality;
    public Brush StrokeBrush => Best.StrokeBrush;

    public string SummaryText
    {
        get
        {
            var bands = string.Join(" / ", Networks.Select(n => n.BandLabel).Distinct());
            var count = Networks.Count == 1 ? "1 sinal" : $"{Networks.Count} sinais";
            return $"{count}  •  {bands}";
        }
    }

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

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
