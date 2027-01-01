# Mouse Jiggler

**English** · [简体中文](README.zh-CN.md) · [Download the latest release](https://github.com/haokanjiang/mousejiggler-osx/releases/latest)

Keep the display awake during a long installation, presentation or monitoring session. Move the pointer slightly while idle, or choose Zen to keep it still. Available for Windows and macOS in English and Simplified Chinese.

<p>
  <img src="docs/screenshots/macos-panel.png" width="264" alt="macOS menu bar panel with the last movement time, current interval and settings">
  <img src="docs/screenshots/macos-access.png" width="416" alt="macOS Accessibility setup window">
</p>

## Choose a download

Use [this repository’s releases](https://github.com/haokanjiang/mousejiggler-osx/releases) for the cross-platform build. Packages from the upstream project may have a different interface and feature set.

| Computer | File | Requirements |
| --- | --- | --- |
| Mac, Apple silicon or Intel | `MouseJiggler-macOS-universal.dmg` | macOS 13 or later |
| Windows, Intel or AMD | `MouseJiggler-standalone-x64.zip` | Runtime included |
| Windows on Arm | `MouseJiggler-standalone-arm64.zip` | Runtime included |
| Windows, Intel or AMD | `MouseJiggler-mainline-x64.zip` | .NET 10 Desktop Runtime |
| Windows on Arm | `MouseJiggler-mainline-arm64.zip` | .NET 10 Desktop Runtime |

On Windows, check **Settings → System → About → System type**. Choose **standalone** if you’re unsure whether .NET is installed. To verify a download against `SHA256SUMS.txt`, use `Get-FileHash <path> -Algorithm SHA256` in PowerShell or `shasum -a 256 <path>` on macOS.

## Getting started

### Windows

1. Extract the whole ZIP and run `MouseJiggler.exe`. The configuration window opens by default. Turn on **Jiggling** to start.
2. Click the tray icon for quick controls. Choose **Open settings**, double-click the tray icon or run the executable again to return to the configuration window. Both views share one session.
3. Closing or minimizing the window leaves the app in the tray. Choose **Quit Mouse Jiggler** to exit.

### macOS

1. Open the DMG, drag **Mouse Jiggler.app** to Applications and launch it from there. The release build is ad-hoc signed and has not been notarized by Apple. If macOS blocks it, verify the source and checksum first. Choose **Open Anyway** in **System Settings → Privacy & Security** only if you trust the download and the option is available.
2. Choose **Grant Access** and enable the installed copy in **Privacy & Security → Accessibility**. No screen recording permission is required.
3. Choose **Open Mouse Jiggler** or click the pointer in the menu bar. Right-click the icon to start, stop or quit.

**Already granted access?** Quit any extra copies and make sure you launched the app in Applications. Rebuilding or changing the signing identity can invalidate a previous grant. With the app running, check what the graphical process sees.

```sh
"/Applications/Mouse Jiggler.app/Contents/MacOS/MouseJiggler" --permission-status
```

`Accessibility` unlocks the controls. `Mouse events` indicates whether macOS allows pointer events. If only the latter is denied, choose **Request Mouse Event Access** in the panel.

## Controls and troubleshooting

Press **Ctrl + Shift + J** (**⌃⇧J** on Mac) to toggle the session. Settings are saved locally. A regular launch starts with jiggling off. With **Start minimized** enabled, use the tray or menu bar to open the controls.

| Mode | Pointer behavior |
| --- | --- |
| Normal | Alternates diagonally |
| Zen | Keeps the display awake without moving the pointer |
| Circle | Follows an eight-step loop |
| Linear | Alternates horizontally |

- **Interval** accepts 1 to 10,800 seconds. Random mode starts with the configured delay. After each jiggle it draws a whole number of seconds uniformly from 1 through that limit. The status card shows the current delay and range. The field retains the upper limit.
- **Distance** is a multiplier from 1 to 120. At 1, Normal requests a movement of four units on each axis. Large multipliers can make the pointer difficult to control.
- **No visible movement?** Check that Zen is off, move the pointer outside the panel, release the mouse buttons and wait for a full idle interval. Manual movement or hovering over the panel skips a tick. The timestamp shows the last detected pointer movement.
- **Pause while locked** suspends movement and the keep-awake request while the session is locked. Unlocking resumes an enabled session.

## Command line

Quit an existing instance before starting with new options. These examples start Normal mode with a random delay up to 10 seconds, a distance multiplier of 2 and pause on lock.

```powershell
.\MouseJiggler.exe -j -o normal -r -s 10 -d 2 -l
```

```sh
open "/Applications/Mouse Jiggler.app" --args -j -o normal -r -s 10 -d 2 -l
```

| Option | Effect |
| --- | --- |
| `-j`, `--jiggle` | Start jiggling immediately |
| `-m`, `--minimized` | Start in the tray or menu bar |
| `-g`, `--settings` | Open the controls even when minimized |
| `-o`, `--mode` | `normal`, `zen`, `circle`, `linear` |
| `-r`, `--random` | Enable random intervals |
| `-s`, `--seconds` | Set the interval in seconds, initially 60 |
| `-d`, `--distance` | Set the distance multiplier, initially 1 |
| `-l`, `--respect-locked-state` | Pause while locked |
| `--stop-jiggling` | Stop the existing session and leave the app open |
| `--permission-status` | Query the running app’s permissions on macOS |
| `-h`, `-?`, `--help` or `--version` | Print help or version |

To schedule a stop, run `MouseJiggler.exe --stop-jiggling` from Windows Task Scheduler or invoke `"/Applications/Mouse Jiggler.app/Contents/MacOS/MouseJiggler" --stop-jiggling` on Mac. The command returns a nonzero status when no instance is running.

## Build from source

**Windows** requires the .NET 10 SDK. From the repository root, choose one of the four publish profiles above, such as `standalone-x64`.

```powershell
dotnet publish MouseJiggler/MouseJiggler.csproj -c Release -p:PublishProfile=standalone-x64
```

Find the output in `MouseJiggler/bin/Release/publish/<profile>/`.

**macOS** builds use the Swift compiler and macOS SDK from Xcode 26 or later. For a first build, replace the placeholder with an existing code signing identity. Later builds try to reuse the identity of the installed or previously built app. Use `-` explicitly for temporary ad-hoc builds.

```sh
swiftc macOS/Interval.swift macOS/tests/main.swift -o /tmp/mj-interval-tests
/tmp/mj-interval-tests
MOUSEJIGGLER_SIGNING_IDENTITY="<local signing identity>" ./macOS/build-dmg.sh
```

The app and DMG appear under `macOS/build/`. Use `./macOS/build.sh` for just the app. Notarized distribution requires Developer ID signing and Apple notarization.

## Release both platforms

1. Go to **Actions → Desktop Release → Run workflow** and choose a branch. If the default Mac host stays queued, cancel the run and retry with `macos-26-intel` under `macos_runner`. Either host builds a universal DMG. Leave `tag` empty for a build-only run. Download the verified files from the `desktop-release` artifact.
2. Before publishing, align the versions in the project, app metadata and installation notes. Enter a new tag such as `v3.2.0`. Once all builds and checks pass, the workflow creates one release with four Windows ZIPs, one universal DMG and `SHA256SUMS.txt`.
3. Alternatively, publish a draft on GitHub. The workflow builds its tag and uploads the assets, replacing files with matching names. Use one release path per version.

## Credits and license

Based on [Arkane Systems Mouse Jiggler](https://github.com/arkane-systems/mousejiggler). Follow your device usage policies. The software is provided as-is without warranty. The [modified Microsoft Public License](LICENSE) governs use and distribution. See section 4 for specific restrictions on US government-related use.
