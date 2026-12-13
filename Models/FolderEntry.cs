using System.ComponentModel;

namespace Folder2Excel.Models;

public sealed class FolderEntry : INotifyPropertyChanged
{
    private bool _isSelected;

    public DriveEntry Drive { get; }
    public string Name { get; }
    public string Path { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public FolderEntry(DriveEntry drive, string name, string path)
    {
        Drive = drive;
        Name = name;
        Path = path;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}