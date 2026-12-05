using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinRT.Interop;
using Windows.Storage;
using Folder2Excel.Services;

namespace Folder2Excel.Views;

public sealed partial class MainPage : Page
{
    private readonly DriveDiscovery _driveDiscovery = new();
    private IReadOnlyList<Folder2Excel.Models.DriveEntry> _drives = [];
    private readonly FolderPickerService _folderPickerService = new();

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
    
    private async void OnGenerateClicked(object sender, RoutedEventArgs e)
    {
        var window = ((App)Application.Current).MainWindow;
        var windowHandle = WindowNative.GetWindowHandle(window);

        StorageFolder? folder =
            await _folderPickerService.PickFolderAsync(windowHandle);

        if (folder is null)
            return;

        // We'll use this folder for the Excel files.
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