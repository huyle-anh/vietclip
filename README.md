# VietClip

Select English text on Windows 10 or 11 x64 to see a Vietnamese translation near your pointer. VietClip runs the [8-bit OPUS-MT model](https://huggingface.co/Xenova/opus-mt-en-vi/tree/main/onnx) on your CPU. You can translate offline after the first download.

## Install and start

Choose either package. Both include .NET and Node.js.

- Run **VietClip-Setup-x64.exe** to install VietClip for your Windows account and add a Start menu shortcut.
- Extract **VietClip-win-x64.zip** and run **VietClip.exe**. Keep the `engine` folder beside the executable.

Connect to the internet for the first launch. Wait for the **i** icon in the system tray to show **Sẵn sàng** (Ready). If the download stops, right-click the icon and choose **Thử tải lại** (Retry). If that fails, exit VietClip, delete only `%LOCALAPPDATA%\VietClip\models`, and restart while online.

## Translate text

Drag across text, double-click a word, hold Shift while using the arrow keys, or press Ctrl+A. VietClip waits 350 ms after selection before requesting a translation. Choose **Sao chép** (Copy) to copy the result. Press Esc or click outside the popup to dismiss it.

Right-click the tray icon to pause, resume, open settings, or exit. To exclude an application, open **Cài đặt** (Settings) and enter one process name per line, such as `chrome.exe`.

## Privacy and storage

Both packages store the model and `settings.json` in `%LOCALAPPDATA%\VietClip`. You can delete this folder after uninstalling the app.

Once the model is ready, VietClip sends selected text to a local Node.js process through a pipe. It keeps up to 100 recent translations in memory and clears them on exit. VietClip does not save translation history to disk.

### Optional clipboard fallback

The Ctrl+C fallback is off by default. Enable it in settings only if you accept the risk of Windows retaining copied text in clipboard history or syncing it to another device. Exclude sensitive applications.

VietClip uses the fallback only when UI Automation lacks selection support, the focused edit or document control reports that it is not a password field, and the clipboard is empty or contains only plain text. VietClip checks the clipboard owner and sequence number before restoring the previous contents. A slow response, a locked clipboard, or a concurrent copy can prevent restoration.

## Selection limits

VietClip skips URLs, selections without letters, password fields identified by Windows, and selections longer than 12,000 UTF-16 code units. It cannot read scanned images without a text layer. Some PDF viewers, elevated windows, fast gestures, and applications with limited accessibility support may prevent detection.

The engine splits long passages at sentence boundaries where possible. It counts special tokens toward the 240-token input limit for each chunk.

## Build on Windows x64

Install PowerShell 7.2 or later, the .NET 10 SDK, Node.js 22 x64 with npm, and Inno Setup 6. Run this command from the repository root.

```powershell
./build.ps1 -TestModel
```

The script writes both unsigned packages to `dist`. Use `-SkipInstaller` to build only the ZIP without Inno Setup. Omit `-TestModel` to skip the model download and translation smoke test. The **VietClip Windows** GitHub Actions workflow publishes both packages in the **VietClip-Windows-x64** artifact after a successful build.

## Test

Run `node engine/test.mjs` to check sentence splitting, long inputs, cancellation, error recovery, caching, and model loading with a simulated pipeline. These tests require no model download.

The `-TestModel` build option runs the packaged worker twice with the same temporary model cache. The second run uses local files only. The reported time includes communication with the warmed-up worker. It excludes UI Automation and the 350 ms delay.

### Windows release checks

- In Chrome, Edge, Word, Notepad, and Acrobat Reader, select a word and several sentences using double-click, drag, and Shift+Arrow. Check that the selection stays visible, scrolling and copying work, and rapid selections show only the latest result.
- Test Esc, outside clicks, pause and resume, application exclusions, password fields, URLs, numbers, and scanned PDFs.
- Enable the fallback in an application without TextPattern support. Test an empty clipboard, Vietnamese text with diacritics, images, files, HTML, and a concurrent copy. Verify that plain text is restored and complex formats remain untouched.
- Check light and dark themes, all four corners, and taskbar boundaries on two displays at 100%, 150%, and 200% scaling. Include a display to the left of the primary monitor.
- Disconnect from the network, restart VietClip, and translate a new sentence. Once the model is warm, measure the time from mouse release to the visible translation for several distinct words. The target is under one second per word.
