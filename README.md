# Music Overlay

A lightweight, always-on-top Windows 11 music widget with a refined glass interface. It reads the active Windows media session directly—no service API keys, accounts, or network calls.

## Features
- Live track title, artist, album, artwork, source app, playback state, and timeline.
- Play/pause, previous, and next controls.
- Floating glass UI with drag-to-position, lock, and click-through behavior outside the widget.
- Compact and expanded layouts, artwork placement, six accent colors, opacity, width, and corner-radius controls.
- Settings and position persist in `%LOCALAPPDATA%\MusicOverlay\settings.json`.
- Uses Windows Global System Media Transport Controls (GSMTC), so compatible browser tabs and desktop players appear automatically.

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
- The published executable is self-contained and does not require users to install .NET separately.
