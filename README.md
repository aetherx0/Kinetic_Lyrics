# 🎵 Kinetic Lyrics for Windows

Animated, synced song lyrics on your Windows desktop, behind your icons.
No Steam. No Wallpaper Engine. Just download, double-click, and play a song.

This is a standalone Windows port of the **Kinetic Lyrics** wallpaper. It uses the original wallpaper renderer and adds a small Windows app that shows it as a live wallpaper and feeds it your current Spotify song.

---

## ✨ What it does

- Shows **animated, synced lyrics** for the song playing in Spotify
- Runs **behind your desktop icons** like a live wallpaper
- Works **without Steam or Wallpaper Engine**
- Starts in **low-power mode** by default to go easy on your CPU and battery
- Lives in the **system tray**, so you can quit it any time

---

## 📋 What you need

| Requirement | Notes |
|---|---|
| Windows 10 or 11 | Windows 11 is recommended |
| Spotify desktop app | Needed to detect the current song and playback position |
| Internet connection | Only for the first launch, which downloads the renderer and libraries |
| Microsoft WebView2 | Built into Windows 11. The first launch installs the libraries it needs |

---

## 🚀 Quick start

### 1. Download

1. Click the green **Code** button at the top of this page.
2. Click **Download ZIP**.

### 2. Unblock and extract

1. Right-click the ZIP file and choose **Properties**.
2. Tick **Unblock** at the bottom and click **OK**.
3. Right-click the ZIP file again and choose **Extract All**.
4. Open the extracted folder (it may be called `test-main`). Keep going until you see `Start.cmd`.

> 💡 **Why unblock?** Windows marks files downloaded from the internet as untrusted. Unblocking the ZIP before extracting stops the "Unknown Publisher" warning.

### 3. Run

Double-click **`Start.cmd`**.

- If Windows shows a security warning, click **Run**. (The script isn't digitally signed, which is normal for GitHub projects.)
- The **first launch takes a few minutes**. It downloads the renderer and libraries, then builds the app. Keep the black window open until it finishes.

### 4. Play a song

Open **Spotify**, play a song, and show your desktop. The lyrics should start animating.

---

## 🎛️ Using it

| I want to... | Do this |
|---|---|
| **Quit** | Right-click the **Kinetic Lyrics** icon in the system tray (near the clock) and choose Quit |
| **Preview in a window** | Open PowerShell in the folder and run `.\Start.cmd -Preview` |
| **Launch with PowerShell** | `git clone https://github.com/aetherx0/test.git kinetic-lyrics-windows`, then `cd kinetic-lyrics-windows`, then `.\Start.cmd` |

> 💡 **Tip:** To open PowerShell in a folder, click the File Explorer address bar, type `powershell`, and press Enter.

---

## 🛠️ Troubleshooting

| Problem | Try this |
|---|---|
| **Security warning: "Publisher could not be verified"** | Click **Run**. To avoid it next time, unblock the ZIP before extracting (see step 2) |
| **Desktop stays blank** | Run `.\Start.cmd -Preview` to see it in a normal window. If the preview works, the issue is with attaching behind the desktop icons |
| **No lyrics appear** | Make sure Spotify is playing and not paused. Lyrics only show when the song has synced lyrics available |
| **Lyrics are out of sync** | Pause and resume the song, or skip to the next track |
| **Black window shows an error** | Read the red text. It usually says what failed, such as no internet or a failed download. Fix it, then run `Start.cmd` again |
| **First launch seems stuck** | It's probably still downloading. Give it a few minutes on a slow connection |
| **PowerShell says `git` is not recognized** | Install [Git for Windows](https://git-scm.com/download/win), or just use the **Download ZIP** method above |

Still stuck? [Open an issue](../../issues) and include the text from the black window.

---

## 🔍 How it works

1. **`Start.cmd`** is a small launcher that runs `Start.ps1` in PowerShell.
2. **`Start.ps1`** downloads the renderer and the Microsoft WebView2 libraries on first launch, then builds the app.
3. The app loads the **original Kinetic Lyrics renderer** in a WebView2 window and places it behind your desktop icons.
4. It reads the current song and playback position from Windows and passes them to the renderer so the lyrics stay in sync.

### Folder layout

```
Start.cmd     ← double-click this to launch
Start.ps1     ← setup and build script
src/          ← app source code
build/        ← build output
```

---

## 🔒 Is it safe?

The source code is in this repo, so you can read it before running anything. To check the scripts first, right-click `Start.cmd` or `Start.ps1`, choose **Open with → Notepad**, and look at what they download and where from.

The scripts run with `-ExecutionPolicy Bypass`. This applies to that one run only and does not change your system settings.

---

## 🙏 Credits

- **Kinetic Lyrics** wallpaper by **Il-Kikkinu**, on the [Steam Workshop](https://steamcommunity.com/app/431960/workshop/)
- **KDE Plasma port** by [Tuarisss](https://github.com/Tuarisss/kinetic-lyrics-kde), the source of the original wallpaper files
- **Windows port** by [aetherx0](https://github.com/aetherx0)

This is an unofficial fan port and is not affiliated with Spotify, Valve, or the original creator. All rights to the original wallpaper belong to its author. Check the original projects for their license terms before redistributing.
