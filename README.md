# Z TV

Z TV is a Windows app by **darkjoyless** that simplifies wireless screen mirroring from an Android TV to a PC. Connect to your TV, choose where the sound plays, and adjust the frame rate and bitrate from one window. Z TV includes [scrcpy](https://github.com/Genymobile/scrcpy) and Android Debug Bridge (ADB), so you can start mirroring without installing separate tools or typing commands you now share screen/recording on any platform including (Discord).

**Z TV 1.2 supports mirroring up to 1080p at 30 or 60 FPS.** The actual resolution depends on the Android display and the TV's video encoder.

![Z TV on first launch](docs/Welcome.png)

## Run the app

1. Download `ZTV.exe` from the project's **Releases** page. You can also build it from source below.
2. Open the EXE on Windows 10 or 11 x64 with .NET Framework 4.8. It includes scrcpy and ADB. Allow the app to unpack its runtime into your Windows profile.
3. Connect the PC and TV to the same trusted network. On the TV, enable Developer options and network or wireless debugging. Menu names vary by manufacturer.
4. Enter the TV's IPv4 address and ADB connection port. Both fields start empty. Use the port shown by the TV. Some TVs use port `5555` for legacy network debugging.
5. Choose **Test link**. Approve the PC on your TV if prompted, then retry. For TVs that ask for a pairing code, follow the next section.
6. Choose your audio and video preferences, then select **Start mirroring**. Close the display window or choose **Stop mirroring** to end the session.

Z TV mirrors the Android display. Open the TV home screen or a native app with the remote. External HDMI inputs and protected content may appear blank. Z TV does not record the stream.

## Pair a TV

On the TV, open **Wireless debugging** and select **Pair device with pairing code**. Enter the TV IP address in Z TV, choose **Pair TV**, and enter the temporary pairing port and six-digit code. After pairing, return to the main Wireless debugging screen and enter its **connection port** in Z TV. This can differ from the pairing port and may change after a restart.

Approve only computers you trust. Turn off debugging when you no longer need it.

## Settings

| Control | What it does |
| --- | --- |
| Video | Limits the longest edge to 1920 pixels, typically 1080p. The LIVE readout shows the stream size reported by scrcpy. |
| Frame rate | Select 30 or 60 FPS. The default is 60. Actual frame rate depends on the TV and content. |
| Bitrate | Enter 1–200 Mbps. The default is 12. Try 8 Mbps if the network stutters. |
| TV only | Keeps sound on the TV. This is the default. |
| PC only | Forwards audio to the PC on supported devices running Android 11 or later. |
| Both | Requests simultaneous TV and PC playback on Android 13 or later. Apps can restrict audio capture. |
| Theme | Use the sun or moon button to switch between dark and light. |
| Defaults | Resets video, audio and theme choices while keeping the connection fields. |

**Test link** and **Start mirroring** check the Android version and disable unavailable audio choices. On Android 11 and 12, choose **TV only** or **PC only**. If a saved option is unavailable, Z TV switches to **TV only**. The app remembers the last check and checks again when you reconnect.

A yellow dot indicates idle or connecting. The banner turns green after a successful test or while mirroring.

### Saved preferences

Z TV saves the address, port, audio, frame rate, bitrate and theme after a successful connection test or when the mirror opens. **Save preferences** updates an already verified TV. A failed connection to a new address leaves the previous profile intact.

The app stores preferences in `%LOCALAPPDATA%\darkjoyless\ZTV\preferences.txt`. Close Z TV and remove that file to clear the remembered connection. Pairing codes are not written to the settings file. ADB manages its own credentials.

## Troubleshooting

- **No connection** — Confirm the TV is awake, recheck its current IP and connection port, and check whether the network isolates devices.
- **No audio** — Try TV only to isolate an Android version, codec or app restriction.
- **Two taskbar buttons** — Z TV gives both windows the same Windows application ID and icon. Windows can still show separate buttons when taskbar combining is disabled. Unpin any old version and pin the current build if necessary.
- **Black video** — Try the Android home screen to distinguish a connection problem from protected content.

## Build from source

Use Windows x64 with .NET Framework 4.8 and PowerShell 5.1 or newer. Open PowerShell in the repository root.

```powershell
.\build.ps1
```

The build downloads the [scrcpy 5.0.1 Windows x64 archive](https://github.com/Genymobile/scrcpy/releases/tag/v5.0.1), checks the required files against `runtime.sha256`, embeds them, compiles the WPF app using the .NET Framework C# compiler, and runs offline smoke tests. The output is `dist\ZTV.exe`.

For an offline build, supply the extracted folder containing both scrcpy.exe and adb.exe.

```powershell
.\build.ps1 -RuntimePath 'C:\Tools\scrcpy-win64-v5.0.1'
```

The tests check the bundled runtime, first launch, preference persistence, input validation, audio flags, frame rates, stream-size parsing, themes and connection indicators. They use a reserved example IP and isolated settings under `build`. Live streaming still requires a compatible TV.

## Project files

- `src/ZTV.cs` handles connection, preferences, animation and the bundled runtime.
- `src/MainWindow.xaml` contains the interface and themes.
- `src/Taskbar.cs` groups the controller and display using `darkjoyless.ZTV`.
- `assets/` contains the logo and Windows icons. Run `Generate-Icons.ps1` from that folder to regenerate the icons.
- `THIRD-PARTY.txt` and `scrcpy-LICENSE.txt` identify bundled components and the scrcpy license.
