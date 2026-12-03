using System;using System.Collections.Generic;using System.Linq;using System.IO;using System.Runtime.InteropServices;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using Line = System.Windows.Shapes.Line;using System.Threading.Tasks;using System.Diagnostics;using System.Globalization;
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
 static int DocumentType(dynamic m){string p=(string)m.GetPathName();string ext=Path.GetExtension(p);if(string.Equals(ext,".sldprt",StringComparison.OrdinalIgnoreCase))return 1;if(string.Equals(ext,".sldasm",StringComparison.OrdinalIgnoreCase))return 2;return 0;}
 class Job{public dynamic Doc;public string Path,Config;public int Qty;}
 async void Export(object s,RoutedEventArgs e){
  if(running)return;running=true;stop=paused=false;var timer=Stopwatch.StartNew();int ok=0,bad=0; dynamic sw=null; string originalTitle=null;
  try{
   sw=Marshal.GetActiveObject("SldWorks.Application");dynamic doc=sw.ActiveDoc;
   if(doc==null)throw new Exception("Mở Part hoặc Assembly trước.");
   originalTitle=(string)doc.GetTitle();
   var jobs=new Dictionary<string,Job>(StringComparer.OrdinalIgnoreCase);
   Action<dynamic,string,string> add=(m,p,c)=>{if(string.IsNullOrWhiteSpace(p)){Say("Bỏ qua Part chưa lưu");return;}
    string key=p+"|"+c;if(jobs.ContainsKey(key))jobs[key].Qty++;else jobs[key]=new Job{Doc=m,Path=p,Config=c,Qty=1};};
   int type=DocumentType(doc);
   if(type==1)add(doc,doc.GetPathName(),doc.ConfigurationManager.ActiveConfiguration.Name);
   else if(type==2){doc.ResolveAllLightWeightComponents(false);foreach(dynamic comp in (Array)(doc.GetComponents(false)??new object[0])){
    if(comp.IsSuppressed())continue;dynamic m=comp.GetModelDoc2();if(m==null){Say("Chưa resolve: "+comp.Name2);continue;}
    if(DocumentType(m)==1)add(m,comp.GetPathName(),comp.ReferencedConfiguration);
   }}else throw new Exception("Chỉ hỗ trợ Part / Assembly");
   Directory.CreateDirectory(folder);items.Clear();plan=null;int n=0;
   foreach(var j in jobs.Values){
    while(paused&&!stop)await Task.Delay(150);if(stop)break;dynamic m=j.Doc;string old=null;
    try{
     int activationError=0;
     dynamic activated=sw.ActivateDoc3((string)m.GetTitle(),false,2,ref activationError);
     if(activated==null || !string.Equals((string)activated.GetPathName(),j.Path,StringComparison.OrdinalIgnoreCase))throw new Exception("Không kích hoạt đúng Part: "+activationError);
     m=activated; old=m.ConfigurationManager.ActiveConfiguration.Name;
     if(!m.ShowConfiguration2(j.Config))throw new Exception("Không mở được configuration");
     m.ClearSelection2(true);
     var bodies=(Array)(m.GetBodies2(0,false)??new object[0]);int count=0;
     foreach(dynamic b in bodies)if(b.IsSheetMetal())count++;
     if(count!=1)throw new Exception("Chỉ hỗ trợ Sheet Metal đơn thân; nhiều thân chưa triển khai");
     string name=Path.GetFileNameWithoutExtension(j.Path)+"_"+j.Config;
     foreach(char ch in Path.GetInvalidFileNameChars())name=name.Replace(ch,'_');
     string p=Path.Combine(folder,name+"_Q"+j.Qty+".dxf");int suffix=1;
     while(File.Exists(p))p=Path.Combine(folder,name+"_Q"+j.Qty+"_"+suffix+++".dxf");
     bool result=m.ExportToDWG2(p,j.Path,1,true,null,false,false,1|(Bends.IsChecked==true?4:0),null);
     if(!result||!File.Exists(p)||new FileInfo(p).Length==0){if(File.Exists(p))File.Delete(p);throw new Exception("ExportToDWG2 thất bại hoặc file rỗng");}
     ok++;Add(p,j.Qty);Say("Đã xuất "+p);
    }catch(Exception ex){bad++;Say(j.Path+": "+ex.Message+" | HRESULT=0x"+ex.HResult.ToString("X8"));}
    finally{if(old!=null)try{m.ShowConfiguration2(old);}catch(Exception ex){Say("Khôi phục cấu hình: "+ex.Message);}}
    n++;Progress.Value=100.0*n/Math.Max(1,jobs.Count);
    Stats.Text=$"Đã xuất {ok} | Bỏ qua {bad} | {timer.Elapsed:mm\\:ss} | {n}/{jobs.Count}";
    Render();await Task.Delay(10);
   }
  }catch(Exception ex){Say(ex.Message);MessageBox.Show(ex.Message);}
  finally{if(sw!=null&&originalTitle!=null)try{int restoreError=0;sw.ActivateDoc3(originalTitle,false,2,ref restoreError);}catch(Exception ex){Say("Khôi phục tài liệu: "+ex.Message);} running=false;Say(stop?"Đã dừng":"Kết thúc");}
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