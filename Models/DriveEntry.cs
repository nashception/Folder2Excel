using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using System.ComponentModel;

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
    private bool _selected;
    private ImageSource? _icon;
    private int _filesProcessed;
    private bool _isProcessed;
    private bool _isScanning;

    public string FilesProcessedDescription =>
        $"{FilesProcessed:N0} files found";
    public string ProcessingStatus =>
        IsProcessed ? "Completed" :
        IsScanning ? "Scanning" :
        "";
    public Brush ProcessingStatusBrush =>
        IsProcessed
            ? new SolidColorBrush(Colors.Green)
            : new SolidColorBrush(Colors.DodgerBlue);
    public Brush SelectionBackground =>
        Selected
            ? new SolidColorBrush(Colors.LightGray)
            : new SolidColorBrush(Colors.Transparent);

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
                return;

            _selected = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(Selected)));
            
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(SelectionBackground)));
        }
    }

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
                new PropertyChangedEventArgs(nameof(ProcessingStatusBrush)));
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

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(ProcessingStatusBrush)));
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