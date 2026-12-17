using System;using System.Collections.Generic;using System.Linq;using System.IO;using System.Runtime.InteropServices;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using Line = System.Windows.Shapes.Line;using System.Threading.Tasks;using System.Diagnostics;using System.Globalization;
using SW = SolidWorks.Interop.sldworks;
namespace DXF {
public partial class Main : Window {
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"DXF Export");bool running,paused,stop;
 List<Item> items=new List<Item>();List<Placement> plan;double sheetL,sheetW;
 public Main(){InitializeComponent(); foreach(var t in new[]{L,W,M,G}) t.TextChanged+=(a,b)=>plan=null;}
 void Say(string s){Log.AppendText(DateTime.Now.ToString("HH:mm:ss ")+s+"\n");Log.ScrollToEnd();}
 void Folder(object s,RoutedEventArgs e){using(var d=new System.Windows.Forms.FolderBrowserDialog()){if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK)folder=d.SelectedPath;}Say(folder);}
 void OpenFolder(object s,RoutedEventArgs e){Directory.CreateDirectory(folder);Process.Start("explorer.exe",folder);}
 void Pause(object s,RoutedEventArgs e){paused=!paused;Say(paused?"Tạm dừng":"Tiếp tục");}
 void Stop(object s,RoutedEventArgs e){stop=true;paused=false;}
 void Load(object s,RoutedEventArgs e){if(running)return;plan=null;var d=new Microsoft.Win32.OpenFileDialog{Filter="DXF|*.dxf",Multiselect=true};if(d.ShowDialog()==true){foreach(var p in d.FileNames)Add(p,1);Render();}}
 void Filter(object s,TextChangedEventArgs e){if(Cards!=null)Render();}
 void Add(string p,int qty){try{var item=new Item{Path=p,Qty=qty,Geo=GeometryFile.Read(p)};items.RemoveAll(x=>x.Path==p);items.Add(item);}catch(Exception ex){Say(p+": "+ex.Message);}}
 void Render(){Cards.Children.Clear();foreach(var i in items.Where(x=>Path.GetFileName(x.Path).IndexOf(Search.Text,StringComparison.OrdinalIgnoreCase)>=0)){
 var panel=new StackPanel{Width=245,Margin=new Thickness(5),Background=new SolidColorBrush(Color.FromRgb(20,43,65))};
 var check=new CheckBox{Content=Path.GetFileName(i.Path),IsChecked=i.Selected};check.Checked+=(s,e)=>{i.Selected=true;plan=null;};check.Unchecked+=(s,e)=>{i.Selected=false;plan=null;};
 panel.Children.Add(check);panel.Children.Add(Draw(i.Geo,235,130));panel.Children.Add(new TextBlock{Text=$"{i.Geo.Width:F2} × {i.Geo.Height:F2} mm | SL"});
 var q=new TextBox{Text=i.Qty.ToString()};q.TextChanged+=(s,e)=>{int n;if(int.TryParse(q.Text,out n)&&n>0&&n<=10000){i.Qty=n;plan=null;}};panel.Children.Add(q);Cards.Children.Add(panel);}}
 Canvas Draw(GeometryFile g,double w,double h){var c=new Canvas{Width=w,Height=h,Background=Brushes.Black};double k=Math.Min((w-12)/Math.Max(g.Width,1),(h-12)/Math.Max(g.Height,1));
 foreach(var seg in g.Lines)c.Children.Add(new Line{X1=6+(seg.X-g.MinX)*k,Y1=h-6-(seg.Y-g.MinY)*k,X2=6+(seg.U-g.MinX)*k,Y2=h-6-(seg.V-g.MinY)*k,Stroke=Brushes.White,StrokeThickness=1});return c;}
 // Keep every SOLIDWORKS API call strongly typed: do not use late-bound dynamic/IDispatch.
 static readonly string ExportLogPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DXF Exporter","export.log");
 static void WriteExportLog(string message){
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(ExportLogPath));
   File.AppendAllText(ExportLogPath,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" [V2.1.2] "+message+Environment.NewLine);
  }catch{}
 }
 void ExportStage(ref string stage,string next){stage=next;WriteExportLog("STEP "+stage);}
 void ExportFailure(string stage,Exception ex){
  string summary=stage+" | HRESULT=0x"+ex.HResult.ToString("X8")+" | "+ex.Message;
  Say(summary);WriteExportLog("FAILED "+summary+Environment.NewLine+ex);
 }
 static int DocumentType(SW.IModelDoc2 model){
  string ext=Path.GetExtension(model.GetPathName());
  if(string.Equals(ext,".sldprt",StringComparison.OrdinalIgnoreCase))return 1;
  if(string.Equals(ext,".sldasm",StringComparison.OrdinalIgnoreCase))return 2;
  return 0;
 }
 static string ConfigName(SW.IModelDoc2 model){
  var configuration=model.ConfigurationManager?.ActiveConfiguration;
  if(configuration==null||string.IsNullOrWhiteSpace(configuration.Name))
   throw new InvalidOperationException("Không đọc được configuration đang hoạt động.");
  return configuration.Name;
 }
 static string ActivationName(SW.IModelDoc2 model){
  string path=model.GetPathName();
  return string.IsNullOrWhiteSpace(path)?model.GetTitle():Path.GetFileName(path);
 }
 class Job{public SW.IModelDoc2 Doc;public string Path,Config;public int Qty;}
 async void Export(object s,RoutedEventArgs e){
  if(running)return;
  running=true;stop=paused=false;Progress.Value=0;Stats.Text="Đang kết nối SolidWorks...";
  var timer=Stopwatch.StartNew();int ok=0,bad=0;bool fatal=false,activationAttempted=false;
  SW.ISldWorks sw=null;string originalName=null,originalPath=null,stage="Bắt đầu";
  bool includeBends=Bends.IsChecked==true;
  WriteExportLog("BEGIN assembly="+typeof(Main).Assembly.FullName+" interop="+typeof(SW.ISldWorks).Assembly.FullName+
   " 64bit="+Environment.Is64BitProcess);
  try{
   ExportStage(ref stage,"Kết nối tiến trình SolidWorks (ROT)");
   object instance;
   try{instance=Marshal.GetActiveObject("SldWorks.Application");}
   catch(COMException ex) when(ex.HResult==unchecked((int)0x800401E3)){
    throw new InvalidOperationException("Không tìm thấy SolidWorks đang chạy. Hãy mở SolidWorks và DXF Exporter cùng quyền người dùng.",ex);
   }
   ExportStage(ref stage,"Ép kiểu ISldWorks");
   sw=(SW.ISldWorks)instance;
   try{string version=sw.RevisionNumber();WriteExportLog("SOLIDWORKS revision="+version);Say("Đã kết nối SolidWorks "+version);}
   catch(Exception ex){WriteExportLog("RevisionNumber diagnostic: "+ex);}
   ExportStage(ref stage,"Đọc ActiveDoc");
   var doc=sw.ActiveDoc as SW.IModelDoc2;
   if(doc==null)throw new InvalidOperationException("Mở một file Part hoặc Assembly trong SolidWorks trước.");
   ExportStage(ref stage,"Đọc đường dẫn tài liệu");
   originalPath=doc.GetPathName();
   if(string.IsNullOrWhiteSpace(originalPath))throw new InvalidOperationException("Hãy lưu file Part hoặc Assembly trước khi xuất DXF.");
   originalName=ActivationName(doc);
   var jobs=new Dictionary<string,Job>(StringComparer.OrdinalIgnoreCase);
   Action<SW.IModelDoc2,string,string> add=(m,p,c)=>{
    if(string.IsNullOrWhiteSpace(p)||string.IsNullOrWhiteSpace(c)){bad++;Say("Bỏ qua Part chưa lưu hoặc thiếu configuration");return;}
    string key=p+"|"+c;
    if(jobs.ContainsKey(key))jobs[key].Qty++;
    else jobs[key]=new Job{Doc=m,Path=p,Config=c,Qty=1};
   };
   ExportStage(ref stage,"Kiểm tra loại tài liệu");
   int type=DocumentType(doc);
   if(type==1){
    ExportStage(ref stage,"Đọc configuration Part");
    add(doc,originalPath,ConfigName(doc));
   }else if(type==2){
    ExportStage(ref stage,"Ép kiểu IAssemblyDoc");
    var assembly=(SW.IAssemblyDoc)doc;
    ExportStage(ref stage,"ResolveAllLightWeightComponents");
    int resolve=assembly.ResolveAllLightWeightComponents(false);
    WriteExportLog("Resolve status="+resolve);
    ExportStage(ref stage,"GetComponents");
    var components=assembly.GetComponents(false) as Array;
    if(components!=null)foreach(object value in components){
     try{
      ExportStage(ref stage,"Đọc component");
      var comp=(SW.IComponent2)value;
      if(comp.IsSuppressed())continue;
      var m=comp.GetModelDoc2() as SW.IModelDoc2;
      if(m==null){bad++;Say("Chưa tải được component: "+comp.Name2);continue;}
      if(DocumentType(m)==1)add(m,comp.GetPathName(),comp.ReferencedConfiguration);
     }catch(Exception ex){bad++;ExportFailure(stage,ex);}
    }
   }else throw new InvalidOperationException("Chỉ hỗ trợ file Part (.SLDPRT) và Assembly (.SLDASM).");
   ExportStage(ref stage,"Kiểm tra danh sách Part");
   if(jobs.Count==0)throw new InvalidOperationException("Không có Part đã lưu và configuration hợp lệ để xuất.");
   Say("Tìm thấy "+jobs.Count+" Part/configuration khác nhau.");
   ExportStage(ref stage,"Tạo thư mục xuất");
   Directory.CreateDirectory(folder);items.Clear();plan=null;int n=0;
   foreach(var j in jobs.Values){
    while(paused&&!stop)await Task.Delay(150);if(stop)break;
    SW.IModelDoc2 m=j.Doc;string old=null,p=null;bool exported=false;
    try{
     ExportStage(ref stage,"Kích hoạt Part: "+j.Path);
     int activationError=0;
     activationAttempted=true;
     var activated=sw.ActivateDoc3(Path.GetFileName(j.Path),false,2,ref activationError) as SW.IModelDoc2;
     if(activated==null||!string.Equals(activated.GetPathName(),j.Path,StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException("Không kích hoạt đúng Part: "+activationError);
     m=activated;
     ExportStage(ref stage,"Đọc và chuyển configuration: "+j.Config);
     old=ConfigName(m);
     if(!string.Equals(old,j.Config,StringComparison.OrdinalIgnoreCase)&&!m.ShowConfiguration2(j.Config))
      throw new InvalidOperationException("Không mở được configuration: "+j.Config);
     if(!string.Equals(ConfigName(m),j.Config,StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException("SolidWorks chưa chuyển đúng configuration.");
     ExportStage(ref stage,"Rebuild Part");
     if(!m.EditRebuild3())throw new InvalidOperationException("Rebuild không thành công. Kiểm tra lỗi trong Part.");
     ExportStage(ref stage,"Ép kiểu IPartDoc");
     var part=(SW.IPartDoc)m;
     m.ClearSelection2(true);
     ExportStage(ref stage,"GetBodies2 / IsSheetMetal");
     var bodies=part.GetBodies2(0,false) as Array;
     int total=0,sheetMetal=0;
     if(bodies!=null)foreach(object value in bodies){
      var body=(SW.IBody2)value;total++;
      if(body.IsSheetMetal())sheetMetal++;
     }
     if(total!=1||sheetMetal!=1)
      throw new InvalidOperationException("Chỉ hỗ trợ Sheet Metal một solid body. Tổng solid="+total+", sheet metal="+sheetMetal+".");
     string name=Path.GetFileNameWithoutExtension(j.Path)+"_"+j.Config;
     foreach(char ch in Path.GetInvalidFileNameChars())name=name.Replace(ch,'_');
     p=Path.Combine(folder,name+"_Q"+j.Qty+".dxf");int suffix=1;
     while(File.Exists(p))p=Path.Combine(folder,name+"_Q"+j.Qty+"_"+suffix+++".dxf");
     ExportStage(ref stage,"IPartDoc.ExportToDWG2");
     int options=1|(includeBends?4:0);
     bool result=part.ExportToDWG2(p,j.Path,1,true,null,false,false,options,null);
     ExportStage(ref stage,"Kiểm tra file DXF");
     if(!result||!File.Exists(p)||new FileInfo(p).Length==0)
      throw new InvalidOperationException("ExportToDWG2 thất bại hoặc file rỗng.");
     exported=true;ok++;Add(p,j.Qty);Say("Đã xuất "+p);WriteExportLog("OK "+p);
    }catch(Exception ex){
     bad++;ExportFailure(stage,ex);
     if(!exported&&p!=null)try{if(File.Exists(p))File.Delete(p);}catch(Exception cleanup){WriteExportLog("Cleanup DXF: "+cleanup);}
    }finally{
     if(old!=null)try{
      if(!string.Equals(ConfigName(m),old,StringComparison.OrdinalIgnoreCase)&&!m.ShowConfiguration2(old))
       throw new InvalidOperationException("Không khôi phục được configuration "+old);
     }catch(Exception ex){ExportFailure("Khôi phục configuration",ex);}
    }
    n++;Progress.Value=100.0*n/Math.Max(1,jobs.Count);
    Stats.Text=$"Đã xuất {ok} | Bỏ qua/lỗi {bad} | {timer.Elapsed:mm\\:ss} | {n}/{jobs.Count}";
    Render();await Task.Delay(10);
   }
  }catch(Exception ex){
   fatal=true;ExportFailure(stage,ex);Stats.Text="Xuất DXF thất bại – xem nhật ký bên dưới";
   Say("Nhật ký chi tiết: "+ExportLogPath);
  }finally{
   if(sw!=null&&originalName!=null&&activationAttempted)try{
    int restoreError=0;
    var restored=sw.ActivateDoc3(originalName,false,1,ref restoreError) as SW.IModelDoc2;
    if(restored==null||!string.Equals(restored.GetPathName(),originalPath,StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException("Không khôi phục đúng tài liệu ban đầu: "+restoreError);
   }catch(Exception ex){ExportFailure("Khôi phục tài liệu",ex);}
   running=false;
   if(!fatal)Stats.Text=$"Đã xuất {ok} | Bỏ qua/lỗi {bad} | {timer.Elapsed:mm\\:ss}";
   Say(stop?"Đã dừng":fatal?"Kết thúc có lỗi":"Kết thúc: "+ok+" DXF, "+bad+" bỏ qua/lỗi.");
   WriteExportLog("END exported="+ok+" skipped/errors="+bad+" fatal="+fatal+" stopped="+stop);
  }
 }
 void Nest(object s,RoutedEventArgs e){if(running)return;
  try{
   sheetL=double.Parse(L.Text);sheetW=double.Parse(W.Text);
   double m=double.Parse(M.Text),gap=double.Parse(G.Text);
   plan=Packing.Make(items.Where(i=>i.Selected),sheetL,sheetW,m,gap);
   var win=new Window{Title="Xem trước xếp phôi (chỉ tham khảo)",Width=900,Height=650,Background=Brushes.Black};
   var stack=new StackPanel();foreach(var group in plan.GroupBy(p=>p.Sheet)){
    var geo=new GeometryFile();geo.Lines.Add(new Seg(0,0,sheetL,0));geo.Lines.Add(new Seg(sheetL,0,sheetL,sheetW));
    geo.Lines.Add(new Seg(sheetL,sheetW,0,sheetW));geo.Lines.Add(new Seg(0,sheetW,0,0));
    foreach(var p in group)geo.Lines.AddRange(p.Transformed());stack.Children.Add(Draw(geo,800,400));
   }
   win.Content=new ScrollViewer{Content=stack};win.Show();Say("Số tấm: "+plan.Select(p=>p.Sheet).Distinct().Count());
  }catch(Exception ex){plan=null;Say(ex.Message);}
 }
 void SaveNest(object s,RoutedEventArgs e){if(running)return;
  try{
   if(plan==null)throw new Exception("Xem trước xếp phôi trước");
   if(MessageBox.Show("DXF bố trí được xấp xỉ hóa bằng đoạn thẳng, mất layer và có thể sai hình học. CHỈ để tham khảo, KHÔNG dùng cắt laser. Bạn vẫn muốn lưu?", "Cảnh báo an toàn",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
   var d=new Microsoft.Win32.SaveFileDialog{Filter="DXF|*.dxf",FileName="Nesting_PREVIEW_ONLY_DO_NOT_CUT.dxf"};
   if(d.ShowDialog()==true){GeometryFile.WritePreview(d.FileName,plan,sheetL);Say("Đã lưu bản tham khảo; KHÔNG dùng cắt sản xuất.");}
  }catch(Exception ex){Say(ex.Message);}
 }
}
}