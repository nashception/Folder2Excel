
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace Folder2Excel.Services;

public sealed class DriveIconService
{
    private const uint ShgfiIcon = 0x000000100;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShellFileInfo
    {
        public IntPtr Icon;
        public int IconIndex;
        public uint Attributes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DisplayName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string TypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(
        string path,
        uint fileAttributes,
        out ShellFileInfo fileInfo,
        uint fileInfoSize,
        uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    public async Task<BitmapImage?> GetIconAsync(string drivePath)
    {
        var result = SHGetFileInfo(
            drivePath,
            0,
            out var info,
            (uint)Marshal.SizeOf<ShellFileInfo>(),
            ShgfiIcon);

        if (result == IntPtr.Zero || info.Icon == IntPtr.Zero)
            return null;

        try
        {
            using var icon = Icon.FromHandle(info.Icon);
            using var bitmap = icon.ToBitmap();
            using var memoryStream = new MemoryStream();

            bitmap.Save(memoryStream, ImageFormat.Png);

            using var stream = new InMemoryRandomAccessStream();
            using var writer = new DataWriter(stream);

            writer.WriteBytes(memoryStream.ToArray());
            await writer.StoreAsync();
            await writer.FlushAsync();

            stream.Seek(0);

            var image = new BitmapImage();
            await image.SetSourceAsync(stream);

            return image;
        }
        finally
        {
            DestroyIcon(info.Icon);
        }
    }
}
