using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace NoteTasker {
public class ImageViewer:Form {
 readonly Bitmap bitmap;
 public ImageViewer(string path) {
  using(var source=Image.FromFile(path)) bitmap=new Bitmap(source);
  Text=DataText.T("Xem ảnh · NoteTasker","Image · NoteTasker"); BrandIcons.Apply(this); BackColor=Theme.Surface; StartPosition=FormStartPosition.CenterParent;
  Size=new Size(Math.Min(1000,Screen.PrimaryScreen.WorkingArea.Width-60),Math.Min(740,Screen.PrimaryScreen.WorkingArea.Height-60)); MinimumSize=new Size(300,240);
  var picture=new PictureBox { Dock=DockStyle.Fill,Image=bitmap,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Theme.Field };
  var copy=Theme.Button(DataText.T("Sao chép ảnh · Ctrl+C","Copy image · Ctrl+C"),()=>Clipboard.SetImage(bitmap),false); copy.Dock=DockStyle.Bottom; copy.Height=44;
  Controls.Add(picture); Controls.Add(copy); KeyPreview=true; KeyDown+=(s,e)=>{ if(e.Control&&e.KeyCode==Keys.C) { Clipboard.SetImage(bitmap); e.SuppressKeyPress=true; } if(e.KeyCode==Keys.Escape) Close(); };
 }
 protected override void Dispose(bool disposing) { if(disposing) bitmap.Dispose(); base.Dispose(disposing); }
}
}
