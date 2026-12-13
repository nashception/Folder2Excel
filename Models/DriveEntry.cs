using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.UI.Xaml.Media;

namespace Folder2Excel.Models;

public sealed class DriveEntry : INotifyPropertyChanged
{
    public string Name { get; init; } = string.Empty;
    public string RootPath { get; init; } = string.Empty;
    public string VolumeLabel { get; init; } = string.Empty;
    public string DriveFormat { get; init; } = string.Empty;
    public long TotalSize { get; init; }
    public long AvailableFreeSpace { get; init; }
    public DriveType DriveType { get; init; }
    public ObservableCollection<FolderEntry> Folders { get; } = [];

    public bool HasFolders => Folders.Count > 0;
    private ImageSource? _icon;
    private int _filesProcessed;
    private bool _isProcessed;
    private bool _isScanning;
    private bool _isExporting;

    public Visibility ExportingVisibility =>
        IsExporting ? Visibility.Visible : Visibility.Collapsed;

    public string FilesProcessedDescription =>
        $"{FilesProcessed:N0} files found";

    public string ProcessingStatus =>
        IsProcessed ? "Completed" :
        IsExporting ? "Exporting" :
        IsScanning ? "Scanning" : "";

    public Visibility FilesProcessedVisibility =>
        IsScanning || IsExporting || IsProcessed
            ? Visibility.Visible
            : Visibility.Collapsed;

    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(Icon)));
        }
    }

    public int FilesProcessed
    {
        get => _filesProcessed;
        set
        {
            _filesProcessed = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(FilesProcessed)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(FilesProcessedDescription)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(FilesProcessedVisibility)));
        }
    }

    public bool IsProcessed
    {
        get => _isProcessed;
        set
        {
            _isProcessed = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(IsProcessed)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(ProcessingStatus)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(FilesProcessedVisibility)));
        }
    }

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            _isScanning = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(IsScanning)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(ProcessingStatus)));
        }
    }

    public bool IsExporting
    {
        get => _isExporting;
        set
        {
            if (_isExporting == value)
                return;

            _isExporting = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(IsExporting)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(ExportingVisibility)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(ProcessingStatus)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(FilesProcessedVisibility)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public double UsedPercentage =>
        TotalSize > 0
            ? (double)(TotalSize - AvailableFreeSpace) / TotalSize * 100
            : 0;

    public string StorageDescription =>
        $"{AvailableFreeSpace / 1024d / 1024 / 1024:N1} GB free of " +
        $"{TotalSize / 1024d / 1024 / 1024:N1} GB";
}