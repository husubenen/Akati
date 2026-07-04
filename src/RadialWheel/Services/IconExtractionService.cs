using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RadialWheel.Services;

public sealed class IconExtractionService : IDisposable
{
    private readonly Dictionary<string, BitmapSource> _cache = new(StringComparer.OrdinalIgnoreCase);
    private const int MaxCacheSize = 25;

    public BitmapSource? GetIcon(string path)
    {
        if (_cache.TryGetValue(path, out var cached))
            return cached;

        bool isDir = Directory.Exists(path);
        if (!isDir && !File.Exists(path))
            return null;

        try
        {
            var shfi = new NativeMethods.SHFILEINFO();
            uint flags = NativeMethods.SHGFI_ICON | NativeMethods.SHGFI_LARGEICON;
            uint attrs = isDir ? NativeMethods.FILE_ATTRIBUTE_DIRECTORY : 0;
            IntPtr result = NativeMethods.SHGetFileInfo(path, attrs, ref shfi, (uint)System.Runtime.InteropServices.Marshal.SizeOf(shfi), flags);

            if (result == IntPtr.Zero || shfi.hIcon == IntPtr.Zero)
                return null;

            var bitmapSource = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                shfi.hIcon,
                System.Windows.Int32Rect.Empty,
                BitmapSizeOptions.FromWidthAndHeight(32, 32));

            NativeMethods.DestroyIcon(shfi.hIcon);

            if (bitmapSource != null)
            {
                bitmapSource = ToMonochrome(bitmapSource);
                if (_cache.Count >= MaxCacheSize)
                {
                    var firstKey = _cache.Keys.First();
                    _cache.Remove(firstKey);
                }
                _cache[path] = bitmapSource;
            }

            return bitmapSource;
        }
        catch
        {
            return null;
        }
    }

    public void Preload(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            _ = GetIcon(path);
        }
    }

    public void ClearCache()
    {
        _cache.Clear();
    }

    private static BitmapSource ToMonochrome(BitmapSource source)
    {
        int w = source.PixelWidth, h = source.PixelHeight;
        int stride = w * 4;
        var pixels = new byte[stride * h];
        source.CopyPixels(pixels, stride, 0);

        var outPixels = new byte[stride * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * stride + x * 4;
                byte b = pixels[i], g = pixels[i + 1], r = pixels[i + 2], a = pixels[i + 3];

                // Use original alpha + luminance to create silhouette
                double lum = 0.299 * r + 0.587 * g + 0.114 * b;
                double alpha = a / 255.0;

                // Map to clean white-on-transparent silhouette
                // Brighten icon, preserve shape via alpha
                double targetAlpha = alpha * (0.3 + 0.7 * (lum / 255.0));
                byte finalA = (byte)(targetAlpha * (lum > 20 ? 255 : lum * 12.7));

                outPixels[i] = 0xE0;     // B
                outPixels[i + 1] = 0xE0; // G
                outPixels[i + 2] = 0xE0; // R
                outPixels[i + 3] = finalA; // A
            }
        }

        var result = new WriteableBitmap(w, h, source.DpiX, source.DpiY, PixelFormats.Bgra32, null);
        result.WritePixels(new System.Windows.Int32Rect(0, 0, w, h), outPixels, stride, 0);
        result.Freeze();
        return result;
    }

    public void Dispose()
    {
        _cache.Clear();
    }
}
