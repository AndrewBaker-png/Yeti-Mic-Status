# Yeti Mic Status

A macOS menu bar app and widget that show whether your Mac recognizes a Yeti microphone. The app checks Core Audio every two seconds for an input device with “Yeti” in its name. It does not record audio or check the mute button.

## Run the app

1. Open `Yeti Mic Status.xcodeproj` in Xcode. The app targets macOS 27.3 or later.
2. Select the **Yeti Mic Status** scheme and **My Mac**, then run.
3. Click the microphone in the menu bar to see the status or choose **Check now**.

Green means a Yeti input is connected, orange means none was detected, and gray means the app could not check.

## Widget

Keep the menu bar app running so the widget can read the latest status. Widget refresh timing depends on macOS. If you sign the app with another team, configure the same App Group for both targets and update the suite name in both Swift sources.
