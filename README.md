# Kinetic Lyrics for Windows

Run Il-Kikkinu's animated lyrics behind the desktop icons on your primary Windows monitor. The Windows host reads the active Windows media session for the song, artwork and playback time. It feeds the original web wallpaper a local spectrum from your speakers for the beat effects. Steam, Wallpaper Engine and KDE are unnecessary.

## Start on Windows

Use 64-bit Intel or AMD Windows 10 (1809 or newer) or Windows 11 with the Microsoft Edge WebView2 Runtime installed. Run as your usual desktop user. Setup uses Windows PowerShell 5.1 and the built-in .NET Framework compiler.

1. Download the [repository ZIP](https://github.com/aetherx0/test/archive/refs/heads/main.zip) and choose **Extract All**.
2. Open the extracted folder and double-click **Start.cmd**. The first launch downloads Microsoft's WebView2 SDK libraries from NuGet and the original wallpaper HTML from GitHub, then builds the Windows host. Keep the extracted folder in a location where you can write files.
3. Start a song in the Spotify desktop app. When Windows reports the song and a lyrics provider has timestamps for it, the words follow playback. Try pausing or seeking. You can also use another player that publishes track information through Windows media controls.
4. Right-click **Kinetic Lyrics** in the notification area (the up arrow by the clock) to toggle **Low-power mode** or **Quit Kinetic Lyrics**. Low-power mode is on by default.

### Using PowerShell

If you have Git, run these commands from the folder where you want to keep the project.

```powershell
git clone https://github.com/aetherx0/test.git kinetic-lyrics-windows
cd kinetic-lyrics-windows
.\Start.cmd
```

On later launches, run `Start.cmd` from that same folder. To try it in a normal window, use `.\Start.cmd -Preview`. For a compile-only check use `.\Start.cmd -BuildOnly`.

## Troubleshooting

- **Only the clock appears.** Start playback and check that Windows media controls show the song title. Hover over the tray icon to see if Windows denied media access. Run the app in the same signed-in desktop session as the music player.
- **A title appears without lyrics.** Some players omit playback timing and some tracks have no synced lyrics. Try a different song in Spotify. New lyric lookups require internet access. The renderer contacts its upstream lyrics and music metadata providers using track information. The host processes speaker samples in memory on your PC.
- **The desktop stays blank or attachment fails.** Try `.\Start.cmd -Preview` to check the renderer separately. The desktop uses Explorer's wallpaper layer, which can differ between Windows builds. After restarting Explorer, quit and relaunch the wallpaper.
- **WebView2 startup error.** Install Microsoft's [Evergreen WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) for x64 and reopen the app.
- **First launch download fails.** Check that GitHub and NuGet are reachable and rerun the launcher. After setup, downloaded dependencies are cached in `build`. WebView2 keeps browser data and the low-power preference in `%LOCALAPPDATA%\KineticLyricsWindows`.

## Credits

**Il-Kikkinu** created the [original Kinetic Lyrics wallpaper](https://steamcommunity.com/sharedfiles/filedetails/?id=3837239839), its animation, layout and lyrics logic. The launcher retrieves the renderer from the [Tuarisss KDE port at a pinned revision](https://github.com/Tuarisss/kinetic-lyrics-kde/tree/f8b2f1677bffa01ba2f0d13aec0e018b7049de93/workshop). This repository adds the Windows host, media and audio integration, and launcher.
