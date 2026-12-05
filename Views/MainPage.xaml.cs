using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Folder2Excel.Services;

namespace Folder2Excel.Views;

public sealed partial class MainPage : Page
{
    private readonly DriveDiscovery _driveDiscovery = new();
    private IReadOnlyList<Folder2Excel.Models.DriveEntry> _drives = [];

    public MainPage()
    {
        InitializeComponent();
        LoadDrives();
    }

    private void LoadDrives()
    {
        _drives = _driveDiscovery.GetDrives();
        DriveList.ItemsSource = _drives;
    }
    
    private void OnGenerateClicked(object sender, RoutedEventArgs e)
    {
        // Excel generation will be implemented next.
    }

    private void OnRefreshClicked(object sender, RoutedEventArgs e)
    {
        LoadDrives();
    }
    
    private void OnSelectAllClicked(object sender, RoutedEventArgs e)
    {
        foreach (var drive in _drives)
        {
            drive.Selected = true;
        }
    }
}