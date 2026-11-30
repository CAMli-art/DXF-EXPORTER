# DXF Exporter V2.0 — C# / WPF

Windows desktop app for SolidWorks 2020–2022. Does **not** use Python. The Windows Actions workflow produces an executable ZIP, **not a Setup.exe**.

## Development status

This is an engineering preview and **has not been tested against a licensed SolidWorks installation**. Do not use nesting-preview DXF files for laser/CNC production.

### Available in source
- Dark WPF UI, DXF file import/search and selectable preview
- SolidWorks COM automation attempt for single-body sheet-metal flat patterns from saved Part or Assembly files
- Counts duplicated occurrences by model path/configuration
- Optional bend-line bit to SolidWorks ExportToDWG2
- Preliminary bounding-box nesting preview, manual pause/stop between export jobs

### Not yet complete / validated
- SolidWorks multi-body export
- Robust DXF bulge/spline/polyline handling and production nesting
- Layer-mapped bend notes and dimensions
- SolidWorks registered COM add-in
- Setup.exe installer and real-world SolidWorks API test

DXF nesting previews use approximated linework, lose layers and are **NOT** production-ready; exported source DXF files from SolidWorks must still be inspected before cutting.

## Build
Run GitHub Actions `Build DXF Exporter Windows` on branch `develop/v2-csharp`, or build locally using VS Build Tools 2022 MSBuild with .NET Framework 4.8 targeting pack.

After a successful workflow: open Actions → the run → Artifacts → `DXF-Exporter-V2-Windows-x64-preview`. Extract the ZIP and start `DXF_Exporter.exe`. This standalone tool does not install a SolidWorks add-in yet.
