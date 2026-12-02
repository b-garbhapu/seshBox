using System.IO;
using System.Net.Http;

namespace SeshBox.Models;

/// <summary>Downloads and caches official service favicons locally.</summary>
public static class IconCache
{
    private static readonly HttpClient Http = new();

    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "seshBox", "icons");

    public static string? TryGet(string id)
    {
        var file = Path.Combine(Dir, id + ".png");
        return File.Exists(file) ? file : null;
    }

    public static async Task<bool> EnsureAsync(ServiceEntry svc)
    {
        if (TryGet(svc.Id) != null) return true;
        try
        {
            var host = new Uri(svc.Url).Host;
            var bytes = await Http.GetByteArrayAsync(
                $"https://www.google.com/s2/favicons?domain={host}&sz=128");
            if (bytes.Length < 100) return false; // likely an empty/placeholder response

            Directory.CreateDirectory(Dir);
            await File.WriteAllBytesAsync(Path.Combine(Dir, svc.Id + ".png"), bytes);
            return true;
        }
        catch
        {
            return false; // offline or blocked: colored-initial tile remains
        }
    }
}
