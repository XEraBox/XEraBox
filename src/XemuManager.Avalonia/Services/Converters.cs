using System.Collections.Concurrent;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace XemuManager.Ui.Services;

/// <summary>A cover file on disk becomes a picture. Small versions are kept, so scrolling stays smooth.</summary>
public class PathToBitmapConverter : IValueConverter
{
    public static readonly PathToBitmapConverter Instance = new();

    private static readonly ConcurrentDictionary<string, Bitmap?> Cache = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string { Length: > 0 } path)
            return null;

        // The cache key includes the time, so a changed cover is picked up
        // parameter "blur": a tiny version, which looks blurred once it is stretched; costs almost nothing to draw
        var width = parameter as string == "blur" ? 40 : 340;
        var key = path + "|" + width + "|" + (File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : 0);
        return Cache.GetOrAdd(key, _ => Load(path, width));
    }

    private static Bitmap? Load(string path, int width)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = Bitmap.DecodeToWidth(stream, width);
            // Some box arts come with white or black bands around them; the tiny background copy needs no trimming
            return width > 100 ? Trim(bitmap) : bitmap;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Cuts off plain bands (white, black, or transparent) around a picture, so every cover fills its frame.
    /// A band is a row or column where every pixel is nearly the same colour as the one at its start.
    /// At most a fifth is cut from each side, so a cover that really is plain is not eaten.
    /// </summary>
    private static unsafe Bitmap Trim(Bitmap bitmap)
    {
        var w = bitmap.PixelSize.Width;
        var h = bitmap.PixelSize.Height;
        var stride = w * 4;
        var data = new byte[stride * h];
        fixed (byte* p = data)
            bitmap.CopyPixels(new PixelRect(0, 0, w, h), (nint)p, data.Length, stride);

        bool Plain(int index, int count, Func<int, int, int> offset)
        {
            // Offset gives the byte position of pixel number i along the line
            int first = offset(index, 0);
            int a0 = data[first + 3];
            for (var i = 1; i < count; i++)
            {
                var at = offset(index, i);
                if (a0 < 16 && data[at + 3] < 16)
                    continue;
                if (Math.Abs(data[at] - data[first]) > 10 || Math.Abs(data[at + 1] - data[first + 1]) > 10
                    || Math.Abs(data[at + 2] - data[first + 2]) > 10 || Math.Abs(data[at + 3] - a0) > 20)
                    return false;
            }
            return true;
        }

        int Row(int y, int x) => y * stride + x * 4;
        int Column(int x, int y) => y * stride + x * 4;

        int top = 0, bottom = 0, left = 0, right = 0;
        var maxY = h / 5;
        var maxX = w / 5;
        while (top < maxY && Plain(top, w, Row)) top++;
        while (bottom < maxY && Plain(h - 1 - bottom, w, Row)) bottom++;
        while (left < maxX && Plain(left, h, Column)) left++;
        while (right < maxX && Plain(w - 1 - right, h, Column)) right++;

        // A thin plain edge is part of the picture; only real bands are cut
        if (top < 6) top = 0;
        if (bottom < 6) bottom = 0;
        if (left < 6) left = 0;
        if (right < 6) right = 0;
        if (top + bottom + left + right == 0)
            return bitmap;

        var nw = w - left - right;
        var nh = h - top - bottom;
        var result = new WriteableBitmap(new PixelSize(nw, nh), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var frame = result.Lock())
        {
            for (var y = 0; y < nh; y++)
                System.Runtime.InteropServices.Marshal.Copy(data, (y + top) * stride + left * 4,
                    frame.Address + y * frame.RowBytes, nw * 4);
        }
        bitmap.Dispose();
        return result;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}