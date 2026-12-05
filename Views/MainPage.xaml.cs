using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Folder2Excel.Services;

namespace Folder2Excel.Views;

public sealed partial class MainPage : Page
{
    private readonly DriveDiscovery _driveDiscovery = new();

    public MainPage()
    {
        InitializeComponent();
        LoadDrives();
    }

    private void LoadDrives()
    {
        DriveList.ItemsSource = _driveDiscovery.GetDrives();
    }

    private void OnRefreshClicked(object sender, RoutedEventArgs e)
    {
        LoadDrives();
    }
}