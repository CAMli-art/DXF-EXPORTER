using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Globalization;
namespace DXF {
public class Seg {public double X,Y,U,V;public Seg(double x,double y,double u,double v){X=x;Y=y;U=u;V=v;}}
public class Item {public string Path;public int Qty;public bool Selected=true;public GeometryFile Geo;}
public class GeometryFile {
 public List<Seg> Lines=new List<Seg>();public bool Approximate;
 public double MinX=>Lines.Min(s=>Math.Min(s.X,s.U));public double MinY=>Lines.Min(s=>Math.Min(s.Y,s.V));
 public double Width=>Lines.Max(s=>Math.Max(s.X,s.U))-MinX;public double Height=>Lines.Max(s=>Math.Max(s.Y,s.V))-MinY;
 public static GeometryFile Read(string p){
  var a=File.ReadAllLines(p);if(a.Length%2!=0)throw new Exception("DXF ASCII không hợp lệ");
  var g=new GeometryFile();bool entities=false;int units=-1;
  for(int i=0;i+1<a.Length;i+=2){
   string code=a[i].Trim(),v=a[i+1].Trim();
   if(code=="9"&&v=="$INSUNITS"&&i+3<a.Length)int.TryParse(a[i+3].Trim(),out units);
   if(code=="2"&&v=="ENTITIES")entities=true;
   if(code=="0"&&v=="ENDSEC")entities=false;
   if(!entities||code!="0")continue;
   int j=i+2;var vals=new List<KeyValuePair<string,string>>();
   while(j+1<a.Length&&a[j].Trim()!="0"){vals.Add(new KeyValuePair<string,string>(a[j].Trim(),a[j+1].Trim()));j+=2;}
   Func<string,double> d=k=>double.Parse(vals.FirstOrDefault(x=>x.Key==k).Value??"0",CultureInfo.InvariantCulture);
   if(v=="LINE")g.Lines.Add(new Seg(d("10"),d("20"),d("11"),d("21")));
   else if(v=="CIRCLE"||v=="ARC"){
    g.Approximate=true;double x=d("10"),y=d("20"),r=d("40"),start=v=="ARC"?d("50"):0,end=v=="ARC"?d("51"):360;
    if(end<start)end+=360;
    for(int k=0;k<96;k++){double t=(start+(end-start)*k/96)*Math.PI/180,u=(start+(end-start)*(k+1)/96)*Math.PI/180;g.Lines.Add(new Seg(x+r*Math.Cos(t),y+r*Math.Sin(t),x+r*Math.Cos(u),y+r*Math.Sin(u)));}
   }else if(v=="LWPOLYLINE"){
    g.Approximate=true;var pts=new List<double[]>();
    foreach(var pair in vals){if(pair.Key=="10")pts.Add(new[]{double.Parse(pair.Value,CultureInfo.InvariantCulture),0.0});if(pair.Key=="20"&&pts.Count>0)pts.Last()[1]=double.Parse(pair.Value,CultureInfo.InvariantCulture);}
    for(int k=1;k<pts.Count;k++)g.Lines.Add(new Seg(pts[k-1][0],pts[k-1][1],pts[k][0],pts[k][1]));
    if(pts.Count>1&&((int)d("70")&1)!=0)g.Lines.Add(new Seg(pts.Last()[0],pts.Last()[1],pts[0][0],pts[0][1]));
   }else g.Approximate=true;
   i=j-2;
  }
  if(units!=4&&units!=0&&units!=-1)throw new Exception("Chỉ hỗ trợ mm");
  if(g.Lines.Count==0)throw new Exception("Không có biên dạng hỗ trợ");
  return g;
 }
 public static void WritePreview(string path,List<Placement> plan,double length){
  using(var w=new StreamWriter(path)){
   Action<int,object> pair=(c,v)=>{w.WriteLine(c);w.WriteLine(Convert.ToString(v,CultureInfo.InvariantCulture));};
   pair(0,"SECTION");pair(2,"HEADER");pair(9,"$INSUNITS");pair(70,4);pair(0,"ENDSEC");
   pair(0,"SECTION");pair(2,"ENTITIES");
   foreach(var p in plan)foreach(var s in p.Transformed()){
    pair(0,"LINE");pair(8,"PREVIEW_ONLY_DO_NOT_CUT");pair(10,s.X+p.Sheet*(length+50));pair(20,s.Y);pair(30,0);pair(11,s.U+p.Sheet*(length+50));pair(21,s.V);pair(31,0);
   }
   pair(0,"ENDSEC");pair(0,"EOF");
  }
 }
}
public class Placement {
 public Item Item;public int Sheet;public double X,Y;public bool Rotate;
 public IEnumerable<Seg> Transformed(){
  var g=Item.Geo;
  foreach(var s in g.Lines){double a=s.X-g.MinX,b=s.Y-g.MinY,c=s.U-g.MinX,d=s.V-g.MinY;
   yield return Rotate?new Seg(X+g.Height-b,Y+a,X+g.Height-d,Y+c):new Seg(X+a,Y+b,X+c,Y+d);}
 }
}
public static class Packing {
 public static List<Placement> Make(IEnumerable<Item> source,double l,double w,double m,double gap){
  if(new[]{l,w,m,gap}.Any(v=>double.IsNaN(v)||double.IsInfinity(v))||m<0||gap<0||l<=2*m||w<=2*m)throw new Exception("Thông số không hợp lệ");
  var result=new List<Placement>();double x=m,y=m,row=0;int sheet=0;
  foreach(var i in source.OrderByDescending(i=>Math.Max(i.Geo.Width,i.Geo.Height))){
   for(int n=0;n<i.Qty;n++){bool placed=false;
    for(int attempt=0;attempt<3&&!placed;attempt++){
     foreach(bool rot in new[]{false,true}){double a=rot?i.Geo.Height:i.Geo.Width,b=rot?i.Geo.Width:i.Geo.Height;
      if(x+a<=l-m&&y+b<=w-m){result.Add(new Placement{Item=i,Sheet=sheet,X=x,Y=y,Rotate=rot});x+=a+gap;row=Math.Max(row,b);placed=true;break;}}
     if(!placed){if(attempt==0){x=m;y+=row+gap;row=0;}else if(attempt==1){sheet++;x=y=m;row=0;}}
    }
    if(!placed)throw new Exception("Chi tiết vượt khổ tấm: "+i.Path);
   }
  }
  if(result.Count==0)throw new Exception("Chưa chọn chi tiết");return result;
 }
}
}