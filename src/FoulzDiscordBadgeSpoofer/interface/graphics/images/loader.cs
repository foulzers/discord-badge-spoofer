using System.Collections.Generic;
using System.Net.Http;
using System.Windows.Media.Imaging;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Images;

public static class loader
{
    private static readonly HttpClient Http = new()
    {
        Timeout = System.TimeSpan.FromSeconds(20)
    };

    private static readonly Dictionary<string, BitmapSource> Cache = new();

    public static async System.Threading.Tasks.Task<BitmapSource?> load(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (Cache.TryGetValue(url, out var cached)) return cached;

        try
        {
            var bytes = await Http.GetByteArrayAsync(url);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new System.IO.MemoryStream(bytes);
            image.EndInit();
            image.Freeze();
            Cache[url] = image;
            return image;
        }
        catch
        {
            return null;
        }
    }
}
