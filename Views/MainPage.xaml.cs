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
    private readonly DriveScanner _driveScanner = new();
    private readonly ExcelExporter _excelExporter = new();

    public MainPage()
    {
        InitializeComponent();
        LoadDrives();
    }

    private void LoadDrives()
    {
        _drives = _driveDiscovery.GetDrives();
        DriveList.ItemsSource = _drives;
        UpdateSelectionButton();
    }

    private void OnDriveSelectionChanged(object sender, RoutedEventArgs e)
    {
        UpdateSelectionButton();
    }

    private async void OnGenerateClicked(object sender, RoutedEventArgs e)
    {
        var selectedDrives = _drives
            .Where(drive => drive.Selected)
            .ToList();

        if (selectedDrives.Count == 0)
        {
            StatusText.Text = "Please select at least one drive.";
            return;
        }

        var window = ((App)Application.Current).MainWindow;
        var windowHandle = WindowNative.GetWindowHandle(window);

        StorageFolder? folder =
            await _folderPickerService.PickFolderAsync(windowHandle);

        if (folder is null)
            return;

        GenerateButton.IsEnabled = false;
        ExportProgress.Value = 0;

        try
        {
            foreach (var drive in selectedDrives)
            {
                StatusText.Text = $"Processing {drive.Name}...";

                var driveName = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                    ? drive.RootPath.TrimEnd(Path.DirectorySeparatorChar)
                    : drive.VolumeLabel;

                var outputPath = Path.Combine(
                    folder.Path,
                    $"{driveName}_Inventory.xlsx");

                ExportProgress.IsIndeterminate = true;

                var progress = new Progress<int>(count =>
                {
                    StatusText.Text = $"Processing {drive.Name} — {count:N0} files found...";
                });

                var fileCount = await Task.Run(() =>
                {
                    var files = _driveScanner.Scan(drive.RootPath, progress).ToList();

                    _excelExporter.Export(
                        outputPath,
                        drive.Name,
                        files);

                    return files.Count;
                });

                ExportProgress.IsIndeterminate = false;

                StatusText.Text = $"Exported {fileCount:N0} files from {drive.Name}.";
                ExportProgress.Value += 100.0 / selectedDrives.Count;
            }

            ExportProgress.Value = 100;
            StatusText.Text = "Export completed.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Export failed: {ex.Message}";
        }
        finally
        {
            GenerateButton.IsEnabled = true;
        }
    }

    private void OnRefreshClicked(object sender, RoutedEventArgs e)
    {
        LoadDrives();
    }

    private void OnSelectAllClicked(object sender, RoutedEventArgs e)
    {
        var selectAll = _drives.Any(drive => !drive.Selected);

        foreach (var drive in _drives)
        {
            drive.Selected = selectAll;
        }

        UpdateSelectionButton();
    }

    private void UpdateSelectionButton()
    {
        SelectAllButton.Content =
            _drives.All(drive => drive.Selected)
                ? "Deselect all"
                : "Select all";
    }
}