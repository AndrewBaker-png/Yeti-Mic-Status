# Yeti Mic Status for Windows

Double-click YetiMicStatus.exe on 64-bit Windows. Check the hidden icons near the clock if you don't see it. Drag the icon onto the taskbar to keep it visible. Click it for Check now or Quit.

* Green means an active recording device has Yeti in its name, even if another mic is the default.
* Orange means no active input matched. A disabled or renamed mic can cause this.
* Gray means the check failed.

The app listens for Windows audio endpoint changes and checks every five seconds as a backup. It retries every second if notifications or the check fail. It never opens an audio stream. It doesn't measure mute state or control the KVM.

To test the switch, start with the Yeti on Windows and confirm green. Switch to the Mac and look for orange on Windows, then switch back and confirm green. Windows needs to finish recognizing the USB device before the icon can turn green.

## Launch at sign-in

Build the app first and keep the executable in a stable location. Press Win+R, enter `shell:startup`, and place a shortcut to `YetiMicStatus.exe` in that folder. Remove the shortcut to disable automatic startup.

## Build and diagnostics

Run these in PowerShell from this folder with the .NET Framework 4.8 or later installed. Quit the tray app before rebuilding.

    .\build.ps1
    .\YetiMicStatus.exe --check | Out-String

Smoke.cs is an optional test entry point for the tray, refresh and quit actions. Compile it together with YetiMicStatus.cs using the compiler in build.ps1 with /platform:x64 /target:exe /main:Smoke /out:Smoke.exe.
