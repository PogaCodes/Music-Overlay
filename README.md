# Music Overlay

A lightweight Windows 11 desktop wallpaper music widget with a refined glass interface. It reads the active Windows media session directly—no service API keys, accounts, or network calls.

## Features
- Live track title, artist, album, artwork, source app, playback state, and timeline.
- Play/pause, previous, and next controls.
- Lives on the Windows desktop wallpaper layer, behind desktop icons and normal application windows. It does not float over browser tabs or other app windows.
- Glass widget with drag-to-position, click-through behavior outside the widget, and a desktop-only window host.
- Compact and expanded layouts, artwork placement, six accent colors, opacity, width, and corner-radius controls.
- Settings and position persist in `%LOCALAPPDATA%\MusicOverlay\settings.json`.
- A three-dot menu provides personalization, position lock, position reset, and exit actions.
- Uses Windows Global System Media Transport Controls (GSMTC), so compatible browser playback and desktop players appear automatically.

## Install
Download **MusicOverlay-Setup.exe** from the latest [GitHub Release](https://github.com/PogaCodes/Music-Overlay/releases), run it, and optionally create a desktop shortcut. The installer is per-user and does not require administrator access. A portable ZIP is also published.

## Build from source
Requirements: Windows 11 (22H2 / build 22621 or newer) and .NET 8 SDK.
```powershell
dotnet restore .\MusicOverlay.sln
dotnet publish .\src\MusicOverlay\MusicOverlay.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\publish
```
GitHub Actions builds on every push/PR to `main`, and attaches both downloads to version-tagged releases (for example `v2.0.0`).

## Notes
- Playback controls depend on the capabilities exposed by the active media session.
- The widget requires Windows and a player/browser that publishes a Windows media session.
- If Explorer's wallpaper host is unavailable, the widget hides instead of appearing over another app.
- The published executable is self-contained and does not require users to install .NET separately.
