# DXF Exporter V2.1.2 Preview — C# / WPF x64

Target: SOLIDWORKS 2022 (API major 30), .NET Framework 4.8. No Python.
This is a compatibility preview, not a production-certified release.

## V2.1.2 export hotfix
- Fix the still-failing standalone export path by using strongly typed SOLIDWORKS 2022 API interfaces throughout, including ISldWorks, IModelDoc2, IAssemblyDoc, IComponent2, IPartDoc and IBody2. No late-bound dynamic COM calls in the export flow.
- Call ActivateDoc3 with the ref error parameter required by the pinned 30.5.1 interop assembly and verify the activated path and configuration before exporting.
- Keep export failures in the UI log; persistent detail is written to `%LOCALAPPDATA%\DXF Exporter\export.log` with stage, HRESULT, exception stack, app/interop version, and SOLIDWORKS revision.
- Retain only single-solid-body sheet metal as the supported export type; no change to original file saving and nesting remains a preview only.
- CI verifies the executable's typed SOLIDWORKS reference matches the packaged DLL. Real SOLIDWORKS export remains a required workstation test.

## V2.1.1 hotfix
- Fix the V2.1 CI compiler error CS0104 (System.Environment vs SOLIDWORKS Environment); the previous V2.1 build did not produce an installer.
- Upgrade unregisters the prior add-in DLL before overwriting it and registers the replacement with 64-bit RegAsm.
- Build verifies COM registration/unregistration and default-disabled startup on Windows. This is not a SOLIDWORKS runtime test.
- Startup log includes assembly version and path, and uses a fresh command group ID while clearing the two prior groups.

## V2.1 changes
- Strongly typed SOLIDWORKS interop 30.5.1 for add-in startup.
- Menu-only command group with a new group ID; avoids iconless toolbar and old cached command group.
- Startup registration is disabled by default to avoid blocking SOLIDWORKS startup.
- Diagnostic log: %LOCALAPPDATA%\DXF Exporter\addin.log (stage, HRESULT, exception).
- Installer checks 64-bit RegAsm exit status; CI checks packaged DLLs and installer EXE.
- Activates each Part before DXF export, checks matching path, restores original configuration and active document, rejects empty outputs.
- Existing standalone WPF UI and preliminary nesting preview retained.

## Install and test on a SOLIDWORKS 2022 PC
1. Exit SOLIDWORKS and DXF Exporter. Download the V2.1.2 artifact from Actions on develop/v2-csharp.
2. Extract and run DXF_Exporter_V2_1_2_Preview_Setup_x64.exe as administrator.
3. Open SOLIDWORKS, Tools > Add-Ins, tick DXF Exporter V2.1.2 in Active Add-ins only.
4. Open DXF Exporter from the menu; verify the WPF app launches.
5. If loading fails, send addin.log (path above). If the old title `DXF Exporter` appears in a modal error, confirm that the old V2.0 add-in was removed and the installed title in Tools > Add-Ins is V2.1.2. If no log exists, run the 64-bit RegAsm manually as admin and record its output.
6. Only enable Start Up after the add-in loads successfully. For export failures, send export.log (not addin.log) from %LOCALAPPDATA%\DXF Exporter. You can also run DXF_Exporter.exe directly.

## Acceptance tests still required
- Clean install and upgrade V2.0, launch/disable/re-enable, restart, uninstall.
- Single-body Sheet Metal, flat and bent parts; nested assembly, duplicate configuration, missing/suppressed component.
- Confirm DXF opens, units and scale 1:1, contours/holes, bend layers, no duplicate entities.
- Validate on licensed SOLIDWORKS 2022 service packs. CI builds only; it does not run SOLIDWORKS.

## Known limitations
Multi-body Sheet Metal, planar-face export, production nesting, exact DXF curves/layers and contour checking remain unimplemented or unvalidated. Nesting output approximates curves as lines, loses layers, and is ONLY a preview; do not cut from it. Source DXFs must also be inspected before production.
