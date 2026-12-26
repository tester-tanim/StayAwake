<div align="center">

# ☕ Stay Awake

**Keep your PC awake for as long as you need, without touching your power settings.**

![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D4?style=for-the-badge)
![Language](https://img.shields.io/badge/C%23-.NET%20Framework%204.x-512BD4?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-121214?style=for-the-badge)
![Made by](https://img.shields.io/badge/Made%20by-Tanim-D71921?style=for-the-badge)

<img src="screenshot.png" alt="Stay Awake window with a countdown running" width="300">

</div>

---

## ✨ Features

- ⏱️ **Presets:** 15m, 30m, 45m, 1h or ∞
- ☕ **Coffee cup display:** the cup drains as time runs out, with a dot-matrix countdown
- 🖱️ **Tray control:** left-click the icon to start or stop, right-click for settings
- ⌨️ **Global hotkey:** `Ctrl + Alt + C` from any app
- ➕ **Extend:** add 5 minutes to a running timer
- 🔒 **Stops on lock or sleep**
- 🔋 **Low battery cutoff:** off, 10%, 15% or 20%
- 📌 **Keep on top** and **Start with Windows** options
- 🔐 **Offline:** no ads, no analytics, no network code

## 🚀 Getting started

1. Download and extract `StayAwake-Windows.zip`.
2. Double-click `StayAwake.exe`. There is no installer.
3. Click the cup.

> [!NOTE]
> The app is unsigned, so Windows SmartScreen may warn you. Choose **More info → Run anyway**.

## 🎮 Controls

| Action | How |
|---|---|
| Start / stop | Click the cup, left-click the tray icon, `Space`, `Enter` or `Ctrl + Alt + C` |
| Change preset | Click a preset, scroll the mouse wheel or press `←` `→` |
| Add 5 minutes | **+5 MIN** button or tray menu |
| Settings | Right-click the window or tray icon |
| Hide to tray | Close the window or press `Esc` |
| Quit | Tray menu → **Exit** |

**Defaults:** 15 minutes, stop on lock **on**, battery cutoff **15%** (applies only when unplugged).

## 🔍 Check that it works

Start a session, then run this in an **administrator** terminal:

```bat
powercfg /requests
```

`StayAwake.exe` should be listed under **DISPLAY** and **SYSTEM**, and disappear after you stop.

## 🛠️ Build from source

Double-click `build.bat`. It uses the C# compiler included with Windows, so you don't need Visual Studio.

```
StayAwake.cs          Window, tray icon and Windows integration
Session.cs            Timer and battery rules
tests/SessionTests.cs Tests for Session.cs
build.bat             Build script
```

## ⚠️ Limitations

- It can't block sleep if you close the laptop lid or choose **Sleep** yourself.
- Company group policies may still lock your screen.

## 🗑️ Uninstall

Turn off **Start with Windows**, choose **Exit**, then delete the folder. Saved settings are in the registry at `HKEY_CURRENT_USER\Software\StayAwake`.

## 🙏 Credits

Windows version **made by Tanim**.

Based on [Caffeine for Android](https://github.com/MrSIHAB/caffeine) by **Shoaib Hossain** ([@MrSIHAB](https://github.com/MrSIHAB)).

## 📄 License

MIT. See [`license.txt`](license.txt).
