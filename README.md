# Music Overlay

Music Overlay is a lightweight Windows 11 desktop wallpaper widget that reads the currently active Windows media session. It does not use a music-service API, require credentials, or provide simulated track data.

## Features

- Lives on the Windows desktop wallpaper layer, behind desktop icons and normal application windows. It does not float over browser tabs or other app windows.
- Reads title, artist, album, artwork, playback state, timeline, and source application from Windows Global System Media Transport Controls (GSMTC).
- Chooses a playing session when one is available and otherwise follows the current/available media session. Session changes are detected automatically.
- Play/pause, previous, and next controls use the selected Windows media session.
- Borderless glass widget. It can be moved by dragging, locked in place, and set to pass mouse input through when the pointer is outside the widget.
- A compact three-dot menu provides personalization, position lock, position reset, and exit actions.
- Remembers size, opacity, accent, corner rounding, layout, controls visibility, lock state, and screen position in `%LOCALAPPDATA%\\MusicOverlay\\settings.json`.
- Compact or expanded presentation, artwork on top or beside metadata, and a generated gradient fallback when no artwork is supplied.

The source badge uses the detected application name/initial. Windows provides a session's application model ID rather than a portable application-logo image, so this app does not download or invent logos.

## Requirements

- Windows 11 version 22H2 (build 22621) or newer.
- .NET 8 SDK and Visual Studio 2022 with the **.NET desktop development** workload, or the .NET 8 SDK alone.
- A player or browser that publishes a Windows media session. Browser playback support depends on that browser and site exposing a session to Windows.

## Build

From the repository root:

```powershell
dotnet restore .\\MusicOverlay.sln
dotnet build .\\MusicOverlay.sln -c Release
```

Or open `MusicOverlay.sln` in Visual Studio and build the `MusicOverlay` project. The project targets `net8.0-windows10.0.22621.0` and uses WPF plus the modern Windows SDK .NET projections package.

## Run

Launch `src\\MusicOverlay\\bin\\Release\\net8.0-windows10.0.19041.0\\MusicOverlay.exe`, or press **F5** in Visual Studio. Start playback in an application that publishes a Windows media session; the widget refreshes session metadata and progress automatically.

Use the three-dot menu to customize the widget, lock its position, reset its position, or exit. Drag its glass surface to move it when it is unlocked.

## Notes

- Playback control availability depends on the active player/session. Some applications do not implement every transport command.
- The application has no network access at runtime and makes no service API calls.
- The widget attaches to Explorer's desktop WorkerW host. If that desktop host is unavailable (for example, while Explorer is restarting), the widget hides and retries rather than appearing over another app.
- The widget intentionally passes mouse input through outside its bounds. Its short hit-test interval may cause a very brief interaction delay when first moving the pointer onto it.
- The UI and live GSMTC behavior require Windows; building from non-Windows systems is supported with `EnableWindowsTargeting`, but the application cannot be run there.
