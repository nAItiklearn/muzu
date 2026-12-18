# Luma Ring and Muzu for Windows

Public inventory reviewed 18 December 2026 from [Luma Ring](https://lumaring.app/) and its [guide directory](https://lumaring.app/mac/). The comparison groups repeated controls across six menus. These are advertised capabilities. No Mac installation was tested. Muzu’s [action catalog](../site/actions.json) includes settings and Windows shortcuts as well as file conversions, so its entry count is unsuitable for direct comparison with marketing totals.

| Area | What Muzu covers | Remaining public capabilities or differences |
| --- | --- | --- |
| Activation | Shortcut at pointer, tray, optional drop target, type filtering, search | Drag modifier activation and six distinct contextual rings. Muzu uses eight task groups. |
| Image formats | JPEG, PNG, WebP, HEIC and AVIF input via FFmpeg, multiple inputs | HEIC output and preview of the final size in the desktop app |
| Image composition | Fit JPEG to a byte budget, width resize, square crop, rotate, mirror, collage, QR reading, metadata stripping | Free crop, subject cutout, replacement backgrounds with gradients, colors and shadows, dimension previews |
| Annotation and privacy | Paint integration for captures, manual black masks on a monitor capture | Direct image drawing, arrows, callouts, automatic face blurring and masking of names, phone, address and payment details |
| Video | MP4, MOV, GIF, WebM, 720p, compression preset, trim, half and double speed, square crop, thumbnail, mute, M4A and WAV extraction, batches | Target bytes and preview, HEVC preset, more resolution and speed choices, custom crop, split, join, still frame by time |
| Audio | Convert to WAV, FLAC, M4A or MP3, trim, half and double speed, batches | AIFF, target size estimate, intermediate speed, split and join |
| PDFs | Combine PDFs and images, extract a single page, reorder ranges, reverse, omit pages, rotate, number, password-protect, handwritten ink, render one PNG and flatten scanned pages | Editable fields, saved signatures, dates, checkmarks, password removal, splitting to many files, native text extraction, searchable text layer, all-page image export and compression estimate |
| Office files | CSV and TSV to JSON, JSON formatting and minification | Word, spreadsheet, webpage and text conversion to or from PDF |
| File handling | Floating shelf, paths, Explorer reveal, terminal, ZIP, folder organization with preview and undo | General move and copy with undo, filename-only copy, rename, duplicate, information panel, Quick Look and nearby transfer. AirDrop is specific to Apple. |
| Clipboard | Windows history, plain text, save an image and clear clipboard | Dedicated search, favorites, pause, content filters and paste queue |
| Capture | Region save, copy, OCR, color picker and full-screen masks | Direct window or one-click monitor capture |
| Focus and power | Minimize other windows, awake for one, three or eight hours or until disabled, battery guard | Follow foreground app with blur, hide system bars and thermal guard. Windows controls lid behavior. |
| Utilities | Sound mixer, Windows appearance settings, screen wipe and timers | Task view, lock, mute, emoji picker, timed input blocking and direct appearance switching |
| Music | System sound controls | Edge player, draggable bubble, track notifications, Apple Music and Spotify controls and lock-screen lyrics |
| Cleanup | Windows uninstall, storage settings, size and duplicate scans with selected removal | Associated preference, cache, log, support and login item discovery with reversible cleanup |
| Appearance | Compact translucent launcher, opaque in high contrast | Five wheel layouts, three surface options, four presets and custom accent |
| Distribution | Local processing, no account, MIT source, downloadable Windows build | Mac licensing, in-app updates and online lyrics are platform or product differences |

## Public guide coverage

The [guide directory](https://lumaring.app/mac/) lists [HEIC conversion](https://lumaring.app/mac/convert-heic-to-jpg/), [photo compression](https://lumaring.app/mac/compress-images/), [resize](https://lumaring.app/mac/resize-images/), [background removal](https://lumaring.app/mac/remove-background/), [image PDFs](https://lumaring.app/mac/images-to-pdf/), [merging](https://lumaring.app/mac/merge-pdfs/), [signature](https://lumaring.app/mac/sign-pdf/), [protection](https://lumaring.app/mac/password-protect-pdf/), [video compression](https://lumaring.app/mac/compress-video/), [GIF](https://lumaring.app/mac/video-to-gif/), [audio extraction](https://lumaring.app/mac/extract-audio-from-video/), [folder organization](https://lumaring.app/mac/organize-downloads-folder/) and [uninstall](https://lumaring.app/mac/uninstall-apps/).

## Verification

The PDF order test creates three colored sheets of different widths, keeps the third followed by the first, and reads both new page numbers back independently. The visible conversion runner is in [tests/visible.py](../tests/visible.py). Its media group needs FFmpeg and ffprobe. The complete desktop suite is in [tests/Program.cs](../tests/Program.cs). Automated coverage does not establish that every Windows integration works on every machine.
