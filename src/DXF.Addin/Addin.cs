using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using SolidWorks.Interop.sldworks;
using Environment = System.Environment;
using SolidWorks.Interop.swpublished;

namespace DXF {
 [ComVisible(true), Guid("A4A0F398-ACB5-4A8C-9A1B-82294C1C824E"),
  ProgId("DXF.Exporter.Addin"), ClassInterface(ClassInterfaceType.AutoDispatch)]
 public class Addin : ISwAddin {
  private SldWorks sw;
  private CommandManager manager;
  private CommandGroup group;
  private const int GroupId = 82464; // avoid old V2.0/V2.1 cached command groups
  private static readonly int[] OldGroupIds = { 82462, 82463 };
  private string stage = "initial";
  private static string LogPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DXF Exporter", "addin.log");
  private static void Log(string message) {
   try {
    Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
    File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [V2.1.2] " + message + Environment.NewLine);
   } catch { }
  }
  public bool ConnectToSW(object ThisSW, int Cookie) {
   try {
    stage = "Cast SldWorks"; Log(stage + " assembly=" + typeof(Addin).Assembly.FullName + " path=" + typeof(Addin).Assembly.Location);
    sw = (SldWorks)ThisSW;
    stage = "SetAddinCallbackInfo2"; Log(stage);
    if (!sw.SetAddinCallbackInfo2(0, this, Cookie))
     throw new InvalidOperationException("SetAddinCallbackInfo2 returned false.");
    stage = "GetCommandManager"; Log(stage);
    manager = sw.GetCommandManager(Cookie);
    if (manager == null) throw new InvalidOperationException("CommandManager is null.");
    foreach (int oldId in OldGroupIds) {
     try { manager.RemoveCommandGroup2(oldId, false); }
     catch (Exception ex) { Log("Old group cleanup id=" + oldId + ": " + ex); }
    }
    stage = "CreateCommandGroup2"; Log(stage);
    int error = 0;
    group = manager.CreateCommandGroup2(GroupId, "DXF Exporter V2.1.2", "Export DXF", "DXF Exporter", -1, true, ref error);
    Log("CreateCommandGroup2 error=" + error);
    if (group == null) throw new InvalidOperationException("Cannot create command group: " + error);
    stage = "AddCommandItem2 (menu only)"; Log(stage);
    int index = group.AddCommandItem2("Open DXF Exporter", -1, "Open DXF Exporter V2.1.2", "DXF Exporter", -1, nameof(Launch), nameof(Enable), 1, 1);
    if (index < 0) throw new InvalidOperationException("AddCommandItem2 returned " + index);
    stage = "Activate menu"; Log(stage);
    group.HasMenu = true;
    group.HasToolbar = false;
    if (!group.Activate()) throw new InvalidOperationException("Command group activation failed.");
    Log("ConnectToSW succeeded."); return true;
   } catch (Exception ex) {
    Log("FAILED stage=" + stage + " HRESULT=0x" + ex.HResult.ToString("X8") + Environment.NewLine + ex);
    Cleanup();
    // Avoid a modal dialog blocking SOLIDWORKS startup. Details remain in the log.
    return false;
   }
  }
  private void Cleanup() {
   try { if (manager != null && group != null) manager.RemoveCommandGroup2(GroupId, true); }
   catch (Exception ex) { Log("Cleanup: " + ex); }
   group = null; manager = null; sw = null;
  }
  public bool DisconnectFromSW() { Cleanup(); Log("DisconnectToSW"); return true; }
  public int Enable() { return 1; }
  public void Launch() {
   try {
    string exe = Path.Combine(Path.GetDirectoryName(typeof(Addin).Assembly.Location), "DXF_Exporter.exe");
    if (!File.Exists(exe)) throw new FileNotFoundException("DXF_Exporter.exe missing", exe);
    Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true });
   } catch (Exception ex) { Log(ex.ToString()); MessageBox.Show(ex.Message, "DXF Exporter V2.1.2"); }
  }
  private static string KeyName(Type t) => "{" + t.GUID.ToString().ToUpperInvariant() + "}";
  [ComRegisterFunction] public static void Register(Type t) {
   using (var h = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
   using (var k = h.CreateSubKey(@"SOFTWARE\SolidWorks\Addins\" + KeyName(t))) {
    k.SetValue(null, 0, RegistryValueKind.DWord);
    k.SetValue("Title", "DXF Exporter V2.1.2"); k.SetValue("Description", "DXF Exporter C# - SOLIDWORKS 2022");
   }
   using (var k = Registry.CurrentUser.CreateSubKey(@"Software\SolidWorks\AddInsStartup\" + KeyName(t)))
    k.SetValue(null, 0, RegistryValueKind.DWord); // enable manually after first successful load
  }
  [ComUnregisterFunction] public static void Unregister(Type t) {
   using (var h = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
    h.DeleteSubKeyTree(@"SOFTWARE\SolidWorks\Addins\" + KeyName(t), false);
   Registry.CurrentUser.DeleteSubKeyTree(@"Software\SolidWorks\AddInsStartup\" + KeyName(t), false);
  }
 }
}
