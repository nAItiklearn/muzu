# Muzu

A free, open-source Windows toolbox at your pointer. Early preview for Windows 10 (2004+) and Windows 11. MIT licensed.

## Download

[Windows x64 preview and SHA-256 checksum](https://github.com/nAItiklearn/muzu/releases/tag/v0.1.0-preview.1). Extract the whole ZIP and open Muzu.exe. The preview is unsigned. Verify the downloaded ZIP against the release checksum. FFmpeg is optional and is not included.

## Run

Install the .NET 10 SDK on Windows and run `dotnet run --project app`. Press **Ctrl + Alt + Space** to open or hide the compact wheel over your working window. Select a section or type to search. Use arrows and Enter, Backspace to go up, Escape to hide. Right-click the tray icon to enable the floating drop target or quit.

- Drop files or folders onto the launcher. The list filters to actions for the selected types. Clear the selection at the bottom. Outputs get new names beside the source. For JPEG size limits, dimensions and quality can both change.
- Work with JPEG, PNG, BMP and other Windows drawing formats, combine images or PDF pages, protect a new PDF, and pack or unpack ZIPs. Use **Arrange PDF pages** with a list such as `4, 2-1` to keep only those pages in that order. **Number PDF pages** stamps a white-backed footer on upright, uncropped pages. Check for covered content. PDF reconstruction may discard forms, bookmarks and signatures. Keep originals.
- Media tools use a separate FFmpeg executable. Install with `winget install Gyan.FFmpeg` or put a trusted ffmpeg.exe beside Muzu. Codec support depends on that build. Only process trusted local media.
- Snap the foreground window from the shortcut. Capture a region on the pointer's monitor, use installed Windows OCR languages or copy a pixel color. Redaction is manual and saves the **entire monitor** with your masks. Review before sharing.
- Check large files or duplicate contents inside a selected folder. Hidden, system and linked children are skipped. Review the exact paths before moving files to the Recycle Bin.
- Clipboard history uses Windows + V. History retention and cloud sync follow your Windows settings. App management, storage settings, themes, timers and drawing use Windows tools. Store updates may use the internet.

No Muzu account, analytics or upload service. Muzu does not install a startup task. Some OS features can vary by Windows edition, policy and installed apps.

## More file tools

For handwritten ink, draw directly on an unrotated, uncropped PDF page. Backspace undoes a stroke. This is a visual mark, not a cryptographic signature. The PDF scan compressor flattens pages to images and can increase size. Review the result. CSV and TSV export expects a unique header row and writes JSON strings. ZIP extraction is limited to 20,000 entries and 4 GiB of expanded data.

## Checks

Run `dotnet run --project tests` on a Windows desktop. Add `-- --media` to exercise FFmpeg. The tests use generated files in a temporary folder.

## Build

Run `dotnet publish app -c Release -r win-x64 --self-contained true -o out/Muzu`. Run Muzu.exe from the output folder. FFmpeg is optional and distributed separately. PDF processing uses PDFsharp (MIT).

## Local site and packaging

With Node.js, npm and .NET 10 installed, run `./package.ps1` in PowerShell. Use `./package.ps1 -ReleaseBuild` for a fresh staging directory. This creates the self-contained ZIP, SHA-256 checksum and a local copy of GSAP for the site. These generated files stay out of Git. Run `python -m http.server 4173 --bind 127.0.0.1 --directory site` and visit http://127.0.0.1:4173/. The website is a static local preview. See the notices page for third-party components.

Use `dotnet run --project tests -- --media --ocr` to include local OCR and media checks. With no other instance running, `python tests/live.py` drives the packaged launcher and verifies a batch conversion without using your clipboard.

### More desktop tools

Explorer can organize selected top-level files into type folders. Preview names and tick items to move. Undo uses an in-memory history until exit and skips changed files and collisions. The file shelf holds paths while open and supports drag-out copies. Quick offers 1, 3 and 8 hour awake sessions that stop on low battery. Windows lid policies still apply. Files can read QR codes with ZXing.Net (Apache 2.0) and offers to copy text without opening it.
