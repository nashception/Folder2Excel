using Windows.Storage;
using Windows.Storage.Pickers;

namespace Folder2Excel.Services;

public sealed class FolderPickerService
{
    public async Task<StorageFolder?> PickFolderAsync(IntPtr windowHandle)
    {
        var picker = new FolderPicker();

        picker.FileTypeFilter.Add("*");

        WinRT.Interop.InitializeWithWindow.Initialize(
            picker,
            windowHandle);

        return await picker.PickSingleFolderAsync();
    }
}