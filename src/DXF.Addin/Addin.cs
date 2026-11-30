using System;using System.IO;using System.Diagnostics;using System.Runtime.InteropServices;using Microsoft.Win32;using SolidWorks.Interop.swpublished;
namespace DXF {
[ComVisible(true),Guid("A4A0F398-ACB5-4A8C-9A1B-82294C1C824E"),ProgId("DXF.Exporter.Addin"),ClassInterface(ClassInterfaceType.AutoDispatch)]
public class Addin : ISwAddin {
 dynamic sw,manager; const int Group=82462;
 public bool ConnectToSW(object ThisSW,int Cookie){
 try{sw=ThisSW;sw.SetAddinCallbackInfo2(0,this,Cookie);manager=sw.GetCommandManager(Cookie);int errors=0;
 dynamic group=manager.CreateCommandGroup2(Group,"DXF Exporter V2.0","Xuất DXF","DXF Exporter", -1,true,ref errors);
 group.AddCommandItem2("DXF Exporter",-1,"Mở ứng dụng xuất DXF","DXF Exporter",-1,"Launch","Enable",0,3);
 group.HasMenu=true;group.HasToolbar=true;group.Activate();return true;
 }catch(Exception ex){System.Windows.Forms.MessageBox.Show(ex.Message,"DXF Exporter");return false;}}
 public bool DisconnectFromSW(){try{if(manager!=null)manager.RemoveCommandGroup2(Group,true);}catch{}manager=null;sw=null;return true;}
 public int Enable(){return 1;}
 public void Launch(){try{Process.Start(Path.Combine(Path.GetDirectoryName(typeof(Addin).Assembly.Location),"DXF_Exporter.exe"));}catch(Exception ex){System.Windows.Forms.MessageBox.Show(ex.Message);}}
 [ComRegisterFunction] public static void Register(Type t){using(var k=Registry.LocalMachine.CreateSubKey(@"SOFTWARE\SolidWorks\Addins\{"+t.GUID.ToString()+"}")){k.SetValue(null,0,RegistryValueKind.DWord);k.SetValue("Title","DXF Exporter V2.0");k.SetValue("Description","C# DXF Exporter");}}
 [ComUnregisterFunction] public static void Unregister(Type t){Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\SolidWorks\Addins\{"+t.GUID.ToString()+"}",false);}
}}
