using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace NetworkMonitor;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly WifiScanner _scanner = new();
    private readonly DispatcherTimer _timer;
    private bool _isScanning;

    public ObservableCollection<WifiNetworkInfo> Networks { get; } = new();
    public ObservableCollection<WifiNetworkInfo> Networks24 { get; } = new();
    public ObservableCollection<WifiNetworkInfo> Networks5 { get; } = new();
    public ObservableCollection<WifiNetworkInfo> Networks6 { get; } = new();

    private string _statusText = "Monitorando Redes Wi-Fi...";
    public string StatusText
    {
        get => _statusText;
        set
        {
            if (_statusText != value)
            {
                _statusText = value;
                OnPropertyChanged(nameof(StatusText));
            }
        }
    }

    private WifiNetworkInfo? _selectedNetwork;
    public WifiNetworkInfo? SelectedNetwork
    {
        get => _selectedNetwork;
        set
        {
            if (_selectedNetwork != value)
            {
                _selectedNetwork = value;
                OnPropertyChanged(nameof(SelectedNetwork));
                UpdateHighlightStates();
            }
        }
    }

    private WifiNetworkInfo? _hoveredNetwork;
    public WifiNetworkInfo? HoveredNetwork
    {
        get => _hoveredNetwork;
        set
        {
            if (_hoveredNetwork != value)
            {
                _hoveredNetwork = value;
                OnPropertyChanged(nameof(HoveredNetwork));
                UpdateHighlightStates();
            }
        }
    }

    public void SetHoveredNetwork(WifiNetworkInfo? net)
    {
        HoveredNetwork = net;
    }

    public void UpdateHighlightStates()
    {
        var active = _hoveredNetwork ?? _selectedNetwork;

        foreach (var net in Networks)
        {
            if (active == null)
            {
                net.IsHighlighted = false;
                net.IsDimmed = false;
            }
            else
            {
                bool isMatch = net == active ||
                    (net.Ssid == active.Ssid && net.Band == active.Band && net.Channel == active.Channel);
                net.IsHighlighted = isMatch;
                net.IsDimmed = !isMatch;
            }
        }
    }

    public MainViewModel()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += async (s, e) => await UpdateNetworksAsync();
        _timer.Start();

        // Scan inicial imediato
        _ = UpdateNetworksAsync();
    }

    private async Task UpdateNetworksAsync()
    {
        if (_isScanning) return;
        _isScanning = true;

        try
        {
            var rawList = await Task.Run(() => _scanner.GetAvailableNetworks());

            foreach (var net in rawList)
            {
                WifiGraphHelper.UpdateGraphProperties(net);
            }

            // Preserva rede selecionada/hovered entre atualizações
            var active = _hoveredNetwork ?? _selectedNetwork;
            if (active != null)
            {
                var matchingSelected = _selectedNetwork == null ? null :
                    rawList.FirstOrDefault(n => n.Ssid == _selectedNetwork.Ssid && n.Band == _selectedNetwork.Band && n.Channel == _selectedNetwork.Channel);
                var matchingHovered = _hoveredNetwork == null ? null :
                    rawList.FirstOrDefault(n => n.Ssid == _hoveredNetwork.Ssid && n.Band == _hoveredNetwork.Band && n.Channel == _hoveredNetwork.Channel);

                _selectedNetwork = matchingSelected;
                _hoveredNetwork = matchingHovered;

                var currentActive = _hoveredNetwork ?? _selectedNetwork;
                foreach (var net in rawList)
                {
                    if (currentActive == null)
                    {
                        net.IsHighlighted = false;
                        net.IsDimmed = false;
                    }
                    else
                    {
                        bool isMatch = net == currentActive ||
                            (net.Ssid == currentActive.Ssid && net.Band == currentActive.Band && net.Channel == currentActive.Channel);
                        net.IsHighlighted = isMatch;
                        net.IsDimmed = !isMatch;
                    }
                }
            }

            var orderedAll = rawList.OrderBy(n => n.Band).ThenBy(n => n.Channel).ToList();
            var list24 = rawList.Where(n => n.Band == 2).OrderBy(n => n.Channel).ToList();
            var list5 = rawList.Where(n => n.Band == 5).OrderBy(n => n.Channel).ToList();
            var list6 = rawList.Where(n => n.Band == 6).OrderBy(n => n.Channel).ToList();

            SyncCollection(Networks, orderedAll);
            SyncCollection(Networks24, list24);
            SyncCollection(Networks5, list5);
            SyncCollection(Networks6, list6);

            StatusText = $"Monitorando Redes Wi-Fi ({orderedAll.Count} redes detectadas)";
            OnPropertyChanged(nameof(Networks));
            OnPropertyChanged(nameof(SelectedNetwork));
        }
        catch (Exception ex)
        {
            StatusText = $"Erro no scan: {ex.Message}";
        }
        finally
        {
            _isScanning = false;
        }
    }

    private static void SyncCollection(ObservableCollection<WifiNetworkInfo> target, List<WifiNetworkInfo> source)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add(item);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
