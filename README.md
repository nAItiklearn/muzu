# Muzu

A free, open-source Windows toolbox at your pointer. Early preview for Windows 10 (2004+) and Windows 11. MIT licensed.

## Run

Install the .NET 10 SDK on Windows and run `dotnet run --project app`. Press **Ctrl + Alt + Space** over your working window. Select a section or type to search. Use arrows and Enter, Backspace to go up, Escape to hide. Right-click the tray icon to enable the floating drop target or quit.

- Drop files or folders onto the launcher. Compatible actions move up the list. Clear the selection at the bottom. Outputs get new names beside the source. For JPEG size limits, dimensions and quality can both change.
- Work with JPEG, PNG, BMP and other Windows drawing formats, combine images or PDF pages, protect a new PDF, and pack or unpack ZIPs. PDF reconstruction may discard forms, bookmarks and signatures. Keep originals.
- Media tools use a separate FFmpeg executable. Install with `winget install Gyan.FFmpeg` or put a trusted ffmpeg.exe beside Muzu. Codec support depends on that build. Only process trusted local media.
- Snap the foreground window from the shortcut. Capture a region on the pointer's monitor, use installed Windows OCR languages or copy a pixel color. Redaction is manual and saves the **entire monitor** with your masks. Review before sharing.
- Check large files or duplicate contents inside a selected folder. Hidden, system and linked children are skipped. Review the exact paths before moving files to the Recycle Bin.
- Clipboard history uses Windows + V. History retention and cloud sync follow your Windows settings. App management, storage settings, themes, timers and drawing use Windows tools. Store updates may use the internet.

No Muzu account, analytics or upload service. Muzu does not install a startup task. Some OS features can vary by Windows edition, policy and installed apps.

## Build

Run `dotnet publish app -c Release -r win-x64 --self-contained true -o out/Muzu`. Run Muzu.exe from the output folder. FFmpeg is optional and distributed separately. PDF processing uses PDFsharp (MIT).
