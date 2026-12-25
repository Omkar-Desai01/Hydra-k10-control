# Hydra Control

A free, unofficial Windows app for the **Portronics Hydra 10** keyboard. Choose light effects with a click instead of cycling through them with Fn, remap keys, make shortcuts and test every key.

![The Lighting page](docs/images/lighting.png)

> [!WARNING]
> **Use lighting control at your own risk, and only with a Portronics Hydra 10.**
> It writes settings to the keyboard with commands Portronics has not published. Similar commands have permanently broken some other keyboards that use the same USB ID (`258A:0049`). The app has [several safety checks](#safety), but the risk is not zero. Lighting control stays off until you turn it on. Key rules and the key tester never write to the keyboard.

This is a community project. It is not made, supported or endorsed by Portronics.

## Features

- **Lighting:** 20 effects plus Off, 7 colours or multicolour, brightness and speed, with an on-screen preview. Your choice is saved in the keyboard, so you can close the app afterwards.
- **Keys and macros:** make a key or shortcut press another key, control media, type text, open an app or website, or do nothing.
- **Key tester:** the Hydra 10's 68 keys light up on screen as you press them.
- **Keyboard guide:** Fn shortcuts, battery lights and connection help in one place.
- **Private and small:** no account, no tracking, no installer, about 45 MB of memory.

## Screenshots

| Keys and macros | Key tester |
|---|---|
| ![Keys and macros page](docs/images/keys.png) | ![Key tester page](docs/images/tester.png) |
| **Keyboard guide** | **About and safety** |
| ![Keyboard guide page](docs/images/guide.png) | ![About and safety page](docs/images/about.png) |

## What you need

- 64-bit Windows 10 or 11
- A Portronics Hydra 10
- For lighting: the **USB cable**, with the switch on the back set to **Wired Mode**

| | USB cable | 2.4 GHz receiver | Bluetooth |
|---|---|---|---|
| Change lights from the app | Yes | No | No |
| Key rules and macros | Yes | Yes | Should work, not tested |
| Key tester | Yes | Yes | Should work, not tested |
| Battery percentage | No | No | If the keyboard reports it, not tested |

## Install

1. Open the [latest release](../../releases/latest) and download `HydraControl-v…-win-x64.zip`.
2. Right-click the zip, choose **Extract All**, and open the extracted folder.
3. Open `HydraControl.exe`. There is nothing to install.

Windows may say it does not recognise the app, because it is not code-signed. Only continue if you downloaded it from this repository's Releases page. You can check the download against `SHA256SUMS.txt`:

```powershell
Get-FileHash .\HydraControl-v1.0.0-win-x64.zip -Algorithm SHA256
```

You can also [build it yourself](#build-from-source).

## Quick start

1. Plug in the USB cable and set the switch on the back to **Wired Mode**.
2. On the **Lighting** page, click **Turn on lighting control...** and read the warning.
3. Choose an effect, colour, brightness and speed.
4. Click **Apply to keyboard** and wait for "Applied. The keyboard confirmed it."
5. Close the app if you only wanted to change the lights.

Key rules work only while the app is running. Minimize it to keep it near the clock.

The [user guide](docs/USER-GUIDE.md) explains every page and has troubleshooting help.

## Safety

Before changing any lights, the app:

- sends nothing until you have accepted the warning
- checks that the keyboard calls itself "Hydra 10", not just that its USB ID matches
- reads the current settings and stops if they are not exactly in the expected format
- saves a backup the first time it reads your keyboard

**Apply** then changes only the effect number and that effect's colour, brightness and speed. The app reads the settings back to confirm.

**These checks cannot guarantee safety.** Lighting has been used on one real Hydra 10. Another production batch could behave differently. The backup can undo lighting changes, but it cannot revive a keyboard that has stopped responding.

## Privacy

- Key rules need to see key presses while the app is running. They are never saved or sent anywhere.
- The app does not go online. An "Open" rule can open a website in your browser.
- Rules are saved as readable text. Do not put passwords in a "Type text" rule.
- Settings and the keyboard backup are kept in `%APPDATA%\HydraControl`.

Antivirus and anti-cheat programs may object to an app that sees and sends key presses. Close it before playing competitive online games, and check with IT before using it on a work computer.

## Build from source

Windows already includes the compiler, so there is nothing to install:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The app is created at `dist\HydraControl.exe`. To run the tests, which use a simulated keyboard for lighting:

```powershell
powershell -ExecutionPolicy Bypass -File .\test.ps1
```

| Folder | Contents |
|---|---|
| `src` | The app |
| `tests` | Tests and sample keyboard data |
| `docs` | [User guide](docs/USER-GUIDE.md), [technical notes](docs/PROTOCOL.md), [how to publish a release](docs/RELEASING.md) |
| `.github` | Automatic builds and issue forms |

## Help improve it

Wrong effect name? Something not working? [Open an issue](../../issues/new/choose). See [CONTRIBUTING.md](CONTRIBUTING.md) before changing code, especially anything that writes to the keyboard.

## Credits

Lighting research started from what the [OpenRGB](https://openrgb.org) project learned about similar keyboards, including its effect names. OpenRGB does not support or endorse this app.

"Portronics" and "Hydra" belong to their owners and are used only to say which keyboard this works with.

## License

[MIT](LICENSE). Provided without warranty of any kind.
