namespace SeshBox.Models;

public static class Catalog
{
    public static readonly List<ServiceEntry> All = new()
    {
        new ServiceEntry { Id = "netflix",     Name = "Netflix",      Url = "https://www.netflix.com",        ColorHex = "#E50914", Label = "N" },
        new ServiceEntry { Id = "disneyplus",  Name = "Disney+",      Url = "https://www.disneyplus.com",     ColorHex = "#113CCF", Label = "D+" },
        new ServiceEntry { Id = "primevideo",  Name = "Prime Video",  Url = "https://www.primevideo.com",     ColorHex = "#00A8E1", Label = "PV" },
        new ServiceEntry { Id = "appletv",     Name = "Apple TV+",    Url = "https://tv.apple.com",           ColorHex = "#2C2C2E", Label = "tv+" },
        new ServiceEntry { Id = "youtube",     Name = "YouTube",      Url = "https://www.youtube.com",        ColorHex = "#FF0000", Label = "YT" },
        new ServiceEntry { Id = "iplayer",     Name = "BBC iPlayer",  Url = "https://www.bbc.co.uk/iplayer",  ColorHex = "#FF4C98", Label = "iP" },
        new ServiceEntry { Id = "itvx",        Name = "ITVX",         Url = "https://www.itv.com",            ColorHex = "#102C3D", Label = "ITV" },
        new ServiceEntry { Id = "channel4",    Name = "Channel 4",    Url = "https://www.channel4.com",       ColorHex = "#1EDB8A", Label = "C4" },
        new ServiceEntry { Id = "now",         Name = "NOW",          Url = "https://www.nowtv.com",          ColorHex = "#00818A", Label = "NOW" },
        new ServiceEntry { Id = "paramount",   Name = "Paramount+",   Url = "https://www.paramountplus.com",  ColorHex = "#0064FF", Label = "P+" },
        new ServiceEntry { Id = "crunchyroll", Name = "Crunchyroll",  Url = "https://www.crunchyroll.com",    ColorHex = "#F47521", Label = "CR" },
        new ServiceEntry { Id = "twitch",      Name = "Twitch",       Url = "https://www.twitch.tv",          ColorHex = "#9146FF", Label = "TW" },
    };

    /// <summary>Services enabled on first run.</summary>
    public static readonly string[] DefaultIds = { "netflix", "disneyplus", "primevideo" };
}
