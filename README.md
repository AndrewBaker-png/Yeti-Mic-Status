# Yeti Mic Status

See whether your Mac or Windows PC recognizes a Yeti microphone after switching your KVM. Both apps look for “Yeti” in the input device name. Neither records audio or checks the mute button.

## Windows

The [Windows tray app](Windows/README.md) listens for audio device changes. On 64-bit Windows with .NET Framework 4.8 or later, open PowerShell in the repository root and run

```powershell
.\Windows\build.ps1
.\Windows\YetiMicStatus.exe
```

## macOS

The menu bar app checks Core Audio every two seconds.

1. Open `Yeti Mic Status.xcodeproj` in Xcode. The app targets macOS 27.3 or later.
2. Select the **Yeti Mic Status** scheme and **My Mac**, then run.
3. Click the microphone in the menu bar to see the status or choose **Check now**.

Green means a Yeti input is connected, orange means none was detected, and gray means the app could not check.

### Mac widget

Keep the menu bar app running so the widget can read the latest status. Widget refresh timing depends on macOS. If you sign the app with another team, configure the same App Group for both targets and update the suite name in both Swift sources.
