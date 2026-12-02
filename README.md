# seshBox 🖥️▶

**All your streaming, in one box.**

seshBox is a lightweight Windows desktop app that brings Netflix, Disney+, Prime Video and any
other streaming service into a single window — a tile rail on the left, the service's full web
player on the right. Each service stays logged in and stays alive in the background, so switching
feels like switching tabs, not relaunching apps.

![seshBox logo](Assets/logo-256.png)

## Features

- **Service tile rail** — click a tile, the service loads in the right pane; switching back is
  instant (webviews are kept alive like browser tabs)
- **Persistent logins** — each service gets its own isolated browser profile; sign in once
- **Official service icons** — favicons are fetched once and cached locally, with colored-initial
  fallback tiles when offline
- **Inline "Add services" view** — no dialogs; pick from a built-in catalog (Netflix, Disney+,
  Prime Video, Apple TV+, YouTube, BBC iPlayer, ITVX, Channel 4, NOW, Paramount+, Crunchyroll,
  Twitch) or add any site by URL
- **Tile management** — right-click a tile to reload, reorder, or remove
- **Custom chrome** — borderless window with a slim dark title bar, custom minimize / maximize /
  close buttons; drag, Aero-snap and double-click-to-maximize all work
- **Proper fullscreen** — the player's fullscreen button takes over the entire screen (rail and
  title bar hide), and restores cleanly
- **DRM playback works** — the right pane is WebView2 (Edge Chromium), which ships Widevine, so
  Netflix/Disney+/Prime play exactly as they do in Edge

## Requirements

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (to build)
- Microsoft Edge WebView2 Runtime (preinstalled on Windows 11 and most Windows 10 machines)

## Build & run

```powershell
cd C:\Users\bhara\projects\seshBox
dotnet run            # build + run
# or run the built exe directly:
.\bin\Debug\net8.0-windows\SeshBox.exe
```

Tip: pin `SeshBox.exe` to the taskbar for everyday use.

## Publishing (share with others)

The Debug build above requires the .NET SDK on the machine. To produce a distributable build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Output: `bin\Release\net8.0-windows\win-x64\publish\SeshBox.exe` (~156 MB)

- **Single self-contained exe** — the .NET runtime is bundled, so the target machine needs
  nothing installed (WebView2 Runtime is preinstalled on Windows 11 and most Windows 10)
- **Portable** — no installer or admin rights needed; run it from anywhere
- Share only `SeshBox.exe`; the `.xml` and `.pdb` files alongside it are docs/debug symbols
- First launch on another machine may show a SmartScreen warning (the exe is unsigned) —
  **More info → Run anyway**
- Smaller alternative: drop `--self-contained true` for a ~2 MB build, but then the target
  machine must have the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
  installed

### Installer (setup.exe)

A proper per-user installer can be built with [Inno Setup](https://jrsoftware.org/isinfo.php)
(free; `winget install JRSoftware.InnoSetup`). After publishing (see above):

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" tools\installer.iss
```

Output: `dist\seshBox-setup.exe` (~47 MB, compressed). The installer:

- Installs to `%LOCALAPPDATA%\Programs\seshBox` — **no admin rights / UAC prompt needed**
- Creates a Start-menu entry, optional desktop shortcut, and a proper uninstaller
  (Settings → Apps)
- Uninstalling keeps user data (logins/settings), so reinstalling restores everything

## Project structure

```
seshBox/
├── App.xaml / App.xaml.cs        # Application resources (dark theme, button/input styles)
├── MainWindow.xaml / .xaml.cs    # Shell: title bar, tile rail, webview lifecycle,
│                                 #        fullscreen handling, inline Add-services panel
├── Models/
│   ├── ServiceEntry.cs           # Service model (tile brush, icon, active state)
│   ├── Catalog.cs                # Built-in service catalog + first-run defaults
│   ├── SettingsStore.cs          # Load/save settings JSON
│   └── IconCache.cs              # Downloads & caches official service favicons
├── Assets/
│   ├── logo.png                  # Master logo artwork (source of truth, 1024px)
│   ├── logo-256.png              # Generated — embedded in-app logo (title bar, start screen)
│   └── seshbox.ico               # Generated — multi-size app icon (exe, taskbar, Alt-Tab)
└── tools/
    ├── make-icons.ps1            # Icon pipeline (see below)
    └── installer.iss             # Inno Setup installer script
```

## Data locations

| What | Where |
|---|---|
| Settings (services, order) | `%APPDATA%\seshBox\settings.json` |
| Logins / cookies / browser profiles | `%LOCALAPPDATA%\seshBox\WebView2\` |
| Cached service icons | `%LOCALAPPDATA%\seshBox\icons\` |

Deleting these folders resets the app to first-run state.

## Icon pipeline

To change the app's logo, replace `Assets\logo.png` with new artwork (transparent **or**
white background — both handled), then:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-icons.ps1
dotnet build
```

The script:
1. Respects existing alpha, or keys a white background to transparency (un-blending edges)
2. Crops to the mark's bounding box and scales it full-bleed onto a 1024px canvas
3. Writes `logo-256.png` (embedded in-app) and `seshbox.ico` — 256px as PNG entry, small sizes
   (16–64px) as 32bpp BMP entries with alpha + AND mask so taskbar transparency renders correctly

If Windows shows a stale icon afterwards, run `ie4uinit.exe -show`; pinned shortcuts need
unpin → re-pin.

## Roadmap

- **MVP#2 — Home tile + universal search:** search once, see results across all your services
  (TMDB metadata), click a result to jump straight to that title in the right service
- **MVP#3 — Apple TV-style home screen:** trending rows, genre/language browsing, hero banners —
  filtered to the services you actually subscribe to

## Known limitations

- Playback quality matches the browser experience (e.g. Netflix caps browser playback at 1080p)
- No account-level "continue watching" — streaming services don't expose public APIs for it
