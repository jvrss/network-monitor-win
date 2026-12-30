using System.Windows;
using System.Windows.Input;

namespace NetworkMonitor;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            await vm.RefreshAsync();
        }
    }

    private void ListItem_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WifiNetworkInfo net && DataContext is MainViewModel vm)
        {
            vm.SetHoveredNetwork(net);
        }
    }

    private void ListItem_MouseLeave(object sender, MouseEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetHoveredNetwork(null);
        }
    }

    private void ListItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WifiNetworkInfo net && DataContext is MainViewModel vm)
        {
            vm.SelectedNetwork = (vm.SelectedNetwork == net) ? null : net;
        }
    }

    private void GroupHeader_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is SsidGroup group && DataContext is MainViewModel vm)
        {
            vm.SetHoveredSsid(group.Ssid);
        }
    }

    private void GroupHeader_MouseLeave(object sender, MouseEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetHoveredSsid(null);
        }
    }

    private void GroupHeader_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is SsidGroup group && DataContext is MainViewModel vm)
        {
            vm.SelectedSsid = (vm.SelectedSsid == group.Ssid) ? null : group.Ssid;
        }
    }

    private void GraphItem_MouseEnter(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WifiNetworkInfo net && DataContext is MainViewModel vm)
        {
            vm.SetHoveredNetwork(net);
        }
    }

    private void GraphItem_MouseLeave(object sender, MouseEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SetHoveredNetwork(null);
        }
    }

    private void GraphItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is WifiNetworkInfo net && DataContext is MainViewModel vm)
        {
            vm.SelectedNetwork = (vm.SelectedNetwork == net) ? null : net;
        }
    }
}