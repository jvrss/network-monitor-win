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
    public ObservableCollection<SsidGroup> SsidGroups { get; } = new();

    private bool _isGroupedBySsid;
    public bool IsGroupedBySsid
    {
        get => _isGroupedBySsid;
        set
        {
            if (_isGroupedBySsid != value)
            {
                _isGroupedBySsid = value;
                OnPropertyChanged(nameof(IsGroupedBySsid));
            }
        }
    }

    private bool _isRefreshing;
    public bool IsRefreshing
    {
        get => _isRefreshing;
        set
        {
            if (_isRefreshing != value)
            {
                _isRefreshing = value;
                OnPropertyChanged(nameof(IsRefreshing));
            }
        }
    }

    public async Task RefreshAsync()
    {
        if (IsRefreshing) return;
        IsRefreshing = true;
        StatusText = "Buscando redes Wi-Fi...";

        try
        {
            await _scanner.RequestScanAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao solicitar scan: {ex.Message}");
        }

        // Aguarda uma atualização periódica em andamento para não ser ignorado
        while (_isScanning)
        {
            await Task.Delay(50);
        }

        await UpdateNetworksAsync();
        IsRefreshing = false;
    }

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
                if (value != null && _selectedSsid != null)
                {
                    _selectedSsid = null;
                    OnPropertyChanged(nameof(SelectedSsid));
                }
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

    private string? _selectedSsid;
    public string? SelectedSsid
    {
        get => _selectedSsid;
        set
        {
            if (_selectedSsid != value)
            {
                _selectedSsid = value;
                if (value != null) _selectedNetwork = null;
                OnPropertyChanged(nameof(SelectedSsid));
                OnPropertyChanged(nameof(SelectedNetwork));
                UpdateHighlightStates();
            }
        }
    }

    private string? _hoveredSsid;

    public void SetHoveredSsid(string? ssid)
    {
        if (_hoveredSsid != ssid)
        {
            _hoveredSsid = ssid;
            UpdateHighlightStates();
        }
    }

    public void UpdateHighlightStates()
    {
        ApplyHighlight(Networks);
    }

    // Hover tem prioridade sobre seleção; um SSID ativo destaca todas as suas bandas/canais
    private void ApplyHighlight(IEnumerable<WifiNetworkInfo> networks)
    {
        WifiNetworkInfo? activeNet = _hoveredNetwork;
        string? activeSsid = activeNet == null ? _hoveredSsid : null;
        if (activeNet == null && activeSsid == null)
        {
            activeNet = _selectedNetwork;
            activeSsid = activeNet == null ? _selectedSsid : null;
        }

        foreach (var net in networks)
        {
            if (activeNet == null && activeSsid == null)
            {
                net.IsHighlighted = false;
                net.IsDimmed = false;
            }
            else
            {
                bool isMatch = activeSsid != null
                    ? net.Ssid == activeSsid
                    : net == activeNet ||
                      (net.Ssid == activeNet!.Ssid && net.Band == activeNet.Band && net.Channel == activeNet.Channel);
                net.IsHighlighted = isMatch;
                net.IsDimmed = !isMatch;
            }
        }

        foreach (var group in SsidGroups)
        {
            group.IsHighlighted = group.Networks.Any(n => n.IsHighlighted);
            group.IsDimmed = group.Networks.All(n => n.IsDimmed);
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
            if (_selectedNetwork != null)
                _selectedNetwork = rawList.FirstOrDefault(n => n.Ssid == _selectedNetwork.Ssid && n.Band == _selectedNetwork.Band && n.Channel == _selectedNetwork.Channel);
            if (_hoveredNetwork != null)
                _hoveredNetwork = rawList.FirstOrDefault(n => n.Ssid == _hoveredNetwork.Ssid && n.Band == _hoveredNetwork.Band && n.Channel == _hoveredNetwork.Channel);

            var groups = rawList
                .GroupBy(n => n.Ssid)
                .Select(g => new SsidGroup(g.Key, g))
                .OrderByDescending(g => g.BestSignalQuality)
                .ThenBy(g => g.DisplaySsid)
                .ToList();
            SsidGroups.Clear();
            foreach (var group in groups)
            {
                SsidGroups.Add(group);
            }

            ApplyHighlight(rawList);

            var orderedAll = rawList.OrderBy(n => n.Band).ThenBy(n => n.Channel).ToList();
            var list24 = rawList.Where(n => n.Band == 2).OrderBy(n => n.Channel).ToList();
            var list5 = rawList.Where(n => n.Band == 5).OrderBy(n => n.Channel).ToList();
            var list6 = rawList.Where(n => n.Band == 6).OrderBy(n => n.Channel).ToList();

            SyncCollection(Networks, orderedAll);
            SyncCollection(Networks24, list24);
            SyncCollection(Networks5, list5);
            SyncCollection(Networks6, list6);

            StatusText = $"Monitorando Redes Wi-Fi ({orderedAll.Count} redes detectadas, {groups.Count} SSIDs)";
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
