using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
namespace NoteTasker {
public static class KindDrawing {
 public static void Draw(Graphics g,bool note,Rectangle r,Color color) { var state=g.Save(); g.SmoothingMode=SmoothingMode.AntiAlias; g.TranslateTransform(r.X,r.Y); g.ScaleTransform(r.Width/20f,r.Height/20f); using(var p=new Pen(color,1.4f)) { if(note) { g.DrawLines(p,new[]{new Point(4,2),new Point(12,2),new Point(16,6),new Point(16,18),new Point(4,18),new Point(4,2)}); g.DrawLines(p,new[]{new Point(12,2),new Point(12,6),new Point(16,6)}); g.DrawLine(p,7,10,13,10); g.DrawLine(p,7,13,12,13); } else { using(var path=Theme.Rounded(new Rectangle(2,2,16,16),4)) g.DrawPath(p,path); g.DrawLines(p,new[]{new Point(6,10),new Point(9,13),new Point(14,7)}); } } g.Restore(state); }
}
public class PinButton:Button {
 public bool Pinned; bool useDoubleGestures; public bool UseDoubleGestures { get { return useDoubleGestures; } set { useDoubleGestures=value; SetStyle(ControlStyles.StandardDoubleClick,value); } } Timer singleClick; bool mouseGesture, doubleGesture;
 protected override void OnMouseDown(MouseEventArgs e) { if(e.Button==MouseButtons.Left) { mouseGesture=true; doubleGesture=false; } base.OnMouseDown(e); }
 protected override void OnClick(EventArgs e) { if(!UseDoubleGestures||!mouseGesture) { base.OnClick(e); return; } if(doubleGesture) return; if(singleClick==null) { singleClick=new Timer { Interval=SystemInformation.DoubleClickTime }; singleClick.Tick+=(s,a)=>{ singleClick.Stop(); mouseGesture=false; base.OnClick(EventArgs.Empty); }; } singleClick.Stop(); singleClick.Start(); }
 protected override void OnDoubleClick(EventArgs e) { if(UseDoubleGestures) { if(singleClick!=null) singleClick.Stop(); doubleGesture=true; mouseGesture=false; } base.OnDoubleClick(e); }
 protected override void Dispose(bool disposing) { if(disposing&&singleClick!=null) singleClick.Dispose(); base.Dispose(disposing); }

 public PinButton() { SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true); Size=new Size(30,30); FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0; BackColor=Theme.Surface; Cursor=Cursors.Hand; AccessibleName=L.T("Ghim"); }
 protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Parent==null?Theme.Surface:Parent.BackColor); PinDrawing.Draw(e.Graphics,new Rectangle((Width-18)/2,(Height-22)/2,18,22),Pinned?Theme.Blue:Theme.Muted); }
}
public class ReminderToast:Form {
 protected override bool ShowWithoutActivation { get { return true; } }
 protected override CreateParams CreateParams { get { var p=base.CreateParams; p.ExStyle|=0x08000000; return p; } }
 protected override void WndProc(ref Message m) { if(m.Msg==0x21) { m.Result=new IntPtr(3); return; } base.WndProc(ref m); }
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData) { Keys key=keyData&Keys.KeyCode; if(key==Keys.Enter||key==Keys.Space) return true; return base.ProcessCmdKey(ref msg,keyData); }
}
public class ConfirmPopup:Form {
 public ConfirmPopup(string message) { Text="NoteTasker"; Font=Theme.Normal; BackColor=Theme.Surface; FormBorderStyle=FormBorderStyle.FixedToolWindow; StartPosition=FormStartPosition.CenterParent; ShowInTaskbar=false; ClientSize=new Size(320,152); Controls.Add(new Label { Text=message,Font=Theme.Bold,ForeColor=Theme.Ink,Left=22,Top=24,Width=276,Height=50 }); var cancel=Theme.Button(L.T("Hủy"),()=>{ DialogResult=DialogResult.Cancel; Close(); },false); cancel.SetBounds(22,96,130,34); var remove=Theme.Button(DataText.T("Xóa","Delete"),()=>{ DialogResult=DialogResult.Yes; Close(); },true); remove.SetBounds(166,96,132,34); Controls.Add(cancel); Controls.Add(remove); CancelButton=cancel; AcceptButton=cancel; }
 public static bool Ask(Control owner,string message) { using(var form=new ConfirmPopup(message)) return form.ShowDialog(owner.FindForm())==DialogResult.Yes; }
}
public class DayAgenda:Form {
 public Note Selected;
 public DayAgenda(DateTime day,List<Note> items) { Text=day.ToString("dd/MM/yyyy"); Font=Theme.Normal; BackColor=Theme.Surface; StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.SizableToolWindow; ClientSize=new Size(420,440); MinimumSize=new Size(300,240); var list=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16) }; Controls.Add(list); foreach(var item in items.Distinct()) { Note n=item; var button=Theme.Button(n.Title,()=>{ Selected=n; DialogResult=DialogResult.OK; Close(); },false); button.Height=Math.Max(54,TextRenderer.MeasureText(n.Title,Theme.Normal,new Size(340,1000),TextFormatFlags.WordBreak).Height+24); button.Width=360; button.TextAlign=ContentAlignment.MiddleLeft; list.Controls.Add(button); } list.Resize+=(s,e)=>{ foreach(Control c in list.Controls) { c.Width=Math.Max(180,list.ClientSize.Width-40); c.Height=Math.Max(54,TextRenderer.MeasureText(c.Text,Theme.Normal,new Size(c.Width-24,1000),TextFormatFlags.WordBreak).Height+24); } }; }
}
}
