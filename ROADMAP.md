# Muzu next steps

## Windows app first

- [ ] Inventory **every tool on [Luma Ring](https://lumaring.app/)** including nested actions, guides and utilities. Compare with [Zlurp](https://zlurp.app/) and the 89 current launcher entries in site/actions.json. Track implemented, partial, missing, Windows equivalent and tested status. Reimplement each applicable tool originally for Windows. The public demos are references, not source code.
- [ ] Review photos, background removal and replacement, QR reading, annotations, privacy redaction, PDF signing and filling, video and audio tools, archives, focus, keyboard cleaning, folder organization with preview and undo, uninstall and utility controls. This is a starting list, not the full inventory.
- [ ] Keep native .NET 10 Windows UI and local processing. Measure cold launch, idle RAM and job costs. Verify all actions live including optional dependencies. The current 84 checks and tests/live.py cover only part of the app. See README for commands. Regenerate the catalog with dotnet run --project tests -- --catalog.
- [ ] Compare app and website separately with both references using consistent scoring out of ten. Aim for 9.5 or higher. Record actual scores, evidence and unverified behavior.

## Website polish

- [ ] Preserve the illustrated footer, animated product hero, light/dark theme and three Explorer demo scenes. Check layout stability, motion, accessibility and responsive sizing after each change. Use Unslop, frontend design, GSAP and browser QA.
- [ ] Review all private root screenshots, especially demo-image-ref and the 15xx series. Add genuinely interactive tool examples such as duplicate selection with a live space estimate, PDF ink, masking, focus and undo. Label simulations clearly.
- [ ] Add a searchable action directory and measured stats from the exported catalog and test run. Separate settings and Windows shortcuts from native tools. Avoid invented user or performance figures.
- [ ] Add different photos to the browser JPEG editor and verify 50/100/250 KB limits, size comparisons, reset, downloads, and error cases with diverse files. Three candidate samples are stored locally under out/samples. Verify licenses and credit before including.
- [ ] Check help, terms, privacy, notices and checksum with every build. Repackage with package.ps1. The local site is http://127.0.0.1:4173/ when running. There is no public deployment.
