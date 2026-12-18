# Muzu next steps

## Windows app first

See the [public feature comparison](docs/LUMARING-FEATURES.md) for covered workflows, gaps and verification notes.

- [ ] Inventory **every tool on [Luma Ring](https://lumaring.app/)** including nested actions, guides and utilities. Compare with [Zlurp](https://zlurp.app/) and the current launcher entries in site/actions.json. Track implemented, partial, missing, Windows equivalent and tested status. Reimplement each applicable tool originally for Windows. The public demos are references, not source code.
- [ ] Review photos, background removal and replacement, QR reading, annotations, privacy redaction, PDF signing and filling, video and audio tools, archives, focus, keyboard cleaning, folder organization with preview and undo, uninstall and utility controls. This is a starting list, not the full inventory.
- [ ] Keep native .NET 10 Windows UI and local processing. Measure cold launch, idle RAM and job costs. Verify all actions live including optional dependencies. The automated checks and tests/live.py cover only part of the app. See README for commands. Regenerate the catalog with dotnet run --project tests -- --catalog.
- [ ] Compare app and website separately with both references using consistent scoring out of ten. Aim for 9.5 or higher. Record actual scores, evidence and unverified behavior.

## Website polish

- [ ] Next session, use the private main-theme-demo reference when available. Animate a laptop lid opening and demonstrate key Muzu workflows on its screen. Keep a static reduced-motion option and the current separate demos page.

- [ ] Preserve the illustrated footer, animated product hero, light/dark theme and three Explorer demo scenes. Check layout stability, motion, accessibility and responsive sizing after each change. Use Unslop, frontend design, GSAP and browser QA.
- [ ] Review all private root screenshots, especially demo-image-ref and the 15xx series. Add genuinely interactive tool examples such as duplicate selection with a live space estimate, PDF ink, masking, focus and undo. Label simulations clearly.
- [x] Add a searchable action directory and measured stats from the exported catalog and test run. Separate settings and Windows shortcuts from native tools. Avoid invented user or performance figures.
- [ ] Add different photos to the browser JPEG editor and verify 50/100/250 KB limits, size comparisons, reset, downloads, and error cases with diverse files. Three credited photos now ship with the website. Nine target-size combinations passed. Check invalid file recovery and repeated uploads.
- [ ] Check help, terms, privacy, notices and checksum with every build. Repackage with package.ps1. The local site is http://127.0.0.1:4173/ when running. There is no public deployment.

## 18 December 2026 verification

The packaged preview launched in 0.59 seconds and used 51.6 MiB working set three seconds later on one x64 PC. This is one warm launch with sample paths, not a cold benchmark or idle tray measurement. Repeat with python tests/live.py. The test searches all eight groups, exports two images and checks the results panel and shortcut handler. It does not send the physical key combination.

The catalog contains 102 entries including settings and OS commands. The 97 checks include 26 FFmpeg recipes. Some checks only establish that a nonempty result was produced. The website passed 9 photo/limit combinations, viewport checks at 320/390/768/1440 and automated accessibility checks in both themes. The commercial Mac applications have not been run on this Windows machine.

### Public feature comparison

Based on [Luma Ring](https://lumaring.app/), [Zlurp](https://zlurp.app/product.html) and the Muzu action export. This list covers observed public workflows. It does not establish exhaustive coverage of paid menus.

| Workflow | Muzu coverage | Remaining |
|---|---|---|
| Photo tools | Batch conversion, resize, square crop, target JPEG, collage, QR reading and OCR | Subject isolation, custom backgrounds, arbitrary crop and automatic privacy detection |
| Video | MP4, MOV, WebM, thumbnail, mute, square crop, GIF, trim, speed and compression | Join clips, split at markers, size targeting and frame selection |
| Audio | Export, normalize, trim, waveform, remove silence, speed | Join, split and target sizes |
| PDF | Merge, page extraction, rotation, reverse, password, raster export, flattening and ink | Form filling, searchable OCR layer, numbering, arbitrary order, page deletion |
| Explorer | Copy paths, shelf, organize with session undo, ZIP and file shortcuts | General copy/move undo, batch rename, nearby sharing, more archive formats |
| Capture and clipboard | Manual masks, region capture, OCR, Windows clipboard history and Paint integration | Automatic masking, native clipboard search, richer annotations |
| Desktop | Snap, minimize others, screen wipe, color sample and timed wake with battery guard | Reversible focus, keyboard cleaning, custom styles, media controls and lyrics. Respect OS lid settings. |
| Storage | Largest files, identical copies, Windows storage, uninstall and Store shortcuts | Per-item cleanup reasons, leftover discovery and broader update coverage |

Subjective comparison of public presentations, each scored for clarity, interaction, visual consistency, accessibility and setup information (2 points each). Muzu website 8.6, Zlurp 8.2, Luma Ring 8.7. For demonstrated app workflows, judging breadth, speed of access, recovery, discoverability and polish, Muzu 7.6, Zlurp 8.5, Luma Ring 8.8. These are design judgments, not performance measurements. The main gap is depth of editing and recovery. The 9.5 target is still open.
