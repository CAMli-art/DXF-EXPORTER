# DXF Exporter V2.1 Preview — C# / WPF x64

Target: SOLIDWORKS 2022 (API major 30), .NET Framework 4.8. No Python.
This is a compatibility preview, not a production-certified release.

## V2.1 changes
- Strongly typed SOLIDWORKS interop 30.5.1 for add-in startup.
- Menu-only command group with a new group ID; avoids iconless toolbar and old cached command group.
- Startup registration is disabled by default to avoid blocking SOLIDWORKS startup.
- Diagnostic log: %LOCALAPPDATA%\DXF Exporter\addin.log (stage, HRESULT, exception).
- Installer checks 64-bit RegAsm exit status; CI checks packaged DLLs and installer EXE.
- Activates each Part before DXF export, checks matching path, restores original configuration and active document, rejects empty outputs.
- Existing standalone WPF UI and preliminary nesting preview retained.

## Install and test on a SOLIDWORKS 2022 PC
1. Exit SOLIDWORKS and DXF Exporter. Download the V2.1 artifact from Actions on develop/v2-csharp.
2. Extract and run DXF_Exporter_V2_1_Preview_Setup_x64.exe as administrator.
3. Open SOLIDWORKS, Tools > Add-Ins, tick DXF Exporter V2.1 in Active Add-ins only.
4. Open DXF Exporter from the menu; verify the WPF app launches.
5. If loading fails, send addin.log (path above). If no log exists, run the 64-bit RegAsm manually as admin and record its output.
6. Only enable Start Up after the add-in loads successfully. You can also run DXF_Exporter.exe directly.

## Acceptance tests still required
- Clean install and upgrade V2.0, launch/disable/re-enable, restart, uninstall.
- Single-body Sheet Metal, flat and bent parts; nested assembly, duplicate configuration, missing/suppressed component.
- Confirm DXF opens, units and scale 1:1, contours/holes, bend layers, no duplicate entities.
- Validate on licensed SOLIDWORKS 2022 service packs. CI builds only; it does not run SOLIDWORKS.

## Known limitations
Multi-body Sheet Metal, planar-face export, production nesting, exact DXF curves/layers and contour checking remain unimplemented or unvalidated. Nesting output approximates curves as lines, loses layers, and is ONLY a preview; do not cut from it. Source DXFs must also be inspected before production.
