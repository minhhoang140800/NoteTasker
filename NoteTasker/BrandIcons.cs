using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace NoteTasker {
public static class BrandIcons {
 static readonly Dictionary<string,Icon> cache=new Dictionary<string,Icon>();
 static readonly List<WeakReference> windows=new List<WeakReference>();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr kind,IntPtr icon);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static BrandIcons(){ThemeEngine.Changed+=colors=>{foreach(var item in windows.ToArray()){var form=item.Target as Form;if(form==null||form.IsDisposed)windows.Remove(item);else Refresh(form);}};}
 public static Icon Get(int size){string key=ThemeEngine.Name+":"+size;Icon icon;if(cache.TryGetValue(key,out icon))return icon;using(var large=new Bitmap(size*4,size*4))using(var graphics=Graphics.FromImage(large)){Draw(graphics,new Rectangle(0,0,large.Width,large.Height));using(var small=new Bitmap(size,size))using(var output=Graphics.FromImage(small)){output.InterpolationMode=InterpolationMode.HighQualityBicubic;output.PixelOffsetMode=PixelOffsetMode.HighQuality;output.DrawImage(large,new Rectangle(0,0,size,size));IntPtr handle=small.GetHicon();try{using(var wrapper=Icon.FromHandle(handle))icon=(Icon)wrapper.Clone();}finally{DestroyIcon(handle);}}}cache[key]=icon;return icon;}
 public static void Refresh(Form form){form.Icon=Get(32);if(!form.IsHandleCreated)return;int dpi;using(var g=Graphics.FromHwnd(form.Handle))dpi=(int)Math.Round(g.DpiX);SendMessage(form.Handle,0x80,IntPtr.Zero,Get((int)Math.Round(16*dpi/96.0)).Handle);SendMessage(form.Handle,0x80,(IntPtr)1,Get((int)Math.Round(32*dpi/96.0)).Handle);}
 public static void Apply(Form form){if(!windows.Exists(w=>w.Target==form))windows.Add(new WeakReference(form));form.Icon=Get(32);form.HandleCreated+=(s,e)=>Refresh(form);}
 public static void Draw(Graphics g,Rectangle rectangle) {
  var state=g.Save(); g.SmoothingMode=SmoothingMode.AntiAlias; g.TranslateTransform(rectangle.X,rectangle.Y); g.ScaleTransform(rectangle.Width/256f,rectangle.Height/256f);
  using(var shape=new GraphicsPath()) { shape.AddArc(4,4,56,56,180,90); shape.AddArc(196,4,56,56,270,90); shape.AddArc(196,196,56,56,0,90); shape.AddArc(4,196,56,56,90,90); shape.CloseFigure(); using(var brush=new LinearGradientBrush(new Point(0,0),new Point(256,256),ThemeEngine.Accent(ThemeEngine.Name,false),Theme.Gradient)) g.FillPath(brush,shape); }
  using(var page=new GraphicsPath()) { page.AddPolygon(new[]{new PointF(60,44),new PointF(150,44),new PointF(200,94),new PointF(200,212),new PointF(60,212)}); g.FillPath(Brushes.White,page); }
  using(var brush=new SolidBrush(ThemeEngine.Mix(ThemeEngine.Accent(ThemeEngine.Name,false),Color.White,.82))) g.FillPolygon(brush,new[]{new PointF(150,44),new PointF(150,94),new PointF(200,94)});
  using(var pen=new Pen(ThemeEngine.Accent(ThemeEngine.Name,false),17)) { pen.StartCap=pen.EndCap=LineCap.Round; pen.LineJoin=LineJoin.Round; g.DrawLines(pen,new[]{new PointF(84,136),new PointF(112,166),new PointF(174,112)}); }
  g.Restore(state);
 }
}
}
