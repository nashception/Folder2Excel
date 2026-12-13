using Windows.Storage;
using Folder2Excel.Models;
using Folder2Excel.Services;
using WinRT.Interop;

namespace Folder2Excel.Views;

public sealed partial class MainPage : Page
{
    private readonly DriveDiscovery _driveDiscovery = new();
    private IReadOnlyList<DriveEntry> _drives = [];
    private readonly FolderPickerService _folderPickerService = new();
    private readonly DriveScanner _driveScanner = new();
    private readonly ExcelExporter _excelExporter = new();
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly DriveIconService _driveIconService = new();
    private readonly FolderDiscovery _folderDiscovery = new();

    public MainPage()
    {
        InitializeComponent();
        _ = LoadDrivesAsync();
    }

    private async Task LoadDrivesAsync()
    {
        _drives = _driveDiscovery.GetDrives();
        DriveList.ItemsSource = _drives;

        await Task.WhenAll(_drives.Select(async drive =>
        {
            drive.Icon = await _driveIconService.GetIconAsync(drive.RootPath);
        }));

        UpdateSelectionButton();
    }

    private void LoadFolders()
    {
        foreach (var drive in _drives)
        {
            drive.Folders.Clear();

            if (!DriveList.SelectedItems.Contains(drive))
                continue;

            foreach (var folder in _folderDiscovery.GetFolders(drive))
            {
                drive.Folders.Add(folder);
            }
        }
    }

    private void OnCancelClicked(object sender, RoutedEventArgs e)
    {
        _cancellationTokenSource?.Cancel();
    }

    private void OnDriveSelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        UpdateSelectionButton();
        LoadFolders();
    }

    private async void OnGenerateClicked(object sender, RoutedEventArgs e)
    {
        var selectedDrives = DriveList.SelectedItems
            .Cast<DriveEntry>()
            .ToList();

        if (selectedDrives.Count == 0)
        {
            StatusText.Text = "Please select at least one drive.";
            return;
        }

        var selectedFolders = selectedDrives
            .SelectMany(drive => drive.Folders)
            .Where(folder => folder.IsSelected)
            .ToList();

        if (selectedFolders.Count == 0)
        {
            StatusText.Text = "Please select at least one folder.";
            return;
        }

        var window = ((App)Application.Current).MainWindow;
        var windowHandle = WindowNative.GetWindowHandle(window);

        StorageFolder? folder =
            await _folderPickerService.PickFolderAsync(windowHandle);

        if (folder is null)
            return;

        GenerateButton.IsEnabled = false;
        _cancellationTokenSource = new CancellationTokenSource();
        CancelButton.IsEnabled = true;

        var cancellationToken = _cancellationTokenSource.Token;
        ExportProgress.Value = 0;

        try
        {
            ExportProgress.IsIndeterminate = true;

            foreach (var selectedDrive in selectedDrives)
            {
                selectedDrive.FilesProcessed = 0;
                selectedDrive.IsProcessed = false;
                selectedDrive.IsScanning = true;
            }

            var tasks = selectedDrives.Select(drive =>
            {
                var progress = new Progress<int>(count => { drive.FilesProcessed = count; });

                return Task.Run(() =>
                {
                    var driveName = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                        ? drive.RootPath.TrimEnd(Path.DirectorySeparatorChar)
                        : drive.VolumeLabel;
                    driveName = string.Concat(
                        driveName.Select(c =>
                            Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

                    var outputPath = Path.Combine(
                        folder.Path,
                        $"{driveName}_Inventory.xlsx");

                    var files = new List<FileRecord>();

                    foreach (var selectedFolder in selectedFolders.Where(f => f.Drive == drive))
                    {
                        var folderFiles = _driveScanner.Scan(
                            selectedFolder.Path,
                            progress,
                            cancellationToken,
                            drive.RootPath,
                            files.Count);

                        files.AddRange(folderFiles);
                    }

                    cancellationToken.ThrowIfCancellationRequested();

                    return (Drive: drive, Count: files.Count, OutputPath: outputPath, Files: files);
                }, cancellationToken);
            }).ToList();

            var remainingDrives = selectedDrives.Count;
            StatusText.Text = $"Processing {remainingDrives} drives...";

            var results = await Task.WhenAll(
                tasks.Select(async task =>
                {
                    var result = await task;

                    result.Drive.IsScanning = false;
                    result.Drive.FilesProcessed = result.Count;
                    result.Drive.IsExporting = true;

                    await Task.Run(() =>
                        _excelExporter.Export(
                            result.OutputPath,
                            result.Drive.Name,
                            result.Files));

                    result.Drive.IsExporting = false;
                    result.Drive.IsProcessed = true;

                    remainingDrives--;

                    StatusText.Text = remainingDrives == 1
                        ? "Processing 1 drive..."
                        : $"Processing {remainingDrives} drives...";

                    return result;
                }));

            var totalFiles = results.Sum(result => result.Count);

            StatusText.Text =
                $"Exported {totalFiles:N0} files across {results.Length} drives.";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Export cancelled.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Export failed: {ex.Message}";
        }
        finally
        {
            ExportProgress.IsIndeterminate = false;
            ExportProgress.Value = 0;
            CancelButton.IsEnabled = false;
            GenerateButton.IsEnabled = true;

            foreach (var selectedDrive in selectedDrives)
            {
                selectedDrive.IsScanning = false;
            }

            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    private async void OnRefreshClicked(object sender, RoutedEventArgs e)
    {
        await LoadDrivesAsync();
    }

    private void OnSelectAllClicked(object sender, RoutedEventArgs e)
    {
        if (DriveList.SelectedItems.Count == _drives.Count)
        {
            DriveList.SelectedItems.Clear();
        }
        else
        {
            DriveList.SelectAll();
        }

        UpdateSelectionButton();
    }

    private void UpdateSelectionButton()
    {
        SelectAllButton.Content =
            _drives.Count > 0 && DriveList.SelectedItems.Count == _drives.Count
                ? "Deselect all"
                : "Select all";
    }
}