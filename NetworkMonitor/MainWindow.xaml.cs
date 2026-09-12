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