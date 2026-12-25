# Klik Keyboard

A small Windows app that plays a click sound whenever you press a key.

## Features

- English (default) and Indonesian interface.
- Optional sound effects for mouse clicks.
- 54 sounds across six categories, including 30 keyboard-switch sound profiles split into **Mechanical 1** and **Mechanical 2**.
- Volume control, system tray support, and an option to start with Windows.
- Settings are saved automatically. Sounds are synthesized by the app without audio files; switch sounds use different tone and resonance profiles rather than recordings of real switches.

## Download and install

### [⬇️ Download Klik Keyboard for Windows](https://github.com/abdhilmyy/klik_keyboard/releases/latest/download/KlikKeyboard-Setup-1.10.2.exe)

1. Download the installer.
2. Double-click `KlikKeyboard-Setup-1.10.2.exe`.
3. If Windows SmartScreen appears, click **More info**, then **Run anyway**.
4. Click **Next** / **Install** to finish.

The installer is per-user and does not require administrator access.

## Usage

Double-click the tray icon to open settings. Choose **Keyboard** for general keyboard sounds. Switch sounds are split into two smaller categories:

- **Mechanical 1:** Mechanical Blue, Red, Brown, Buckling Spring, Creamy Linear, Topre 45g, Cherry MX Black/Clear/Green/White/Silent Red/Silent Black/Speed Silver, Gateron Yellow Pro, and Gateron Milky Red.
- **Mechanical 2:** Gateron Baby Kangaroo, Kailh Box White/Jade/Red/Brown, Kailh Speed Copper, Outemu Blue, Razer Green/Yellow, Alps SKCM Blue, Zealios V2, Holy Panda, Logitech Romer-G Tactile, Wooting Lekker Linear, and Kailh Choc Red.

Choose a sound from the list below the category selector. Settings are saved automatically. The X button hides the window; to exit, right-click the tray icon and choose **Exit**.

## Build from source

Build on Windows with the C# compiler included with .NET Framework 4. To create an installer as well, install [NSIS](https://nsis.sourceforge.io). `build.bat` looks for `makensis` on `PATH` or in the standard NSIS installation directory.

1. Open the project folder on Windows.
2. Double-click `build.bat` and wait for it to finish.
3. The app is created at `build\KlikKeyboard.exe`. If NSIS is installed, the installer is created at `build\KlikKeyboard-Setup-1.10.2.exe`.

NSIS is optional if you only need the app executable. To update an existing installation, run the generated installer. If no installer was created, exit the running app and launch `build\KlikKeyboard.exe`.

## Privacy

The app uses global keyboard and mouse hooks only to detect key presses and mouse clicks. It does not store or transmit typed text. Antivirus software may flag the hooks because of how they work.

## License

The code is licensed under the MIT License; see `LICENSE`. The icon in `assets/` is not covered by this license.
