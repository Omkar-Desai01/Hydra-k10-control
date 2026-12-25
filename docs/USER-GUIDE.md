# Hydra Control user guide

For the Portronics Hydra 10 on 64-bit Windows 10 or 11. Unofficial: not made or supported by Portronics.

## Before you change any lights

- Use lighting control only with a **Portronics Hydra 10**. Never use it to experiment with another keyboard.
- Changing lights carries a small risk of permanently damaging the keyboard. If you cannot accept that, use the Fn shortcuts below instead. Everything else in the app works without lighting control.
- Do not unplug the cable while a change is being applied.

## Lighting

**First time**

1. Connect the USB cable and set the switch on the back to **Wired Mode**.
2. Click the big **Turn on lighting control** button, read the warning and accept it. The app reads the keyboard and saves a backup.

**Change the lights**

1. Click an effect. This is only a preview.
2. Choose a colour, brightness and speed. Each effect remembers its own.
3. Click **Apply to keyboard**, or double-click the effect.
4. Wait for "Applied. The keyboard confirmed it." You can now close the app.

| Control | What it does |
|---|---|
| Green dot on a tile | The effect that was on the keyboard when the app last checked |
| Apply as soon as I choose | Sends changes shortly after you choose them |
| Refresh | Reads the keyboard again. Use it after changing lights with Fn |
| Restore backup | Puts back the settings from the first time the app read your keyboard |
| Right-click an effect | Rename it if the name does not match what you see |
| Right-click a colour | Correct the button if it does not match what you see |

Some effects may ignore the colour choice. The previews are approximate.

## Keys and macros

1. Click **Add rule...**
2. Click the first button, then press the key or shortcut you want to use.
3. Choose what it should do:
   - **Press another key or shortcut**, or a media key such as volume or play
   - **Type text**
   - **Open an app, file or website**
   - **Do nothing**, to block the key
4. Click **Save**.

Good to know:

- Rules work only while the app is running. Minimize it to keep it near the clock.
- Rules apply to **every** keyboard connected to the PC.
- **Emergency stop: Ctrl + Alt + Shift + Backspace** turns all rules off. Closing the app does too.
- Rules may not work in programs running as administrator.
- The Fn key is handled inside the keyboard and cannot be remapped.
- Never put a password in a "Type text" rule. Rules are saved as readable text.

## Key tester

Press each key and check that it lights up on screen. Rules pause on this page, and nothing you press is saved. Fn cannot be detected by itself, but combinations such as Fn + 1 (F1) light the matching key.

## Keyboard shortcuts

These are built into the keyboard and work without the app.

| Press | What it does |
|---|---|
| Fn + \\ | Next light effect |
| Fn + Enter | Next colour |
| Fn + Up / Down | Brighter / dimmer |
| Fn + Left / Right | Change the effect speed |
| Fn + Q / W / E | Bluetooth device 1 / 2 / 3. Hold 3-5 seconds to pair |
| Fn + R | 2.4 GHz receiver |
| Fn + P | Switch between Windows and Mac layout |
| Fn + 1 to 0, -, = | F1 to F12 |
| Fn + U / I / O | Print Screen / Scroll Lock / Pause |
| Fn + Home / Del | Insert / End |

## Battery

The app can show a percentage only over Bluetooth, and only if the keyboard reports one. This has not been tested with a real keyboard.

Online guides say the Space key flashes red when the battery is low, turns blue while charging and green when full. This has not been confirmed.

## Troubleshooting

| Problem | What to try |
|---|---|
| The lights do not change and the button says "Turn on lighting control" | Lighting control is still off. Click the button and accept the warning, then choose an effect and click Apply to keyboard |
| "Hydra 10 not found on the USB cable" | Set the back switch to Wired Mode. Try another USB port and a cable that carries data, not only power. Then click Try again |
| "Same USB ID but does not call itself a Hydra 10" | The app does not support this keyboard. Do not try to get around this check |
| "Not in the expected format" | Your keyboard may use a different version. Nothing was changed. Please open an issue with the exact message |
| "The keyboard reports different settings" | Stop and look at the lights. Unplug the cable, wait 10 seconds, plug it in and click Try again |
| Lights or keys behave strangely after a change | Stop applying changes and close the app. Unplug the cable, set the back switch away from Wired Mode for 10 seconds, then connect it again |
| A key does the wrong thing | Press Ctrl + Alt + Shift + Backspace, then check your rules |
| The window has disappeared | Look for the icon near the clock, including behind the ^ arrow |

## Update

Close the app and replace `HydraControl.exe` with the new one. Your settings and backup are kept separately.

## Remove

1. If you want the original lights back, click **Restore backup...** first.
2. Close the app and delete `HydraControl.exe`.
3. Delete the `%APPDATA%\HydraControl` folder. This also deletes your rules and the keyboard backup.
