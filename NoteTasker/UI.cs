using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NoteTasker {
public static class Bell {
 static System.Media.SoundPlayer pop,complete;
 internal static Action<string> PlaybackOverride { get; set; }
 static void PlayResource(Store store,string name,ref System.Media.SoundPlayer player) {
  try { if(PlaybackOverride!=null) PlaybackOverride(name); else { if(player==null) { var stream=typeof(Bell).Assembly.GetManifestResourceStream("NoteTasker.Sound."+name); if(stream==null) throw new FileNotFoundException("Embedded sound missing"); var loaded=new System.Media.SoundPlayer(stream); loaded.Load(); player=loaded; } player.Play(); } store.Log("sound."+name.ToLowerInvariant()); }
  catch { store.Log("sound.unavailable"); }
 }
 public static void Play(Store store) { PlayResource(store,"Pop",ref pop); }
 public static void Complete(Store store) { PlayResource(store,"Complete",ref complete); }
}

public static class Theme {
 public static Color Blue=Color.FromArgb(135,98,203),Ink=Color.FromArgb(32,32,36),Muted=Color.FromArgb(115,113,124),Line=Color.FromArgb(238,235,244),Pale=Color.FromArgb(245,241,252);
 public static Color Field=Color.FromArgb(248,247,250),Entry=Color.FromArgb(245,241,252),TaskBackground=Color.White,Red=Color.FromArgb(219,78,79);
 public static Color Surface=Color.White,Sidebar=Color.FromArgb(253,252,255),Selected=Color.FromArgb(238,231,250),Gradient=Color.FromArgb(222,159,199);
 public static readonly Font CalendarSolar=new Font("Segoe UI",12,FontStyle.Bold), CalendarLunar=new Font("Segoe UI",9f), CalendarText=new Font("Segoe UI",9.35f);
 public static readonly Font Normal=new Font("Segoe UI",10), Headline=new Font("Segoe UI",11f,FontStyle.Bold), Small=new Font("Segoe UI",8.5f), SmallBold=new Font("Segoe UI",8.5f,FontStyle.Bold), Tiny=new Font("Segoe UI",7.5f,FontStyle.Bold), Bold=new Font("Segoe UI",10,FontStyle.Bold), Large=new Font("Segoe UI",16,FontStyle.Bold), Tab=new Font("Segoe UI",13,FontStyle.Bold);
 public static GraphicsPath Rounded(Rectangle r,int radius) { var p=new GraphicsPath(); int d=Math.Min(radius*2,Math.Min(r.Width,r.Height)); if(d<2) { p.AddRectangle(r); return p; } p.AddArc(r.X,r.Y,d,d,180,90); p.AddArc(r.Right-d,r.Y,d,d,270,90); p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.X,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p; }
 public static void FillRound(Graphics g,Color c,Rectangle r,int radius) { if(r.Width<=0||r.Height<=0) return; using(var p=Rounded(r,radius)) using(var b=new SolidBrush(c)) g.FillPath(b,p); }
 public static void ClipRound(Control c,int radius) { Action set=()=> { if(c.Width<1||c.Height<1) return; using(var path=Rounded(new Rectangle(0,0,c.Width,c.Height),radius)) { Region old=c.Region; c.Region=new Region(path); if(old!=null) old.Dispose(); } }; c.Resize+=(s,e)=>set(); set(); }
 public static Button Button(string text,Action action,bool primary) { var b=new RoundButton { Text=L.T(text), AutoSize=false, Height=34, Width=112, FlatStyle=FlatStyle.Flat, BackColor=primary?Blue:Theme.Surface, ForeColor=primary?Theme.Surface:Ink, Cursor=Cursors.Hand, Font=Normal }; b.FlatAppearance.BorderSize=0; b.Click+=(s,e)=>action(); return b; }
 public static Label Label(string text,int size,bool bold) { return new Label { Text=L.T(text),AutoSize=true,ForeColor=Ink,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),Margin=new Padding(0,12,0,6) }; }
 public static void Text(Graphics g,string text,Font font,Color color,Rectangle r) { TextRenderer.DrawText(g,L.T(text),font,r,color,TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter); }
 // 3.0: user-entered text (titles, group names) is drawn as typed, never run through the UI dictionary.
 public static void Raw(Graphics g,string text,Font font,Color color,Rectangle r) { TextRenderer.DrawText(g,text??"",font,r,color,TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter); }
}
public class RoundButton:Button {
 bool hover;
 public RoundButton() { SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true); }
 protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
 protected override void OnMouseLeave(EventArgs e) { hover=false; Invalidate(); base.OnMouseLeave(e); }
 protected override void OnPaint(PaintEventArgs e) { var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(Parent==null?Theme.Surface:Parent.BackColor); var r=new Rectangle(0,0,Width-1,Height-1); Color bg=hover?(BackColor==Theme.Blue?ThemeEngine.Mix(Theme.Blue,Theme.Ink,0.15f):Theme.Selected):BackColor==Theme.Surface?Theme.Field:BackColor; Theme.FillRound(g,bg,r,7); TextRenderer.DrawText(g,Text,Font,TextAlign==ContentAlignment.MiddleLeft?new Rectangle(12,0,Width-24,Height):r,ForeColor,(TextAlign==ContentAlignment.MiddleLeft?TextFormatFlags.Left|TextFormatFlags.WordBreak:TextFormatFlags.HorizontalCenter)|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix); }
}
public class SoftPanel:Panel {
 public SoftPanel() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); }
 protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent==null?Theme.Surface:Parent.BackColor); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; Theme.FillRound(e.Graphics,BackColor,new Rectangle(0,0,Width-1,Height-1),10); if(BackColor!=Theme.Surface) ThemeEngine.Border(e.Graphics,new Rectangle(0,0,Width-1,Height-1),false); }
}
public class InputBox:TextBox {
 public InputBox() { ForeColor=Theme.Ink; }
 protected override void OnKeyDown(KeyEventArgs e) { TextGestures.EditKey(this,e); if(!e.Handled&&Multiline) TextGestures.ArrowBoundary(this,e,GetLineFromCharIndex); base.OnKeyDown(e); }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); TextGestures.Mouse(this,e,SelectAll); }
 public Action PasteImage;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,string l);
 public string Hint="";
 public void UpdateHint() { if(IsHandleCreated) SendMessage(Handle,0x1501,(IntPtr)1,L.T(Hint)); }
 [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr SendMessagePtr(IntPtr h,int msg,IntPtr w,IntPtr l);
 protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateHint(); }
 protected override void WndProc(ref Message m) {
  if(m.Msg==0x20a&&Multiline&&ScrollBars==ScrollBars.None) { int delta=(short)(m.WParam.ToInt64()>>16); SendMessagePtr(Handle,0xb6,IntPtr.Zero,(IntPtr)(-delta/120*3)); return; }
  if(m.Msg==0x302 && PasteImage!=null) { try { if(Clipboard.ContainsImage()) { PasteImage(); return; } } catch { } }
  base.WndProc(ref m);
 }
}
public class Composer:SoftPanel {
 public NoteRichText Input;
 Label status,placeholder;
 List<string> pending=new List<string>();
 Store store; public Action<Note> Saved; public Action Done; public bool TaskTab;
 int contentHeight; bool highlighting;
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 static readonly System.Text.RegularExpressions.Regex DateTokens=new System.Text.RegularExpressions.Regex(
  @"(?<![\p{L}\d])(?:\d{1,2}/\d{1,2}(?:/\d{2,4})?|\d{1,2}(?:h\d{0,2}|:\d{2})|\d{1,2}\s*(?:am|pm)|t[2-7]|thứ\s*[2-7]|chủ\s*nhật|cn|hôm\s*nay|ngày\s*mai|ngày\s*kia|tuần\s*sau|tháng\s*sau|cuối\s*tuần|sáng\s*nay|trưa\s*nay|chiều\s*nay|tối\s*nay|today|tomorrow|rằm|mùng\s*\d{1,2}|âm\s*lịch|mỗi\s*(?:ngày|tuần|tháng|năm|t[2-7]|thứ\s*[2-7]|cn)|hàng\s*(?:ngày|tuần|tháng|năm)|daily|weekly|monthly|yearly)(?![\p{L}\d])",
  System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.Compiled);
 public Composer(Store st) {
  store=st; BackColor=Theme.Entry; Height=44; Padding=new Padding(14,10,14,8);
  Input=new NoteRichText { BorderStyle=BorderStyle.None,BackColor=Theme.Entry,Font=Theme.Normal,ForeColor=Theme.Ink,Dock=DockStyle.Fill,Multiline=true,ScrollBars=RichTextBoxScrollBars.None };
  Input.PasteImage=Paste; Input.KeyDown+=(s,e)=>TextGestures.Enter(Input,e,Submit);
  Input.ContentsResized+=(s,e)=>{ contentHeight=e.NewRectangle.Height; Count(); };
  status=new Label { Text="",Visible=false,ForeColor=Theme.Red,Dock=DockStyle.Bottom,Height=20,Font=Theme.Small };
  placeholder=new Label { Text=DataText.T("Thêm task…","Add task…"),Font=Theme.Normal,ForeColor=Theme.Muted,BackColor=Theme.Entry,AutoSize=false,Left=14,Top=10,Width=200,Height=24 }; placeholder.Click+=(s,e)=>Input.Focus();
  Controls.Add(Input); Controls.Add(status); Controls.Add(placeholder); placeholder.BringToFront();
  Input.TextChanged+=(s,e)=>{ placeholder.Visible=Input.TextLength==0&&!Input.Focused; HighlightDates(); Count(); };
  Input.Enter+=(s,e)=>{ placeholder.Visible=false; Count(); };
  Input.Leave+=(s,e)=>{ placeholder.Visible=Input.TextLength==0; Count(); };
  Input.Resize+=(s,e)=>Count();
 }
 void HighlightDates() {
  if(highlighting||!Input.IsHandleCreated) return;
  highlighting=true;
  int selStart=Input.SelectionStart, selLen=Input.SelectionLength;
  SendMessage(Input.Handle,0x000B,IntPtr.Zero,IntPtr.Zero);
  try {
   string text=Input.Text;
   Input.SelectAll(); Input.SelectionFont=Theme.Normal; Input.SelectionColor=Theme.Ink;
   foreach(System.Text.RegularExpressions.Match m in DateTokens.Matches(text)) {
    Input.Select(m.Index,m.Length); Input.SelectionFont=Theme.Bold; Input.SelectionColor=Theme.Blue;
   }
   Input.Select(Math.Min(selStart,text.Length),Math.Min(selLen,Math.Max(0,text.Length-selStart)));
   if(selLen==0) { Input.SelectionFont=Theme.Normal; Input.SelectionColor=Theme.Ink; }
  } finally {
   SendMessage(Input.Handle,0x000B,(IntPtr)1,IntPtr.Zero);
   Input.Invalidate();
   highlighting=false;
  }
 }
 public void SetDate(DateTime d) { string date=d.ToString("dd/MM/yyyy"); string text=System.Text.RegularExpressions.Regex.Replace(Input.Text,@"\s*\d{1,2}/\d{1,2}/\d{4}\s*$","").TrimEnd(); Input.Text=text+" "+date; Input.SelectionStart=text.Length; Input.Focus(); }
 public void FocusInput() { Input.Focus(); }
 // 3.0: live preview of what Enter will create, so date recognition is never a surprise.
 public string PreviewText() {
  string raw=Input.Text; if(string.IsNullOrWhiteSpace(raw)) return "";
  try { var n=TextRules.Create(raw,store.Data.Settings,DateTime.Now,TaskTab); if(n.IsNote) return DataText.T("→ Note","→ Note"); string text="→ Task · "+UiDate.Exact(n.Due,DateTime.Today); if(n.Repeat!="none") text+=" · "+Schedule.Label(n); return text; }
  catch(Exception ex) { if(ex is FormatException) return "→ "+ex.Message; return ""; }
 }
 void Count() { string preview=PreviewText(); if(!preview.StartsWith("→ ")||preview.StartsWith("→ Task")||preview.StartsWith("→ Note")) preview=""; status.Visible=pending.Count>0||preview.Length>0; status.ForeColor=preview.Length>0?Theme.Red:Theme.Muted; status.Text=(preview+(pending.Count>0?(preview.Length>0?" · ":"")+pending.Count+L.T(" ảnh"):"")).Trim(); int bodyH=Math.Max(Input.Font.Height+6,contentHeight>0?contentHeight+4:Input.Font.Height+6); int height=Math.Min(260,Padding.Vertical+bodyH+(status.Visible?20:0)); height=Math.Max(44,height); if(Height!=height) Height=height; }
 public void Paste() { try { using(Image image=Clipboard.GetImage()) { if(image!=null) Attach(image); } } catch { store.Log("image.paste_failed"); MessageBox.Show(L.T("Không đọc được ảnh trong clipboard."),"NoteTasker"); } }
 public void Attach(Image im) {
  string name=Guid.NewGuid().ToString("N")+".png"; im.Save(store.ImagePath(name),ImageFormat.Png); pending.Add(name); Count(); store.Log("image.attached");
 }
 void AddFile() { using(var dlg=new OpenFileDialog { Filter="Ảnh|*.png;*.jpg;*.jpeg;*.bmp;*.gif",Multiselect=true }) if(dlg.ShowDialog()==DialogResult.OK) foreach(string p in dlg.FileNames) { try { using(var im=Image.FromFile(p)) Attach(im); } catch { MessageBox.Show(L.T("Không đọc được ảnh đã chọn."),"NoteTasker"); } } }
 public void Submit() {
  if(string.IsNullOrWhiteSpace(Input.Text)&&pending.Count==0) return;
  string raw=string.IsNullOrWhiteSpace(Input.Text)?"Note ảnh":Input.Text;
  Note n;
  try { n=TextRules.Create(raw,store.Data.Settings,DateTime.Now,TaskTab); store.Log("parse.ok rule="+n.Repeat); }
  catch(Exception ex) { if(!(ex is FormatException)&&!(ex is ArgumentException)&&!(ex is InvalidOperationException)) throw; n=new Note { IsNote=true }; n.Title=raw; n.Body=raw; store.Log("parse.fallback type="+ex.GetType().Name); }
  n.Images.AddRange(pending); store.Data.Notes.Add(n);
  try { store.Save(); } catch { store.Data.Notes.Remove(n); MessageBox.Show(L.T("Chưa lưu được note. Nội dung vẫn ở đây; hãy kiểm tra quyền ghi hoặc dung lượng ổ đĩa."),"NoteTasker"); return; }
  pending.Clear(); Input.Clear(); Count(); if(Saved!=null) Saved(n); if(Done!=null) Done();
 }
 public void Discard() { foreach(string name in pending) { try { File.Delete(store.ImagePath(name)); } catch { } } pending.Clear(); Input.Clear(); Count(); }
}
public class Sidebar:Control {
 public int Selected; public bool SettingsMode; public int SettingsSection; public Action<int> SettingsSelect; public static readonly string[] SettingsLabels={"Giao diện","Chung","Đồng bộ","Nhập Sticky Notes","Cập nhật"}; public bool NoteMode; public string SyncStatus="",ActiveGroup=""; public Action<int> Navigate; public Icon AppIcon;
 public List<string> Groups=new List<string>(); public Action<string> GroupSelected; public Action CreateGroup; public Action<string> RenameGroup,DeleteGroup;
 string[] labels={L.T("Tất cả"),L.T("Lịch"),L.T("Đã hoàn thành")}; int groupOffset,hoverNav=-1,hoverGroup=-1,hoverBottom=-1;
 public Sidebar() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); BackColor=Theme.Sidebar; Width=182; Cursor=Cursors.Hand; }
 protected override void OnPaint(PaintEventArgs e) {
  var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
  if(AppIcon!=null) BrandIcons.Draw(g,new Rectangle(20,29,28,28));
  Theme.Text(g,"NoteTasker",Theme.Bold,Theme.Ink,new Rectangle(54,26,120,33));
  if(SettingsMode) { for(int i=0;i<SettingsLabels.Length;i++) { int y=145+i*47; if(SettingsSection==i) Theme.FillRound(g,Theme.Pale,new Rectangle(10,y,Width-20,40),8); else if(hoverNav==i) Theme.FillRound(g,Theme.Field,new Rectangle(10,y,Width-20,40),8); Theme.Text(g,L.T(SettingsLabels[i]),SettingsSection==i?Theme.Bold:Theme.Normal,SettingsSection==i?Theme.Blue:Theme.Ink,new Rectangle(25,y,Width-37,40)); } } else for(int i=0;i<(NoteMode?1:3);i++) { int y=145+i*47; bool active=Selected==i&&(!NoteMode||ActiveGroup==""); if(active) Theme.FillRound(g,Theme.Pale,new Rectangle(10,y,Width-20,40),8); else if(hoverNav==i) Theme.FillRound(g,Theme.Field,new Rectangle(10,y,Width-20,40),8); Theme.Text(g,labels[i],active?Theme.Bold:Theme.Normal,active?Theme.Blue:Theme.Ink,new Rectangle(25,y,Width-37,40)); }
  if(NoteMode&&!SettingsMode) { Theme.Text(g,"Group",Theme.SmallBold,Theme.Muted,new Rectangle(24,198,110,30)); Theme.Text(g,"+",Theme.Tab,Theme.Muted,new Rectangle(Width-40,198,25,30)); var state=g.Save(); g.SetClip(new Rectangle(10,235,Width-20,Math.Max(0,Height-385))); for(int i=0;i<Groups.Count;i++) { int y=235+i*36-groupOffset; if(Groups[i]==ActiveGroup) Theme.FillRound(g,Theme.Pale,new Rectangle(10,y,Width-20,34),7); else if(hoverGroup==i) Theme.FillRound(g,Theme.Field,new Rectangle(10,y,Width-20,34),7); Theme.Raw(g,Groups[i],Groups[i]==ActiveGroup?Theme.Bold:Theme.Normal,Groups[i]==ActiveGroup?Theme.Blue:Theme.Ink,new Rectangle(25,y,Width-42,34)); } g.Restore(state); }
  if(!string.IsNullOrWhiteSpace(SyncStatus)) { using(var b=new SolidBrush(SyncStatus.IndexOf("lỗi",StringComparison.OrdinalIgnoreCase)>=0||SyncStatus.IndexOf("chưa",StringComparison.OrdinalIgnoreCase)>=0?Theme.Red:Theme.Blue)) g.FillEllipse(b,18,Height-124,7,7); Theme.Raw(g,SyncStatus,Theme.Small,Theme.Muted,new Rectangle(30,Height-132,Width-40,22)); }
  if(Selected==4||hoverBottom==4) Theme.FillRound(g,Selected==4?Theme.Pale:Theme.Field,new Rectangle(10,Height-56,40,40),10);
  if(Selected==5||hoverBottom==5) Theme.FillRound(g,Selected==5?Theme.Pale:Theme.Field,new Rectangle(10,Height-104,40,40),10);
  DrawGear(g,new PointF(30,Height-35)); DrawBell(g,new PointF(30,Height-83));
 }
 void DrawGear(Graphics g,PointF c) { using(var path=new GraphicsPath()) { var points=new PointF[32]; for(int i=0;i<32;i++) { double a=i*Math.PI/16; float r=i%4==0||i%4==3?11:8.5f; points[i]=new PointF(c.X+(float)Math.Cos(a)*r,c.Y+(float)Math.Sin(a)*r); } path.AddPolygon(points); if(Selected==4) using(var brush=new SolidBrush(Theme.Blue)) g.FillPath(brush,path); using(var pen=new Pen(Selected==4?Theme.Surface:Theme.Muted,1.5f)) { if(Selected!=4) g.DrawPath(pen,path); g.DrawEllipse(pen,c.X-3,c.Y-3,6,6); } } }
 void DrawBell(Graphics g,PointF c) { using(var path=new GraphicsPath()) { path.AddBezier(c.X-8,c.Y+4,c.X-7,c.Y-2,c.X-10,c.Y-10,c.X,c.Y-10); path.AddBezier(c.X,c.Y-10,c.X+10,c.Y-10,c.X+7,c.Y-2,c.X+8,c.Y+4); path.AddLine(c.X+8,c.Y+4,c.X-8,c.Y+4); path.CloseFigure(); if(Selected==5) using(var b=new SolidBrush(Theme.Blue)) g.FillPath(b,path); using(var pen=new Pen(Selected==5?Theme.Blue:Theme.Muted,1.5f)) { g.DrawPath(pen,path); g.DrawArc(pen,c.X-3,c.Y+5,6,5,0,180); } } }
 protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int hn=-1,hg=-1,hb=-1; if(e.Y>Height-60&&e.X<60) hb=4; else if(e.Y>Height-108&&e.Y<=Height-60&&e.X<60) hb=5; else if(SettingsMode) { for(int i=0;i<SettingsLabels.Length;i++) if(e.Y>=145+i*47&&e.Y<185+i*47) hn=i; } else { for(int i=0;i<(NoteMode?1:3);i++) if(e.Y>=145+i*47&&e.Y<185+i*47) hn=i; if(NoteMode&&e.Y>=235&&e.Y<Height-150) { int i=(e.Y-235+groupOffset)/36; if(i>=0&&i<Groups.Count) hg=i; } } if(hn!=hoverNav||hg!=hoverGroup||hb!=hoverBottom) { hoverNav=hn; hoverGroup=hg; hoverBottom=hb; Invalidate(); } }
 protected override void OnMouseLeave(EventArgs e) { if(hoverNav!=-1||hoverGroup!=-1||hoverBottom!=-1) { hoverNav=hoverGroup=hoverBottom=-1; Invalidate(); } base.OnMouseLeave(e); }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button==MouseButtons.Right&&NoteMode&&!SettingsMode&&e.Y>=235&&e.Y<Height-150) { int idx=(e.Y-235+groupOffset)/36; if(idx>=0&&idx<Groups.Count) { string gname=Groups[idx]; var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),BackColor=Theme.Surface,Font=Theme.Normal }; if(RenameGroup!=null) menu.Items.Add(DataText.T("Đổi tên Group…","Rename group…"),null,(s,a)=>RenameGroup(gname)); if(DeleteGroup!=null) menu.Items.Add(DataText.T("Xóa Group","Delete group"),null,(s,a)=>DeleteGroup(gname)); MenuLifetime.Attach(menu,this); menu.Show(this,e.Location); } return; } if(e.Button!=MouseButtons.Left) return; if(e.Y>Height-60&&e.X<60) { if(Navigate!=null) Navigate(4); return; } if(e.Y>Height-108&&e.Y<=Height-60&&e.X<60) { if(Navigate!=null) Navigate(5); return; } if(SettingsMode) { for(int i=0;i<SettingsLabels.Length;i++) if(e.Y>=145+i*47&&e.Y<185+i*47) { if(SettingsSelect!=null) SettingsSelect(i); return; } return; } if(NoteMode&&e.Y>=198&&e.Y<232&&e.X>Width-48) { if(CreateGroup!=null) CreateGroup(); return; } if(NoteMode&&e.Y>=235&&e.Y<Height-150) { int i=(e.Y-235+groupOffset)/36; if(i<Groups.Count&&GroupSelected!=null) GroupSelected(Groups[i]); return; } for(int i=0;i<(NoteMode?1:3);i++) if(e.Y>=145+i*47&&e.Y<185+i*47) { if(NoteMode) { if(GroupSelected!=null) GroupSelected(""); } else if(Navigate!=null) Navigate(i); return; } }
 protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); if(!NoteMode) return; groupOffset=Math.Max(0,Math.Min(Math.Max(0,Groups.Count*36-Math.Max(0,Height-385)),groupOffset-e.Delta/120*72)); Invalidate(); }
}
public class TaskList:Control {
 public List<Note> Notes=new List<Note>(); public Note Selected; public readonly HashSet<Note> Selection=new HashSet<Note>(); Note anchor,dragNote; Point dragStart; public Action<List<Note>> DeleteMany,PinMany; public Action<Note,Note,bool> Reorder;
 public Action<Note> SelectNote,Toggle,EditDate,PinNote,DeleteNote,EditNote,FloatNote,MoveGroup; public Action<List<Note>> CompleteMany,RescheduleMany,MoveGroupMany;
 class Row { public Note Note; public string Header; public DateTime Day; public int Top,Height; public bool Overdue; }
 class Fade { public DateTime Start=DateTime.UtcNow; public Action Finish; }
 List<Row> rows=new List<Row>(); Dictionary<Note,Fade> fades=new Dictionary<Note,Fade>(); Timer animation; ToolTip tooltip=new ToolTip { InitialDelay=350,AutoPopDelay=10000 }; string hover=""; Note hoverNote; bool draggingThumb; int thumbDragOffset,offset,total;
 public Control InlineEditor; public Note InlineNote;
 public void AttachInline(Note note,Control editor) { InlineNote=note; InlineEditor=editor; if(editor!=null) { editor.Dock=DockStyle.None; if(editor.Parent!=this) Controls.Add(editor); editor.BringToFront(); } RefreshItems(Notes); }
 public static string PreviewSlice(string text) { text=text??""; int end=Math.Min(text.Length,2048),lines=0; for(int i=0;i<end;i++) if(text[i]=='\n'&&++lines==5) { end=i; break; } return end==text.Length?text:text.Substring(0,end); }
 public int PreviewHeight(Note n) { string text=LivePreview==null?Preview(n):LivePreview(n); int measured=TextRenderer.MeasureText(PreviewSlice(text),Theme.Normal,new Size(Math.Max(40,Width-60),Theme.Normal.Height*5),TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height; return Math.Max(52,Math.Min(Theme.Normal.Height*5,measured)+30); }
 void PlaceInline() { if(InlineEditor==null||InlineEditor.IsDisposed) return; var row=rows.FirstOrDefault(r=>r.Note==InlineNote); InlineEditor.Visible=row!=null; if(row!=null) InlineEditor.SetBounds(8,row.Top-offset+8,Math.Max(40,Width-22),row.Height-18); }
 public bool SearchMode,NoteMode; public DateTime Today=DateTime.Today;
 public TaskList() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); BackColor=Theme.Surface; TabStop=true; animation=new Timer { Interval=30 }; animation.Tick+=(s,e)=> { foreach(var pair in fades.ToArray()) if((DateTime.UtcNow-pair.Value.Start).TotalMilliseconds>=450) { fades.Remove(pair.Key); pair.Value.Finish(); } if(fades.Count==0) animation.Stop(); Invalidate(); }; }
 public bool IsFading(Note n) { return fades.ContainsKey(n); }
 public void BeginFade(Note n,Action finish) { if(fades.ContainsKey(n)) return; fades.Add(n,new Fade { Finish=finish }); animation.Start(); Invalidate(); }
 public void FinishAll() { var pending=fades.Values.ToArray(); fades.Clear(); animation.Stop(); foreach(var f in pending) f.Finish(); }
 public string[] Groups { get { return rows.Where(r=>r.Header!=null).Select(r=>r.Header).ToArray(); } }
 public void RefreshItems(List<Note> notes) { Notes=notes; Selection.RemoveWhere(n=>!notes.Contains(n)); rows.Clear(); int y=0; DateTime last=DateTime.MinValue; string lastGroup=null; Row header=null; foreach(var n in notes) { DateTime group=n.Done?n.CompletedAt.Date:n.IsNote?n.Created.Date:n.Due.Date; string groupName=n.Pinned&&!n.Done?L.T("Đã ghim"):n.IsNote?L.T("Gần đây"):UiDate.Group(group,Today); if(groupName!=lastGroup) { last=group; lastGroup=groupName; header=new Row { Header=groupName,Day=last,Top=y }; rows.Add(header); y+=28; } if(header!=null&&!n.IsNote&&!n.Done&&!n.Pinned&&last<Today) header.Overdue=true; int height=n.IsNote?(n==InlineNote&&InlineEditor!=null?((RichNoteForm)InlineEditor).CompactHeight+18:PreviewHeight(n)):Width<420?72:48; if(!n.IsNote&&n==Selected&&TextRenderer.MeasureText(n.Title,Theme.Normal).Width>Math.Max(120,Width-230)) height=90; rows.Add(new Row { Note=n,Day=last,Top=y,Height=height }); y+=height; } total=y+12; Clamp(); PlaceInline(); Invalidate(); }
 public void RefreshInlineHeight() { if(InlineEditor==null||InlineEditor.IsDisposed) return; var row=rows.FirstOrDefault(r=>r.Note==InlineNote); if(row==null) return; int height=((RichNoteForm)InlineEditor).CompactHeight+18,delta=height-row.Height; if(delta==0) return; row.Height=height; foreach(var next in rows) if(next.Top>row.Top) next.Top+=delta; total+=delta; Clamp(); Invalidate(); }
 public void EnsureVisible(Note n) { var row=rows.FirstOrDefault(r=>r.Note==n); if(row==null) return; if(row.Top<offset) offset=row.Top; else if(row.Top+row.Height>offset+Height) offset=row.Top+row.Height-Height; Clamp(); Invalidate(); }
 void Clamp() { offset=Math.Max(0,Math.Min(offset,Math.Max(0,total-Height))); PlaceInline(); }
 public Rectangle DateBounds(Note n) { var row=rows.FirstOrDefault(r=>r.Note==n); if(row==null) return Rectangle.Empty; if(n.IsNote) return new Rectangle(Width-42,row.Top-offset+3,26,Math.Max(40,row.Height-6)); if(row.Height>48) return new Rectangle(44,row.Top-offset+row.Height-27,Math.Max(1,Width-62-(n.Pinned?24:0)),24); int width=Math.Min(Math.Max(70,Width-120),TextRenderer.MeasureText(UiDate.Row(n,Today),Theme.SmallBold).Width+8); return new Rectangle(Width-16-width-(n.Pinned?26:0),row.Top-offset+3,width,40); }
 protected override void OnResize(EventArgs e) { base.OnResize(e); if(rows!=null&&Notes!=null) RefreshItems(Notes); }
 protected override void OnPaint(PaintEventArgs e) {
  base.OnPaint(e); var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
  if(Notes.Count==0) { Theme.Text(g,SearchMode?DataText.T("Không tìm thấy kết quả","No results"):L.T("Mọi thứ đã gọn gàng."),Theme.Bold,Theme.Ink,new Rectangle(18,45,Width-36,35)); Theme.Text(g,SearchMode?"":NoteMode?DataText.T("Thêm note ở trên để bắt đầu.","Add a note above."):L.T("Thêm task ở trên để bắt đầu."),Theme.Normal,Theme.Muted,new Rectangle(18,81,Width-36,28)); return; }
  foreach(var row in rows) {
   int y=row.Top-offset; int height=row.Header!=null?28:row.Height; if(y+height<0||y>Height) continue;
   if(row.Header!=null) { Theme.Text(g,row.Header,Theme.Bold,row.Overdue?Theme.Red:Theme.Muted,new Rectangle(4,y,Width-12,26)); continue; }
   var n=row.Note; bool isSel=Selection.Contains(n)||Selected==n; int cardW=total>Height?Width-12:Width-2; Theme.FillRound(g,isSel?Theme.Selected:n==hoverNote?Theme.Field:Theme.TaskBackground,new Rectangle(0,y+2,cardW,row.Height-5),9); ThemeEngine.Border(g,new Rectangle(0,y+2,cardW,row.Height-5),isSel);
   bool completing=fades.ContainsKey(n),checkedRow=n.Done||completing; bool overdue=!n.IsNote&&!n.Done&&n.Due<DateTime.Now; int checkLeft=14; var check=new Rectangle(checkLeft,y+15,17,17); if(SearchMode&&n.IsNote) KindDrawing.Draw(g,true,new Rectangle(12,y+14,19,19),Theme.Blue);
   if(!n.IsNote) { Theme.FillRound(g,checkedRow?Theme.Blue:Theme.Surface,check,4); using(var path=Theme.Rounded(check,4)) using(var pen=new Pen(Theme.Blue,1.3f)) g.DrawPath(pen,path);
   if(checkedRow) using(var pen=new Pen(Theme.Surface,1.7f)) g.DrawLines(pen,new Point[]{new Point(checkLeft+4,y+23),new Point(checkLeft+8,y+27),new Point(checkLeft+14,y+19)}); }
   var date=DateBounds(n); int left=n.IsNote?(SearchMode?40:14):44; int textRight=row.Height>48?Width-38:date.Left-10; var titleRect=new Rectangle(left,y+3,Math.Max(1,textRight-left),row.Height>72?52:row.Height>48?40:40);
   if(n.IsNote) {
    string raw=PreviewSlice(LivePreview==null?Preview(n):LivePreview(n));
    int nl=raw.IndexOf('\n'); string head=nl<0?raw:raw.Substring(0,nl), rest=nl<0?"":raw.Substring(nl+1);
    int w=Math.Max(1,Width-left-42), hh=Theme.Headline.Height+2;
    TextRenderer.DrawText(g,head,Theme.Headline,new Rectangle(left,y+9,w,hh),Theme.Ink,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.Top);
    if(rest.Length>0&&row.Height-22-hh>4) TextRenderer.DrawText(g,rest,Theme.Normal,new Rectangle(left,y+9+hh+1,w,Math.Max(1,row.Height-20-hh)),Theme.Ink,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl|TextFormatFlags.Top);
   } else TextRenderer.DrawText(g,n.Title,overdue?Theme.Bold:Theme.Normal,titleRect,overdue?Theme.Red:checkedRow?Theme.Muted:Theme.Ink,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|(row.Height>72?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine)|TextFormatFlags.TextBoxControl|TextFormatFlags.VerticalCenter);
   if(!n.IsNote) TextRenderer.DrawText(g,UiDate.Row(n,Today),Theme.SmallBold,date,overdue?Theme.Red:UiDate.ColorFor(n,DateTime.Now),TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
   if(n.Pinned) PinDrawing.Draw(g,new Rectangle(Width-34,y+13,18,21),Theme.Muted);
   if(completing) { int alpha=(int)Math.Min(255,(DateTime.UtcNow-fades[n].Start).TotalMilliseconds/450*255); using(var b=new SolidBrush(Color.FromArgb(alpha,Theme.Surface))) g.FillRectangle(b,0,y,Width,row.Height-1); }
  }
  if(total>Height&&Height>20) { int th=Math.Max(28,Height*Height/total); int ty=(int)((long)offset*(Height-th)/Math.Max(1,total-Height)); Theme.FillRound(g,draggingThumb?Theme.Blue:ThemeEngine.Mix(Theme.Surface,Theme.Muted,0.45),new Rectangle(Width-7,ty+2,5,Math.Max(20,th-4)),3); }
 }
 protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if(draggingThumb&&e.Button==MouseButtons.Left&&total>Height) { int th=Math.Max(28,Height*Height/total); offset=(int)((long)(e.Y-thumbDragOffset)*(total-Height)/Math.Max(1,Height-th)); Clamp(); Invalidate(); return; } if(dragNote!=null&&e.Button==MouseButtons.Left&&Math.Abs(e.Y-dragStart.Y)>SystemInformation.DragSize.Height) { Cursor=Cursors.SizeNS; if(e.Y<24) offset-=12; if(e.Y>Height-24) offset+=12; Clamp(); Invalidate(); } var row=rows.FirstOrDefault(r=>r.Note!=null&&e.Y>=r.Top-offset&&e.Y<r.Top-offset+r.Height); Note nextHover=row==null?null:row.Note; if(nextHover!=hoverNote) { hoverNote=nextHover; Invalidate(); } string text=row==null||row.Note.IsNote?"":row.Note.Title+"\n"+row.Note.Body+(row.Note.IsNote?"":"\n"+UiDate.Exact(row.Note.Due,Today)+"\n"+Schedule.Label(row.Note)); if(text!=hover) { hover=text; tooltip.SetToolTip(this,text); } }
 protected override void OnMouseLeave(EventArgs e) { hover=""; if(hoverNote!=null) { hoverNote=null; Invalidate(); } tooltip.SetToolTip(this,""); base.OnMouseLeave(e); }
 public bool IsBlankAt(Point point) { return !rows.Any(r=>point.Y>=r.Top-offset&&point.Y<r.Top-offset+r.Height); }
 public Func<Note,string> LivePreview;
 public static string Preview(Note n) { string plain=(n.Body??"").Replace("\r\n","\n").Replace("\r","\n"); string body=NotePresentation.WithBullets(plain,n.BodyRtf); string title=n.TitleExplicit?n.Title??"":""; if(plain.Length==0) return n.Title??""; if(title.Length==0) return body; if(plain.Trim()==title.Trim()) return body==plain?title:body; if(plain.StartsWith(title+"\n")) return body; return title+"\n"+body; }
 public void SelectItems(Note n,bool ctrl,bool shift) { if(n==null||!Notes.Contains(n)) return; if(shift&&anchor!=null&&Notes.Contains(anchor)) { if(!ctrl) Selection.Clear(); int a=Notes.IndexOf(anchor),b=Notes.IndexOf(n); for(int i=Math.Min(a,b);i<=Math.Max(a,b);i++) Selection.Add(Notes[i]); } else if(ctrl) { if(!Selection.Add(n)) Selection.Remove(n); anchor=n; } else { Selection.Clear(); Selection.Add(n); anchor=n; } Selected=n; Invalidate(); }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); if(e.Button==MouseButtons.Left&&total>Height&&e.X>=Width-12) { int th=Math.Max(28,Height*Height/total); int ty=(int)((long)offset*(Height-th)/Math.Max(1,total-Height)); draggingThumb=true; thumbDragOffset=e.Y>=ty&&e.Y<=ty+th?e.Y-ty:th/2; offset=(int)((long)(e.Y-thumbDragOffset)*(total-Height)/Math.Max(1,Height-th)); Clamp(); Invalidate(); return; } var row=rows.FirstOrDefault(r=>r.Note!=null&&e.Y>=r.Top-offset&&e.Y<r.Top-offset+r.Height); if(row==null||IsFading(row.Note)) return; var n=row.Note; bool ctrl=(ModifierKeys&Keys.Control)!=0,shift=(ModifierKeys&Keys.Shift)!=0; if(e.Button!=MouseButtons.Right||!Selection.Contains(n)) SelectItems(n,ctrl,shift); Selected=n; if(SelectNote!=null&&!n.IsNote) SelectNote(n); if(e.Button==MouseButtons.Right) { var menu=BuildContextMenu(n); MenuLifetime.Attach(menu,this); menu.Show(this,e.Location); return; } if(e.Button!=MouseButtons.Left||ctrl||shift) return; dragNote=n.IsNote?n:null; dragStart=e.Location; if(!n.IsNote&&e.X>=10&&e.X<37&&Toggle!=null) Toggle(n); else if(!n.IsNote&&DateBounds(n).Contains(e.Location)&&EditDate!=null) EditDate(n); }
 protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if(draggingThumb) { draggingThumb=false; Invalidate(); return; } if(dragNote!=null&&e.Button==MouseButtons.Left&&(Math.Abs(e.Y-dragStart.Y)>SystemInformation.DragSize.Height||Math.Abs(e.X-dragStart.X)>SystemInformation.DragSize.Width)) { var row=rows.FirstOrDefault(r=>r.Note!=null&&e.Y>=r.Top-offset&&e.Y<r.Top-offset+r.Height); if(row!=null&&row.Note!=dragNote&&Reorder!=null) Reorder(dragNote,row.Note,e.Y>row.Top-offset+row.Height/2); } else if(dragNote!=null&&e.Button==MouseButtons.Left&&SelectNote!=null) { SelectNote(dragNote); } dragNote=null; Cursor=Cursors.Default; }
 public ContextMenuStrip BuildContextMenu(Note n) { var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),BackColor=Theme.Surface,Font=Theme.Normal }; if(Selection.Count>1&&Selection.Contains(n)) { var tasks=Selection.Where(x=>!x.IsNote&&!x.Done).ToList(); var notes=Selection.Where(x=>x.IsNote).ToList(); if(tasks.Count>0&&CompleteMany!=null) menu.Items.Add(DataText.T("Hoàn thành "+tasks.Count+" task","Complete "+tasks.Count+" task(s)"),null,(s,e)=>CompleteMany(tasks)); if(tasks.Count>0&&RescheduleMany!=null) menu.Items.Add(DataText.T("Đổi ngày "+tasks.Count+" task…","Reschedule "+tasks.Count+" task(s)…"),null,(s,e)=>RescheduleMany(tasks)); if(notes.Count>0&&MoveGroupMany!=null) menu.Items.Add(DataText.T("Chuyển "+notes.Count+" note sang Group…","Move "+notes.Count+" note(s) to group…"),null,(s,e)=>MoveGroupMany(notes)); menu.Items.Add(DataText.T("Ghim / bỏ ghim các mục đã chọn","Pin / unpin selection"),null,(s,e)=>{ if(PinMany!=null) PinMany(Selection.ToList()); }); menu.Items.Add(DataText.T("Xóa các mục đã chọn","Delete selection"),null,(s,e)=>{ if(DeleteMany!=null) DeleteMany(Selection.ToList()); }); return menu; } if(n.IsNote) menu.Items.Add(DataText.T("Sửa note","Edit note"),null,(s,e)=>{ if(EditNote!=null) EditNote(n); }); if(!n.IsNote&&Toggle!=null) menu.Items.Add(L.T(n.Done?"Bỏ hoàn thành":"Hoàn thành"),null,(s,e)=>Toggle(n)); if(!n.IsNote&&!n.Done&&EditDate!=null) menu.Items.Add(DataText.T("Đổi ngày giờ…","Change date and time…"),null,(s,e)=>EditDate(n)); menu.Items.Add(L.T(n.Pinned?"Bỏ ghim":"Ghim"),null,(s,e)=>{ if(PinNote!=null) PinNote(n); }); menu.Items.Add(L.T(n.IsNote?"Xóa note":"Xóa task"),null,(s,e)=>{ if(DeleteNote!=null) DeleteNote(n); }); if(n.IsNote) menu.Items.Add(DataText.T("Chuyển Group…","Move to group…"),null,(s,e)=>{ if(MoveGroup!=null) MoveGroup(n); }); if(n.IsNote&&FloatNote!=null) menu.Items.Add(DataText.T("Mở cửa sổ nổi","Open floating window"),null,(s,e)=>FloatNote(n)); return menu; }

 int wheelRemainder; public void ScrollPage(int delta) { wheelRemainder+=delta*84; int move=wheelRemainder/120; wheelRemainder%=120; offset-=move; Clamp(); Invalidate(); } protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); ScrollPage(e.Delta); }
 protected override bool IsInputKey(Keys key) { Keys code=key&Keys.KeyCode; if(code==Keys.Up||code==Keys.Down||code==Keys.Home||code==Keys.End||code==Keys.Enter) return true; return base.IsInputKey(key); }
 // 3.0: keyboard navigation - Up/Down/Home/End move, Shift extends, Enter/F2 edits.
 public void MoveSelection(int delta,bool extend) { if(Notes.Count==0) return; int index=Selected==null?-1:Notes.IndexOf(Selected); int target=delta==int.MinValue?0:delta==int.MaxValue?Notes.Count-1:Math.Max(0,Math.Min(Notes.Count-1,index<0?0:index+delta)); var n=Notes[target]; SelectItems(n,false,extend); if(SelectNote!=null&&!n.IsNote&&!extend) SelectNote(n); EnsureVisible(n); Invalidate(); }
 protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if(!e.Control&&(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down||e.KeyCode==Keys.Home||e.KeyCode==Keys.End)) { MoveSelection(e.KeyCode==Keys.Up?-1:e.KeyCode==Keys.Down?1:e.KeyCode==Keys.Home?int.MinValue:int.MaxValue,e.Shift); e.Handled=e.SuppressKeyPress=true; return; } if((e.KeyCode==Keys.Enter||e.KeyCode==Keys.F2)&&Selected!=null&&EditNote!=null) { if(e.Control&&!Selected.IsNote&&Toggle!=null) Toggle(Selected); else EditNote(Selected); e.Handled=e.SuppressKeyPress=true; return; } if(e.Control&&e.KeyCode==Keys.A) { Selection.Clear(); foreach(var n in Notes) Selection.Add(n); Invalidate(); e.SuppressKeyPress=true; } if(e.KeyCode==Keys.Delete&&DeleteMany!=null) { DeleteMany(Selection.ToList()); e.SuppressKeyPress=true; } if(e.KeyCode==Keys.Space&&Selected!=null&&!Selected.IsNote&&!IsFading(Selected)&&Toggle!=null) { Toggle(Selected); e.Handled=true; } if(e.KeyCode==Keys.PageDown||e.KeyCode==Keys.PageUp) { offset+=e.KeyCode==Keys.PageDown?Height-40:40-Height; Clamp(); Invalidate(); e.Handled=true; } }
 protected override void Dispose(bool disposing) { if(disposing) { animation.Dispose(); tooltip.Dispose(); } base.Dispose(disposing); }
}

public class MonthView:Control {
 public DateTime Month { get; set; } public List<Note> Notes; public Action<Note> SelectNote; public Action<DateTime> AddOnDate; public Action MonthChanged; public Action<DateTime,List<Note>> ShowDay; int wheel;
 readonly ToolTip tooltip=new ToolTip { InitialDelay=250,AutoPopDelay=15000 }; string hover="";
 List<Tuple<Rectangle,Note,DateTime>> hits=new List<Tuple<Rectangle,Note,DateTime>>(); List<Tuple<Rectangle,DateTime,List<Note>>> more=new List<Tuple<Rectangle,DateTime,List<Note>>>();
 public MonthView() { Month=DateTime.Today; DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); BackColor=Theme.Surface; }
 public DateTime First { get { DateTime f=new DateTime(Month.Year,Month.Month,1); return f.AddDays(-((int)f.DayOfWeek+6)%7); } }
 public int WeekRows { get { return Math.Max(5,(int)Math.Ceiling((Month.AddMonths(1).Date.AddDays(1-Month.Day).AddDays(-1)-First).TotalDays/7.0+1.0/7)); } }
 public Rectangle Cell(int i) { int x=i%7*Width/7,right=(i%7+1)*Width/7,y=28+i/7*(Height-28)/WeekRows,bottom=28+(i/7+1)*(Height-28)/WeekRows; return new Rectangle(x,y,right-x,bottom-y); }
 public Rectangle SolarBounds(int i) { var r=Cell(i); return new Rectangle(r.X+4,r.Y+3,28,26); }
 public Rectangle LunarBounds(int i) { var r=Cell(i); int left=Math.Max(r.X+33,r.Right-48); return new Rectangle(left,r.Y+3,Math.Max(1,r.Right-left-5),26); }
 protected override void OnPaint(PaintEventArgs e) {
  base.OnPaint(e); var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; hits.Clear(); more.Clear(); if(Notes==null||Height<120||Width<140) return;
  DateTime first=First,end=first.AddDays(WeekRows*7); string[] days=L.Language=="en"?new[]{"Mon","Tue","Wed","Thu","Fri","Sat","Sun"}:new[]{"T2","T3","T4","T5","T6","T7","CN"};
  for(int c=0;c<7;c++) TextRenderer.DrawText(g,days[c],Theme.Small,new Rectangle(c*Width/7,0,(c+1)*Width/7-c*Width/7,26),Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  var occurrences=new List<Tuple<Note,DateTime>>(); foreach(var n in Notes.Where(n=>!n.IsNote)) foreach(var d in Schedule.Occurrences(n,first,end)) occurrences.Add(Tuple.Create(n,d));
  for(int i=0;i<WeekRows*7;i++) {
   DateTime d=first.AddDays(i); Rectangle cell=Cell(i); bool other=d.Month!=Month.Month; var state=g.Save(); g.SetClip(cell);
   if(other) using(var brush=new SolidBrush(Theme.Field)) g.FillRectangle(brush,cell);
   var solar=SolarBounds(i); if(d==DateTime.Today) using(var brush=new SolidBrush(Theme.Blue)) g.FillEllipse(brush,solar);
   TextRenderer.DrawText(g,d.Day.ToString(),Theme.CalendarSolar,solar,d==DateTime.Today?Theme.Surface:other?Theme.Muted:Theme.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   int[] lunar=Lunar.FromSolar(d); string text=lunar[0]+((lunar[0]==1||d.Day==1)?"/"+lunar[1]:"")+(lunar[3]==1?"n":""); TextRenderer.DrawText(g,text,Theme.CalendarLunar,LunarBounds(i),Theme.Muted,TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   var tasks=occurrences.Where(a=>a.Item2.Date==d).OrderBy(a=>a.Item2).ToList(); int capacity=Math.Max(1,(cell.Height-30)/21),visible=tasks.Count>capacity?Math.Max(1,capacity-1):tasks.Count; bool inlineMore=tasks.Count>visible&&capacity==1;
   for(int j=0;j<visible;j++) { var n=tasks[j].Item1; var r=new Rectangle(cell.X+4,cell.Y+30+j*21,Math.Max(1,cell.Width-8-(inlineMore?25:0)),19); Color color=n.Done?Theme.Muted:tasks[j].Item2<DateTime.Now?Theme.Red:Theme.Blue; using(var pen=new Pen(color,2)) g.DrawLine(pen,r.Left,r.Top+3,r.Left,r.Bottom-3); Theme.Raw(g,(cell.Width>=110?tasks[j].Item2.ToString("HH:mm")+" ":"")+n.Title,Theme.CalendarText,color,new Rectangle(r.X+4,r.Y,r.Width-4,r.Height)); hits.Add(Tuple.Create(r,n,tasks[j].Item2)); }
   if(tasks.Count>visible) { var r=inlineMore?new Rectangle(cell.Right-27,cell.Y+30,24,19):new Rectangle(cell.X+5,cell.Y+30+visible*21,Math.Max(1,cell.Width-10),19); Theme.Text(g,"+"+(tasks.Count-visible)+(inlineMore?"":DataText.T(" mục"," more")),Theme.Small,Theme.Blue,r); more.Add(Tuple.Create(r,d,tasks.Select(t=>t.Item1).ToList())); }
   g.Restore(state);
  }
  using(var pen=new Pen(Theme.Line)) { for(int c=0;c<=7;c++) g.DrawLine(pen,Math.Min(Width-1,c*Width/7),28,Math.Min(Width-1,c*Width/7),Height-1); for(int r=0;r<=WeekRows;r++) { int y=Math.Min(Height-1,28+r*(Height-28)/WeekRows); g.DrawLine(pen,0,y,Width-1,y); } }
 }
 protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); var hit=hits.FirstOrDefault(h=>h.Item1.Contains(e.Location)); string text=hit==null?"":UiDate.Exact(hit.Item3,DateTime.Today)+"\n"+hit.Item2.Title+"\n"+hit.Item2.Body; if(text!=hover) { hover=text; tooltip.SetToolTip(this,text); } }
 protected override void OnMouseLeave(EventArgs e) { hover=""; tooltip.SetToolTip(this,""); base.OnMouseLeave(e); }
 protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); wheel+=e.Delta; int steps=wheel/120; if(steps==0) return; wheel-=steps*120; Month=Month.AddMonths(-steps); if(MonthChanged!=null) MonthChanged(); Invalidate(); }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button!=MouseButtons.Left) return; foreach(var h in hits) if(h.Item1.Contains(e.Location)) { if(SelectNote!=null) SelectNote(h.Item2); return; } foreach(var h in more) if(h.Item1.Contains(e.Location)) { if(ShowDay!=null) ShowDay(h.Item2,h.Item3); return; } }
 protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); if(e.Y<28) return; for(int i=0;i<WeekRows*7;i++) if(Cell(i).Contains(e.Location)) { if(AddOnDate!=null) AddOnDate(First.AddDays(i)); return; } }
 protected override void Dispose(bool disposing) { if(disposing) tooltip.Dispose(); base.Dispose(disposing); }
}

public class AttachmentView:Control {
 Store store; Note note; List<Bitmap> thumbs=new List<Bitmap>(); public Action<int> RemoveImage;
 public AttachmentView(Store s) { SetStyle(ControlStyles.Selectable,true); TabStop=true; store=s; Width=258; Height=76; DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); Cursor=Cursors.Hand; }
 public void LoadNote(Note n) {
  foreach(var b in thumbs) b.Dispose(); thumbs.Clear(); note=n; Visible=n!=null&&n.Images.Count>0;
  if(Visible) foreach(string name in n.Images.Take(3)) {
   var b=new Bitmap(78,64); using(var g=Graphics.FromImage(b)) { g.Clear(Theme.Pale); try { using(var im=Image.FromFile(store.ImagePath(name))) { float scale=Math.Min(78f/im.Width,64f/im.Height); g.DrawImage(im,(78-im.Width*scale)/2,(64-im.Height*scale)/2,im.Width*scale,im.Height*scale); } } catch { store.Log("image.preview_failed"); } } thumbs.Add(b);
  }
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; for(int i=0;i<thumbs.Count;i++) { Theme.FillRound(e.Graphics,Theme.Pale,new Rectangle(i*86,4,80,66),7); e.Graphics.DrawImageUnscaled(thumbs[i],i*86+1,5); } }
 int selectedImage=-1;
 public bool CopyImage(int index) { if(note==null||index<0||index>=note.Images.Count) return false; try { using(var source=Image.FromFile(store.ImagePath(note.Images[index]))) using(var copy=new Bitmap(source)) Clipboard.SetImage(copy); return true; } catch { store.Log("image.copy_failed"); return false; } }
 void OpenImage(int index) { if(note==null||index<0||index>=note.Images.Count) return; try { using(var viewer=new ImageViewer(store.ImagePath(note.Images[index]))) viewer.ShowDialog(FindForm()); } catch { store.Log("image.open_failed"); } }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); int i=e.X/86; if(note==null||i>=note.Images.Count||i>=thumbs.Count) return; selectedImage=i; Focus(); Invalidate(); if(e.Button==MouseButtons.Right) { var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),BackColor=Theme.Surface,Font=Theme.Normal }; menu.Items.Add(DataText.T("Sao chép ảnh","Copy image"),null,(s,a)=>CopyImage(i)); menu.Items.Add(L.T("Mở ảnh"),null,(s,a)=>OpenImage(i)); menu.Items.Add(L.T("Bỏ ảnh"),null,(s,a)=>{ if(RemoveImage!=null) RemoveImage(i); }); MenuLifetime.Attach(menu,this); menu.Show(this,e.Location); } }
 protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); if(e.Button==MouseButtons.Left) OpenImage(e.X/86); }
 protected override void OnKeyDown(KeyEventArgs e) { if(e.Control&&e.KeyCode==Keys.C) { CopyImage(selectedImage); e.SuppressKeyPress=true; } base.OnKeyDown(e); }
 protected override void Dispose(bool disposing) { if(disposing) foreach(var b in thumbs) b.Dispose(); base.Dispose(disposing); }
}
public class Detail:Panel {
 Store store; Note note; bool loading,dirty,manualTitle; string textSource;
 InputBox title,body; Control titleShell; OptionButton date; AttachmentView attachments; Label info; Timer autosave;
 Action layoutDetail; public Action Changed; public Action<Note,bool> PinRequested; Button pin,convert,trash; Label contentLabel;
 public Detail(Store s) {
  store=s; Dock=DockStyle.Right; Width=330; BackColor=Theme.Surface; Padding=new Padding(16,12,16,10);
  autosave=new Timer { Interval=350 }; autosave.Tick+=(a,b)=>Flush();
  var flow=new Panel { Dock=DockStyle.Fill };
  title=new InputBox { Font=new Font("Segoe UI",14,FontStyle.Bold),BorderStyle=BorderStyle.None,Multiline=true,MaxLength=16000,BackColor=Theme.Surface,Dock=DockStyle.Fill,ScrollBars=ScrollBars.None };
  titleShell=EditorShell(title,68); titleShell.Padding=new Padding(0,8,0,4); flow.Controls.Add(titleShell);
  date=new OptionButton { HorizontalInset=0,Height=38,BackColor=Theme.Surface,ForeColor=Theme.Blue,Font=new Font("Segoe UI",11,FontStyle.Bold) }; date.Click+=(a,b)=>EditDate(date); flow.Controls.Add(date);
  contentLabel=Theme.Label(L.T("Nội dung task"),9,false); flow.Controls.Add(contentLabel);
  body=new InputBox { Multiline=true,ScrollBars=ScrollBars.None,AcceptsReturn=true,MaxLength=1000000,BackColor=Theme.Surface,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill }; var bodyShell=EditorShell(body,164); bodyShell.Padding=new Padding(0,10,0,4); flow.Controls.Add(bodyShell);
  title.PasteImage=PasteImage; body.PasteImage=PasteImage; title.TextChanged+=(a,b)=>QueueText("title"); body.TextChanged+=(a,b)=>QueueText("body"); title.Leave+=(a,b)=>Flush(); body.Leave+=(a,b)=>Flush();
  title.KeyDown+=(a,b)=>TextGestures.Enter(title,b,()=>Flush()); body.KeyDown+=(a,b)=>TextGestures.Body(body,b,()=>Flush());
  attachments=new AttachmentView(store); attachments.RemoveImage=i=>{ if(note==null||!Flush()) return; string name=note.Images[i]; note.Images.RemoveAt(i); try { store.Save(); } catch { note.Images.Insert(i,name); throw; } attachments.LoadNote(note); if(layoutDetail!=null) layoutDetail(); if(Changed!=null) Changed(); }; flow.Controls.Add(attachments);
  info=new Label { Font=Theme.Small,ForeColor=Theme.Muted }; flow.Controls.Add(info);
  pin=new PinButton(); pin.Click+=(a,b)=>{ if(note==null||!Flush()) return; if(PinRequested!=null) PinRequested(note,false); Fields(); }; flow.Controls.Add(pin);
  var footer=new Panel { Dock=DockStyle.Bottom,Height=100 };
  convert=Theme.Button(L.T("Chuyển thành Note"),ConvertKind,false); trash=Theme.Button(L.T("Xóa task"),Delete,false); trash.ForeColor=Theme.Red; footer.Controls.Add(convert); footer.Controls.Add(trash); Controls.Add(flow); Controls.Add(footer);
  layoutDetail=()=>{ int width=Math.Max(1,flow.ClientSize.Width); pin.SetBounds(Math.Max(0,width-30),0,30,30); int headline=Math.Max(42,Math.Min(title.Font.Height*3+12,TextRenderer.MeasureText(title.Text,title.Font,new Size(Math.Max(1,width-8),1000),TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height+12)); titleShell.SetBounds(0,30,width,headline); date.SetBounds(0,36+headline,width,38); int y=82+headline; contentLabel.SetBounds(0,y,width,24); if(contentLabel.Visible) y+=24; int imageHeight=attachments.Visible?76:0; int infoTop=Math.Max(y+92,flow.ClientSize.Height-44); info.SetBounds(0,infoTop,width,42); attachments.SetBounds(0,Math.Max(y+76,infoTop-imageHeight-6),width,imageHeight); bodyShell.SetBounds(0,y,width,Math.Max(76,infoTop-y-imageHeight-10)); int buttonWidth=Math.Min(258,Math.Max(1,footer.ClientSize.Width)); int left=(footer.ClientSize.Width-buttonWidth)/2; convert.SetBounds(left,12,buttonWidth,34); trash.SetBounds(left,58,buttonWidth,34); };
  flow.Resize+=(a,b)=>layoutDetail(); footer.Resize+=(a,b)=>layoutDetail(); ShowNote(null);

 }
 Control EditorShell(Control editor,int height) { var panel=new SoftPanel { Width=258,Height=height,BackColor=Theme.Surface,Padding=new Padding(12,11,12,9) }; panel.Controls.Add(editor); return panel; }
 void QueueText(string source) { if(loading||note==null) return; if(source=="title") manualTitle=true; dirty=true; textSource=source; autosave.Stop(); autosave.Start(); }
 void Fields() { titleShell.Visible=true; contentLabel.Visible=false; trash.Text=L.T(note.IsNote?"Xóa note":"Xóa task"); contentLabel.Text=L.T(note.IsNote?"Nội dung note":"Nội dung task"); ((PinButton)pin).Pinned=note.Pinned; pin.Invalidate(); convert.Text=L.T(note.IsNote?L.T("Chuyển thành Task"):L.T("Chuyển thành Note")); date.Text=note.IsNote?"":UiDate.Exact(note.Due,DateTime.Today); date.Visible=!note.IsNote; date.ForeColor=!note.IsNote&&!note.Done&&note.Due<DateTime.Now?Theme.Red:UiDate.ColorFor(note,DateTime.Now); title.ForeColor=!note.IsNote&&!note.Done&&note.Due<DateTime.Now?Theme.Red:Theme.Ink; info.Text=note.Done?L.T("Hoàn thành: ")+note.CompletedAt.ToString("dd/MM/yyyy HH:mm"):Schedule.Label(note); if(layoutDetail!=null) layoutDetail(); }
 public void RefreshClock() { if(note!=null) Fields(); }
 public void FocusTitle() { if(note!=null&&title.CanFocus) { title.Focus(); title.SelectionStart=title.TextLength; } }
 public void ShowNote(Note n) { if(dirty&&!Flush()) return; note=n; manualTitle=false; loading=true; Visible=true; foreach(Control child in Controls) child.Visible=n!=null; if(n!=null) { title.Text=n.Title; body.Text=n.Body.Replace("\r\n","\n").Replace("\n","\r\n"); Fields(); } attachments.LoadNote(n); loading=false; if(layoutDetail!=null) layoutDetail(); }
 public bool Flush() {
  autosave.Stop(); if(loading||!dirty||note==null) return true; Note candidate=note.Copy();
  try {
   // 3.0: editing text never re-parses the schedule; date/time/repeat change only through the schedule picker.
   candidate.TitleExplicit=manualTitle||note.TitleExplicit;
   candidate.Title=candidate.TitleExplicit?title.Text.Replace("\r","").Split('\n')[0]:body.Text.Replace("\r","").Split('\n')[0]; candidate.Body=body.Text; candidate.BodyRtf=candidate.Body==note.Body?note.BodyRtf:""; candidate.Updated=DateTime.UtcNow;
   var previous=note.Copy(); note.TakeEditable(candidate); try { store.Save(); } catch { note.TakeEditable(previous); throw; }
   loading=true; Fields(); loading=false; dirty=false; textSource=null; store.Log("note.autosaved"); if(Changed!=null) Changed(); return true;
  } catch { loading=false; info.Text=L.T("Chưa lưu được. Kiểm tra dung lượng và quyền ghi."); store.Log("storage.autosave_failed"); return false; }
 }
 public bool ApplySchedule(Note schedule) { if(note==null||!Flush()) return false; var previous=note.Copy(); UiDate.PutSchedule(note,schedule); try { store.Save(); } catch { note.TakeEditable(previous); store.Log("storage.schedule_failed"); return false; } Fields(); store.Log("schedule.saved"); if(Changed!=null) Changed(); return true; }
 public void EditDate(Control anchor) { if(note==null||note.IsNote||!Flush()) return; Note target=note; var popup=new SchedulePopup(target,store.Data.Settings); popup.FormClosed+=(s,e)=>{ if(popup.DialogResult==DialogResult.OK&&note==target) ApplySchedule(popup.Result); popup.Dispose(); }; popup.ShowAt(anchor,anchor.PointToScreen(new Point(0,anchor.Height+6))); }
 void ConvertKind() { if(note==null||!Flush()) return; var previous=note.Copy(); if(note.IsNote) { Note schedule; try { schedule=TextRules.Parse(note.Body,store.Data.Settings,DateTime.Now); } catch(FormatException) { schedule=TextRules.Parse("Task",store.Data.Settings,DateTime.Now); } UiDate.PutSchedule(note,schedule); } note.IsNote=!note.IsNote; note.Done=false; note.CompletedAt=DateTime.MinValue; note.Notified=false; try { store.Save(); } catch { note.TakeEditable(previous); note.Done=previous.Done; note.CompletedAt=previous.CompletedAt; throw; } Fields(); if(Changed!=null) Changed(); }
 void PasteImage() { if(note==null||!Flush()) return; try { using(var im=Clipboard.GetImage()) { if(im==null) return; string name=Guid.NewGuid().ToString("N")+".png"; im.Save(store.ImagePath(name),ImageFormat.Png); note.Images.Add(name); try { store.Save(); } catch { note.Images.Remove(name); throw; } attachments.LoadNote(note); if(Changed!=null) Changed(); } } catch { store.Log("image.paste_failed"); } }
 void Delete() { if(note==null||!Flush()) return; DeleteJournal.Delete(store,new[]{note}); store.Log("note.deleted"); ShowNote(null); if(Changed!=null) Changed(); }
 protected override void Dispose(bool disposing) { if(disposing) autosave.Dispose(); base.Dispose(disposing); }
}

public class QuickForm:Form {
 public Composer Composer;
 public QuickForm(Store store,Action<Note> added,Icon icon) {
  Text=L.T("NoteTasker · Ghi nhanh"); BrandIcons.Apply(this); Font=Theme.Normal; BackColor=Theme.Surface; FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false; MinimizeBox=false; StartPosition=FormStartPosition.CenterScreen; ClientSize=new Size(540,174); ShowInTaskbar=false; TopMost=true; Padding=new Padding(16,12,16,14);
  Composer=new Composer(store) { Dock=DockStyle.Fill }; Composer.Saved=added; Composer.Done=()=>Hide(); Controls.Add(Composer); Deactivate+=(s,e)=>Hide(); KeyPreview=true; KeyDown+=(s,e)=> { if(e.KeyCode==Keys.Escape) { TextGestures.CancelSelection(this); e.Handled=e.SuppressKeyPress=true; } }; FormClosing+=(s,e)=> { if(e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; Hide(); } }; Shown+=(s,e)=>Composer.FocusInput();
 }
 public void Reveal() { Show(); Activate(); Composer.FocusInput(); }
}
public class SettingsForm:Form {
 public int Mod,Key; public bool Changed;
 public SettingsForm(Store store,Func<int,int,bool> changeHotkey,Action test,SyncEngine sync=null,Action imported=null) {
  Text=L.T("Cài đặt · NoteTasker"); Font=Theme.Normal; BackColor=Theme.Surface; StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; ClientSize=new Size(470,Math.Min(710,Screen.PrimaryScreen.WorkingArea.Height-64)); Padding=new Padding(26);
  var p=store.Data.Settings; Mod=p.HotModifiers; Key=p.HotKey;
  var flow=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true };
  flow.Controls.Add(Theme.Label(L.T("Theo cách của bạn"),18,true));
  flow.Controls.Add(Theme.Label(L.T("Ngôn ngữ"),10,false)); var language=new ComboBox { FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,Width=200 }; language.Items.AddRange(new object[]{"Tiếng Việt","English"}); language.SelectedIndex=p.Language=="en"?1:0; flow.Controls.Add(language); flow.Controls.Add(Theme.Label(L.T("Phím tắt toàn hệ thống"),10,false));
  var hot=new TextBox { BorderStyle=BorderStyle.None,Width=400,ReadOnly=true,Text=HotLabel(Mod,Key),BackColor=Theme.Pale }; hot.KeyDown+=(s,e)=> { e.SuppressKeyPress=true; int k=(int)e.KeyCode,m=(e.Control?2:0)|(e.Alt?1:0)|(e.Shift?4:0); if(m>0&&k>=48&&k<=123) { Mod=m; Key=k; hot.Text=HotLabel(m,k); } }; flow.Controls.Add(hot);
  flow.Controls.Add(new Label { Text=L.T("Bấm vào ô rồi nhấn tổ hợp mới, ví dụ Ctrl+Alt+N."),Width=400,Height=31,Font=Theme.Small,ForeColor=Theme.Muted,Margin=new Padding(0,5,0,3) });
  flow.Controls.Add(Theme.Label(L.T("Giờ thông báo khi note không ghi giờ"),10,false)); var time=new DateTimePicker { Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true,Width=130,Value=DateTime.Today.AddHours(p.Hour).AddMinutes(p.Minute) }; flow.Controls.Add(time);
  var lunar=new CheckBox { Text=L.T("Hiện tùy chọn đặt lịch âm"),Checked=p.LunarUI,Width=400,Height=36,Margin=new Padding(0,15,0,0) }; flow.Controls.Add(lunar);
  flow.Controls.Add(new Label { Text=L.T("Lịch tháng luôn có ngày âm. Lịch âm dùng UTC+7.\nLặp tháng âm mặc định bao gồm cả tháng nhuận."),Width=400,Height=44,Font=Theme.Small,ForeColor=Theme.Muted });
  var startup=new CheckBox { Text=L.T("Khởi động cùng Windows"),Checked=p.StartWithWindows,Width=400,Height=35 }; flow.Controls.Add(startup);
  var row=new FlowLayoutPanel { Width=410,Height=44,Margin=new Padding(0,9,0,0) }; row.Controls.Add(Theme.Button(L.T("Thử thông báo"),test,false)); row.Controls.Add(Theme.Button(L.T("Mở log"),()=>{ try { System.Diagnostics.Process.Start("notepad.exe", "\""+Path.Combine(store.Root,"app.log")+"\""); } catch { } },false)); flow.Controls.Add(row);
  var data=new FlowLayoutPanel { Width=410,Height=44,Margin=new Padding(0,0,0,0) };
  var connect=Theme.Button(DataText.T("Đồng bộ…","Sync…"),()=>{ if(sync!=null) using(var form=new SyncForm(sync)) form.ShowDialog(this); },false); connect.Width=170; connect.Enabled=sync!=null;
  var import=Theme.Button(DataText.T("Nhập Sticky Notes…","Import Sticky Notes…"),()=>{ using(var form=new StickyImportForm(store,imported)) form.ShowDialog(this); },false); import.Width=220; data.Controls.Add(connect); data.Controls.Add(import); flow.Controls.Add(data);
  var save=Theme.Button(L.T("Lưu cài đặt"),()=>{
   if(!changeHotkey(Mod,Key)) { MessageBox.Show(L.T("Phím tắt đang được ứng dụng khác sử dụng. Hãy chọn tổ hợp khác."),"NoteTasker"); return; }
   try { if(startup.Checked!=p.StartWithWindows) using(var reg=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) { if(startup.Checked) reg.SetValue("NoteTasker","\""+Application.ExecutablePath+"\" --background"); else reg.DeleteValue("NoteTasker",false); } }
   catch { MessageBox.Show(L.T("Không đổi được tùy chọn khởi động cùng Windows."),"NoteTasker"); return; }
   p.Language=language.SelectedIndex==1?"en":"vi"; L.Language=p.Language; p.Hour=time.Value.Hour; p.Minute=time.Value.Minute; p.LunarUI=lunar.Checked; p.StartWithWindows=startup.Checked; p.HotModifiers=Mod; p.HotKey=Key; store.Save(); store.Log("settings.saved"); Changed=true; Close();
  },true); save.Width=160; flow.Controls.Add(save); Controls.Add(flow); L.Apply(this);
 }
 public static string HotLabel(int m,int k) { return ((m&2)!=0?"Ctrl + ":"")+((m&1)!=0?"Alt + ":"")+((m&4)!=0?"Shift + ":"")+((m&8)!=0?"Win + ":"")+((Keys)k).ToString(); }
}
public class MainForm:Form,IMessageFilter {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 public Store Store; Sidebar sidebar; TaskList list; MonthView calendar; Detail detail; Composer composer;
 Label heading,sub; Panel center,header,rightColumn,workspace; Control activePage; int previousView; bool selectingFromList,reorderingNotes,draftOpen; Button newNoteButton; RichNoteForm draftNote,selectedNote; WorkspaceTabs tabs; SoftPanel addNote; string currentGroup=""; System.Collections.Generic.List<RichNoteForm> noteEditors=new System.Collections.Generic.List<RichNoteForm>(); Button previousMonth,nextMonth; InputBox search; QuickForm quick; NotifyIcon tray; Timer timer; DateTime uiMinute;
 public AppUpdates Updates; SyncEngine sync; DesktopState desktop; Dictionary<string,FloatingNote> floating=new Dictionary<string,FloatingNote>();
 Button undoDeleteButton;
 readonly Dictionary<string,string> livePreviews=new Dictionary<string,string>(); Splitter listDivider;
 int view; bool exiting,background,testMode; Form reminderWindow; public Note Current;
 public MainForm(Store store,bool bg,bool test) {
  Store=store; ThemeEngine.Set(store.Data.Settings); L.Language=store.Data.Settings.Language; desktop=DesktopState.Load(store); background=bg; testMode=test;
  Text="NoteTasker"; BrandIcons.Apply(this); Font=Theme.Normal; ForeColor=Theme.Ink; BackColor=Theme.Surface; MinimumSize=new Size(760,500); ClientSize=new Size(1160,740); StartPosition=FormStartPosition.CenterScreen; AutoScaleMode=AutoScaleMode.Dpi;
  sidebar=new Sidebar { Dock=DockStyle.Left,AppIcon=Icon }; sidebar.Navigate=v=>{ if(v==4&&view==4) ReturnWorkspace(); else Navigate(v==0&&tabs!=null&&tabs.NotesSelected?3:v); }; sidebar.GroupSelected=group=>{ currentGroup=group; Navigate(3); }; sidebar.CreateGroup=CreateGroup; sidebar.RenameGroup=RenameGroupItem; sidebar.DeleteGroup=DeleteGroupItem;
  detail=new Detail(store); detail.Changed=RefreshData; detail.PinRequested=Pin;
  center=new Panel { Dock=DockStyle.Fill,Padding=new Padding(26,23,26,18) };
  header=new Panel { Dock=DockStyle.Top,Height=44 }; heading=new Label { Text="Task",Font=Theme.Large,ForeColor=Theme.Ink,AutoSize=false,Left=0,Top=0,Height=44,Width=400 };
  previousMonth=Theme.Button("‹",()=> { calendar.Month=calendar.Month.AddMonths(-1); UpdateMonth(); },false); previousMonth.SetBounds(0,6,32,32); header.Controls.Add(previousMonth);
  nextMonth=Theme.Button("›",()=> { calendar.Month=calendar.Month.AddMonths(1); UpdateMonth(); },false); nextMonth.SetBounds(310,6,32,32); header.Controls.Add(nextMonth); header.Controls.Add(heading);
  sub=new Label { Font=Theme.Small,ForeColor=Theme.Muted,Dock=DockStyle.Top,Height=27 }; sub.Click+=(s,e)=>ChooseSearchFilter();
  composer=new Composer(store) { Dock=DockStyle.Top,TaskTab=true }; composer.Saved=Added;
  var gap=new Panel { Name="workspaceGap",Height=14,Dock=DockStyle.Top };
  var searchShell=new SoftPanel { Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right,Width=152,Height=34,Left=15,Top=91,Padding=new Padding(10,7,10,5),BackColor=Theme.Pale };
  search=new InputBox { Hint="Tìm kiếm",BorderStyle=BorderStyle.None,BackColor=searchShell.BackColor,Dock=DockStyle.Fill,Font=Theme.Normal }; var searchTimer=new Timer { Interval=180 }; searchTimer.Tick+=(s,e)=>{ searchTimer.Stop(); RefreshData(); }; Disposed+=(s,e)=>searchTimer.Dispose(); search.TextChanged+=(s,e)=>{ if(testMode) { RefreshData(); return; } searchTimer.Stop(); searchTimer.Start(); }; searchShell.Controls.Add(search); sidebar.Controls.Add(searchShell);
  list=new TaskList { Dock=DockStyle.Fill }; list.LivePreview=n=>livePreviews.ContainsKey(n.Id)?livePreviews[n.Id]:TaskList.Preview(n); list.SelectNote=n=>{ selectingFromList=true; try { Select(n); } finally { selectingFromList=false; } }; list.DeleteMany=DeleteItems; list.PinMany=PinItems; list.Reorder=MoveNote; list.Toggle=Complete; list.EditDate=EditDate; list.PinNote=n=>Pin(n,false); list.DeleteNote=DeleteItem; list.EditNote=n=>{ Select(n); if(selectedNote!=null) selectedNote.Editor.Focus(); else if(!n.IsNote) detail.FocusTitle(); }; list.CompleteMany=CompleteItems; list.RescheduleMany=RescheduleItems; list.MoveGroupMany=ChooseGroupMany; list.FloatNote=n=>{ if(!CloseNotes()) return; OpenNote(n,true); }; list.MoveGroup=ChooseGroup;
  calendar=new MonthView { Dock=DockStyle.Fill,Visible=false }; calendar.MonthChanged=UpdateMonth; calendar.SelectNote=n=>{ Navigate(0); Select(n); }; calendar.ShowDay=(day,items)=>{ using(var agenda=new DayAgenda(day,items)) if(agenda.ShowDialog(this)==DialogResult.OK&&agenda.Selected!=null) { Navigate(0); Select(agenda.Selected); } }; calendar.AddOnDate=d=> { quick.Composer.SetDate(d); quick.Reveal(); };
  addNote=new SoftPanel { Height=58,Dock=DockStyle.Top,BackColor=Theme.Entry,Padding=new Padding(10,0,10,0) };
  newNoteButton=Theme.Button(DataText.T("+ Thêm note","+ Add note"),OpenDraft,false); newNoteButton.Dock=DockStyle.Top; newNoteButton.Height=36; newNoteButton.TextAlign=ContentAlignment.MiddleLeft;
  ResetDraft();
  center.Controls.Add(list); center.Controls.Add(calendar); center.Controls.Add(gap); center.Controls.Add(addNote); center.Controls.Add(newNoteButton); center.Controls.Add(composer); center.Controls.Add(sub); center.Controls.Add(header);
  tabs=new WorkspaceTabs(); tabs.Changed=notes=>Navigate(notes?3:0);
  workspace=new Panel { Dock=DockStyle.Fill }; workspace.Controls.Add(center); rightColumn=new Panel { Dock=DockStyle.Right,Width=330,BackColor=Theme.Surface }; detail.Dock=DockStyle.Fill; rightColumn.Controls.Add(detail); listDivider=new Splitter { Dock=DockStyle.Right,Width=7,MinSize=260,MinExtra=240,BackColor=Theme.Line,Cursor=Cursors.VSplit }; listDivider.SplitterMoved+=(s,e)=>{ int available=workspace.ClientSize.Width; if(available>0) { desktop.ListRatio=Math.Max(.3,Math.Min(.75,(available-rightColumn.Width)/(double)available)); desktop.Save(Store); } }; workspace.Controls.Add(listDivider); workspace.Controls.Add(rightColumn); workspace.Controls.Add(tabs); Controls.Add(workspace); Controls.Add(sidebar);
  Resize+=(s,e)=>AdaptiveLayout(); center.Resize+=(s,e)=>{ LayoutHeader(); if(tabs!=null) { tabs.ListWidth=center.Width; tabs.Invalidate(); } }; quick=new QuickForm(store,Added,Icon);
  sync=new SyncEngine(store,()=>{ RichNoteForm.BackgroundFlush=true; try { return FlushEditors(); } finally { RichNoteForm.BackgroundFlush=false; } },()=>{ ShowDetails(Current); foreach(var f in floating.Values.ToArray()) f.Reload(); foreach(var f in noteEditors.ToArray()) f.Reload(); RefreshData(); },!testMode);
  Updates=new AppUpdates(store,sync); Updates.Changed+=()=>{ Text="NoteTasker · "+AppUpdates.Current+(Updates.Ready?" · "+DataText.T("Có bản cập nhật","Update ready"):""); }; Text="NoteTasker · "+AppUpdates.Current;
  sync.StatusChanged+=()=>{ sidebar.SyncStatus=sync.Enabled?sync.Status:""; sidebar.Invalidate(); }; sidebar.SyncStatus=sync.Enabled?sync.Status:"";
  if(!testMode) {
   tray=new NotifyIcon { Icon=BrandIcons.Get(SystemInformation.SmallIconSize.Width),Text="NoteTasker",Visible=true }; var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),BackColor=Theme.Surface,Font=Theme.Normal }; menu.Items.Add(L.T("Ghi nhanh"),null,(s,e)=>quick.Reveal()); menu.Items.Add(L.T("Mở NoteTasker"),null,(s,e)=>Reveal()); menu.Items.Add(L.T("Thoát"),null,(s,e)=>ExitApp()); tray.ContextMenuStrip=menu; tray.MouseClick+=(s,e)=>{ if(e.Button==MouseButtons.Left) Reveal(); }; tray.BalloonTipClicked+=(s,e)=>Reveal();
   timer=new Timer { Interval=3000 }; timer.Tick+=async(s,e)=>{ CheckReminders(); UpdateUndo(); if(Store.Data.Settings.AutoUpdates&&!Updates.Busy&&DateTime.UtcNow>=Updates.NextCheck) await Updates.Check(true); }; timer.Start();
  }
  undoDeleteButton=Theme.Button(DataText.T("Hoàn tác xoá · Ctrl+Z · trong 5 phút","Undo deletion · Ctrl+Z · within 5 minutes"),UndoLastDelete,false);undoDeleteButton.Dock=DockStyle.Bottom;undoDeleteButton.Height=42;undoDeleteButton.Visible=false;var undoTimer=new Timer{Interval=1000};undoTimer.Tick+=(s,e)=>{if(undoDeleteButton.Visible)UpdateUndo();};undoTimer.Start();Disposed+=(s,e)=>undoTimer.Dispose();Controls.Add(undoDeleteButton);Controls.SetChildIndex(undoDeleteButton,1);
  KeyPreview=true; KeyDown+=(s,e)=>{ if(e.Control&&(e.KeyCode==Keys.F||e.KeyCode==Keys.K)&&search.Visible) { search.Focus(); search.SelectAll(); e.Handled=e.SuppressKeyPress=true; return; } if(e.Alt&&e.KeyCode==Keys.D1) { Navigate(3); e.Handled=e.SuppressKeyPress=true; return; } if(e.Alt&&e.KeyCode==Keys.D2) { Navigate(0); e.Handled=e.SuppressKeyPress=true; return; } if(e.Control&&e.Shift&&e.KeyCode==Keys.F&&Current!=null&&Current.IsNote) { OpenNote(Current,true); e.Handled=e.SuppressKeyPress=true; return; } if(e.Control&&e.KeyCode==Keys.N) { quick.Reveal(); e.SuppressKeyPress=true; } if(e.KeyCode==Keys.Escape&&activePage is SettingsPage) { if(((SettingsPage)activePage).CanLeave) ReturnWorkspace(); e.Handled=e.SuppressKeyPress=true; return; } if(e.KeyCode==Keys.Escape) { TextGestures.CancelSelection(this); list.Selection.Clear(); list.Invalidate(); e.Handled=e.SuppressKeyPress=true; } };
  FormClosing+=(s,e)=> { if(activePage is SettingsPage&&!((SettingsPage)activePage).CanLeave) { e.Cancel=true; return; } if(!detail.Flush()) { e.Cancel=true; return; } foreach(var f in floating.Values.ToArray()) if(!f.Flush()) { e.Cancel=true; return; } foreach(var f in noteEditors.ToArray()) if(!f.Flush()) { e.Cancel=true; return; } list.FinishAll(); if(!exiting&&e.CloseReason==CloseReason.UserClosing&&!testMode) { e.Cancel=true; Hide(); if(!trayHintShown&&tray!=null) { trayHintShown=true; tray.ShowBalloonTip(4000,"NoteTasker",DataText.T("NoteTasker vẫn chạy ở khay để nhắc việc. Chọn Thoát trong menu khay để tắt hẳn.","NoteTasker keeps running in the tray for reminders. Use Exit in the tray menu to quit."),ToolTipIcon.Info); } } };
  FormClosed+=(s,e)=> { UnregisterHotKey(Handle,1); sync.Dispose(); if(timer!=null) timer.Dispose(); if(tray!=null) tray.Dispose(); foreach(var f in floating.Values.ToArray()) { f.AppClosing=true; f.Close(); } foreach(var f in noteEditors.ToArray()) { f.AppClosing=true; f.Close(); } quick.Dispose(); };
  Shown+=(s,e)=> { if(!testMode) { try { string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".updates"); string result=AppUpdates.TakeResult(root); if(result!=null) { Store.Log("update.result "+(result.StartsWith("Updated")?"ok":"failed")); if(!result.StartsWith("Updated")&&tray!=null) tray.ShowBalloonTip(8000,"NoteTasker",DataText.T("Bản cập nhật trước chưa cài được; app cũ vẫn giữ nguyên. Chi tiết: ","The last update was not installed; the previous app is unchanged. Details: ")+result,ToolTipIcon.Warning); } int pruned=AppUpdates.Prune(root,new Version(AppUpdates.Current)); if(pruned>0) Store.Log("update.pruned count="+pruned); } catch { Store.Log("update.housekeeping_failed"); } if(!ChangeHotkey(Store.Data.Settings.HotModifiers,Store.Data.Settings.HotKey)) MessageBox.Show(L.T("Phím tắt đang bị trùng. Bạn có thể đổi trong Cài đặt."),"NoteTasker"); if(background) Hide(); CheckReminders(); } };
  Application.AddMessageFilter(this); Deactivate+=(s,e)=>{ RichNoteForm.BackgroundFlush=true; try { FlushEditors(); } finally { RichNoteForm.BackgroundFlush=false; } }; ThemeEngine.Changed+=ThemeChanged; L.Apply(this); RefreshData(); if(!testMode) Shown+=(s,e)=>RestoreWindows();
 }
 public void Navigate(int v) {
  if(activePage is SettingsPage&&!((SettingsPage)activePage).CanLeave) return;
  if(!FlushEditors()) return;
  sidebar.SettingsMode=v==4; search.Parent.Visible=v!=4; search.Visible=v!=4; if(v>=4) { if(view<4) previousView=view; view=v; if(activePage!=null) { workspace.Controls.Remove(activePage); activePage.Dispose(); } center.Visible=rightColumn.Visible=tabs.Visible=false; listDivider.Visible=false; sidebar.Selected=v; sidebar.Invalidate(); activePage=v==4?(Control)new SettingsPage(Store,sync,ChangeHotkey,RefreshData,ReturnWorkspace):new NotificationPage(Store,r=>{ var n=Store.Data.Notes.FirstOrDefault(x=>x.Id==r.TaskId); Navigate(n!=null&&n.IsNote?3:0); if(n!=null) Select(n); },ReturnWorkspace); workspace.Controls.Add(activePage); var settings=activePage as SettingsPage; if(settings!=null) { settings.UseExternalNavigation(); sidebar.SettingsSection=settings.SelectedSection; sidebar.SettingsSelect=i=>settings.OpenSection(i); settings.SectionChanged=i=>{ sidebar.SettingsSection=i; sidebar.Invalidate(); }; } activePage.BringToFront(); return; }
  if(activePage!=null) { workspace.Controls.Remove(activePage); activePage.Dispose(); activePage=null; } center.Visible=tabs.Visible=true;
  view=v; if(draftNote!=null&&!draftNote.Persisted) draftNote.FloatRequested=n=>OpenNote(n,true); draftNote.Note.Group=currentGroup; sidebar.NoteMode=v==3; tabs.NotesSelected=v==3; tabs.Invalidate(); sidebar.Selected=v==3?0:v; sidebar.Invalidate(); calendar.Visible=v==1; list.Visible=v!=1; composer.Visible=v==0||v==3; ShowDetails(null); Current=null; RefreshData();
 }
 void LayoutHeader() { header.Visible=view==1&&string.IsNullOrWhiteSpace(search.Text); bool month=header.Visible; previousMonth.Visible=nextMonth.Visible=month; heading.SetBounds(40,0,110,40); heading.TextAlign=ContentAlignment.MiddleCenter; heading.Font=Theme.Tab; previousMonth.SetBounds(0,4,30,32); nextMonth.SetBounds(158,4,30,32); }
 void AdaptiveLayout() { if(rightColumn==null||center==null) return; sidebar.Width=ClientSize.Width<960?156:182; int available=Math.Max(0,ClientSize.Width-sidebar.Width); rightColumn.Visible=view<4&&(view!=1||!string.IsNullOrWhiteSpace(search.Text)); rightColumn.Width=Math.Max(260,Math.Min(Math.Max(260,available-260),(int)(available*(1-desktop.ListRatio)))); listDivider.Visible=rightColumn.Visible; center.Padding=new Padding(18,18,18,14); if(draftNote!=null&&addNote!=null) addNote.Height=draftNote.DesiredDraftHeight; if(search.Parent!=null) search.Parent.Width=Math.Max(100,sidebar.Width-30); LayoutHeader(); tabs.ListWidth=center.Width; tabs.Invalidate(); calendar.Invalidate(); list.Invalidate(); }
 void UpdateMonth() { heading.Text=L.Month(calendar.Month); LayoutHeader(); calendar.Invalidate(); }
 public void RefreshData() {
  UpdateUndo();
  if(view>=4) { if(activePage is NotificationPage) ((NotificationPage)activePage).RefreshRecords(); sidebar.Invalidate(); return; }
  foreach(var pair in floating.ToArray()) { var item=Store.Data.Notes.FirstOrDefault(n=>n.Id==pair.Key); if(item==null||!item.IsNote) { pair.Value.AppClosing=true; pair.Value.Close(); desktop.Windows.RemoveAll(p=>p.Id==pair.Key); desktop.Save(Store); } }
  foreach(var f in noteEditors.ToArray()) if(f.Persisted&&!Store.Data.Notes.Contains(f.Note)) { f.SkipSave=true; if(f==draftNote) ResetDraft(); else if(f==selectedNote) { selectedNote=null; noteEditors.Remove(f); list.AttachInline(null,null); if(f.Parent!=null) f.Parent.Controls.Remove(f); f.Dispose(); } else f.Close(); }
  foreach(var editor in noteEditors.ToArray()) editor.Reload();
  detail.RefreshClock();
  if(Current!=null&&!Store.Data.Notes.Contains(Current)) { Current=null; list.Selected=null; ShowDetails(null); }
  sidebar.Groups=Store.Data.NoteGroups.Concat(Store.Data.Notes.Where(n=>n.IsNote).Select(n=>n.Group)).Where(g=>!string.IsNullOrEmpty(g)).Distinct().OrderBy(g=>g).ToList(); sidebar.ActiveGroup=currentGroup; sidebar.Invalidate();
  string q=TextRules.Fold(search.Text.Trim()); bool searching=q.Length>0; var notes=Store.Data.Notes.Where(n=>TextRules.Fold(n.Title+" "+n.Body).Contains(q)); if(searching&&searchFilter>0) notes=notes.Where(n=>searchFilter==1?n.IsNote:searchFilter==2?!n.IsNote&&!n.Done:n.Done);
  var shown=searching?notes.OrderByDescending(n=>n.Pinned&&!n.Done).ThenBy(n=>n.IsNote&&n.ManualOrder>0?1:0).ThenBy(n=>n.IsNote?n.ManualOrder:0).ThenByDescending(n=>n.IsNote?NotePresentation.Edited(n):DateTime.MinValue).ThenBy(n=>n.Done?n.CompletedAt:n.Due).ToList():view==2?notes.Where(n=>n.Done).OrderByDescending(n=>n.CompletedAt).ToList():notes.Where(n=>!n.Done&&n.IsNote==(view==3)&&(view!=3||currentGroup==""||n.Group==currentGroup)).OrderByDescending(n=>n.Pinned).ThenBy(n=>n.IsNote&&n.ManualOrder>0?1:0).ThenBy(n=>n.IsNote?n.ManualOrder:0).ThenByDescending(n=>n.IsNote?NotePresentation.Edited(n):DateTime.MinValue).ThenBy(n=>n.Due).ToList(); list.SearchMode=searching; list.NoteMode=view==3;
  calendar.Visible=view==1&&!searching; list.Visible=view!=1||searching; composer.Visible=view==0&&!searching; addNote.Visible=view==3&&!searching&&draftOpen; newNoteButton.Visible=view==3&&!searching&&!draftOpen;
  var spacing=center.Controls.Find("workspaceGap",false).FirstOrDefault(); if(spacing!=null) spacing.Height=view==1?4:14; list.RefreshItems(shown); calendar.Notes=notes.ToList(); calendar.Invalidate();
  heading.Text=searching?L.T("Kết quả tìm kiếm"):view==1?L.Month(calendar.Month):view==2?L.T("Đã hoàn thành"):view==3?L.T("Note"):"Task";
  sub.Visible=view!=1||searching; sub.Text=searching?shown.Count+DataText.T(" kết quả · "," results · ")+SearchFilterName(searchFilter)+" ▾":view==2?shown.Count+L.T(" việc đã hoàn thành"):shown.Count+L.T(view==3?L.T(" note"):L.T(" task")); LayoutHeader(); AdaptiveLayout();
 }
 void Added(Note n) { Store.Log("note.created"); if(string.IsNullOrWhiteSpace(search.Text)) Navigate(n.IsNote?3:0); RefreshData(); if(Visible) Select(n); }
 public void Select(Note n) { if(!FlushEditors()) return; if(draftNote!=null&&draftNote.Persisted&&draftNote.Note==n) ResetDraft(); Current=n; if(!selectingFromList) list.SelectItems(n,false,false); list.Selected=n; list.RefreshItems(list.Notes); ShowDetails(n); list.EnsureVisible(n); AdaptiveLayout(); }
 public void EditDate(Note n) { Select(n); if(Current!=n||n.IsNote) return; var r=list.DateBounds(n); var popup=new SchedulePopup(n,Store.Data.Settings); popup.FormClosed+=(s,e)=>{ if(popup.DialogResult==DialogResult.OK&&Store.Data.Notes.Contains(n)) { var previous=n.Copy(); UiDate.PutSchedule(n,popup.Result); try { Store.Save(); } catch { n.TakeEditable(previous); throw; } if(Current==n) ShowDetails(n); RefreshData(); } popup.Dispose(); }; popup.ShowAt(list,list.PointToScreen(new Point(44,r.Bottom+6))); }
 public void Complete(Note n) { if(n.IsNote) return; if(!detail.Flush()) return; if(n.Done) CommitCompletion(n); else list.BeginFade(n,()=>CommitCompletion(n)); }
 bool CommitCompletion(Note n) {
  if(!Store.Data.Notes.Contains(n)) return false; var previous=n.Copy(); var before=Store.Data.Notes.ToList(); var snapshots=before.ToDictionary(x=>x,x=>{ var c=x.Copy(); c.Id=x.Id; return c; });
  try { Schedule.Complete(Store.Data,n,DateTime.Now); Store.Save(); }
  catch { Store.Data.Notes=before; foreach(var pair in snapshots) { pair.Key.TakeEditable(pair.Value); pair.Key.Done=pair.Value.Done; pair.Key.CompletedAt=pair.Value.CompletedAt; } Store.Log("storage.completion_failed"); RefreshData(); throw; }
  Store.Log("note.completed_or_restored"); if(Current==n) { Current=null; list.Selected=null; ShowDetails(null); } RefreshData(); return true;
 }
 public bool ChangeHotkey(int mod,int key) {
  if(testMode) return true;
  UnregisterHotKey(Handle,1);
  if(RegisterHotKey(Handle,1,(uint)(mod|0x4000),(uint)key)) return true;
  RegisterHotKey(Handle,1,(uint)(Store.Data.Settings.HotModifiers|0x4000),(uint)Store.Data.Settings.HotKey); return false;
 }
 protected override void WndProc(ref Message m) { if(m.Msg==0x312) { quick.Reveal(); return; } if(m.Msg==Program.WakeMessage) { Reveal(); return; } base.WndProc(ref m); }
 void ReturnWorkspace() { Note selected=Current; Navigate(previousView); if(view<4&&selected!=null&&Store.Data.Notes.Contains(selected)) Select(selected); }
 void ThemeChanged(Dictionary<int,Color> colors) { try{ThemeShortcut.Update(Store,false);}catch{Store.Log("theme.shortcut_failed");} if(tray!=null) tray.Icon=BrandIcons.Get(SystemInformation.SmallIconSize.Width); ThemeEngine.Apply(this,colors); if(quick!=null) ThemeEngine.Apply(quick,colors); foreach(var f in noteEditors.ToArray()) ThemeEngine.Apply(f,colors); Invalidate(true); }
 public void RecordNotice(Note n,bool test) { string id=test?Guid.NewGuid().ToString("N"):n.Id+"-"+n.Due.Ticks+"-"+n.SnoozeUntil.Ticks+(n.MissedRepeated?"-repeat15":""); if(Store.Data.Notifications.Any(x=>x.Id==id)) return; Store.Data.Notifications.Add(new NoticeRecord { Id=id,TaskId=test?"":n.Id,Title=n.Title,Body=n.Body,At=DateTime.UtcNow,Due=n.Due }); if(Store.Data.Notifications.Count>500) Store.Data.Notifications.RemoveRange(0,Store.Data.Notifications.Count-500); }
 public void MoveNote(Note dragged,Note target,bool after) { if(!FlushEditors()||dragged==target||!dragged.IsNote||!target.IsNote||dragged.Pinned!=target.Pinned) return; var notes=list.Notes.Where(n=>n.IsNote&&n.Pinned==dragged.Pinned).ToList(); if(!notes.Remove(dragged)||!notes.Contains(target)) return; notes.Insert(notes.IndexOf(target)+(after?1:0),dragged); var previous=notes.ToDictionary(n=>n,n=>n.ManualOrder); for(int i=0;i<notes.Count;i++) notes[i].ManualOrder=i+1; try { Store.Save(); } catch { foreach(var pair in previous) pair.Key.ManualOrder=pair.Value; throw; } reorderingNotes=true; try { RefreshData(); } finally { reorderingNotes=false; } }
 bool trayHintShown; int searchFilter;
 static string SearchFilterName(int f) { return f==1?DataText.T("Chỉ Note","Notes only"):f==2?DataText.T("Chỉ Task chưa xong","Open tasks only"):f==3?DataText.T("Đã hoàn thành","Completed"):DataText.T("Tất cả","Everything"); }
 void ChooseSearchFilter() { if(string.IsNullOrWhiteSpace(search.Text)) return; var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),Font=Theme.Normal }; for(int i=0;i<4;i++) { int f=i; var item=new ToolStripMenuItem(SearchFilterName(f),null,(s,e)=>{ searchFilter=f; RefreshData(); }); item.Checked=searchFilter==f; menu.Items.Add(item); } MenuLifetime.Attach(menu,this); menu.Show(sub,new Point(0,sub.Height)); }
 // 3.0: bulk actions for multi-selection.
 public void CompleteItems(List<Note> notes) { if(!FlushEditors()) return; foreach(var n in notes.Where(x=>Store.Data.Notes.Contains(x)&&!x.IsNote&&!x.Done).ToList()) CommitCompletion(n); list.Selection.Clear(); RefreshData(); }
 public void RescheduleItems(List<Note> notes) { notes=notes.Where(x=>Store.Data.Notes.Contains(x)&&!x.IsNote&&!x.Done).ToList(); if(notes.Count==0||!FlushEditors()) return; var popup=new SchedulePopup(notes[0],Store.Data.Settings); popup.FormClosed+=(s,e)=>{ if(popup.DialogResult==DialogResult.OK) { var previous=notes.ToDictionary(n=>n,n=>{ var c=n.Copy(); c.Id=n.Id; return c; }); foreach(var n in notes) UiDate.PutSchedule(n,popup.Result); try { Store.Save(); } catch { foreach(var pair in previous) pair.Key.TakeEditable(pair.Value); throw; } Store.Log("schedule.bulk count="+notes.Count); RefreshData(); } popup.Dispose(); }; popup.ShowAt(list,Cursor.Position); }
 void ChooseGroupMany(List<Note> notes) { notes=notes.Where(x=>x.IsNote).ToList(); if(notes.Count==0) return; var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),Font=Theme.Normal }; Action<string> assign=group=>{ foreach(var n in notes) AssignGroup(n,group); }; menu.Items.Add(DataText.T("Chưa phân nhóm","Ungrouped"),null,(s,e)=>assign("")); foreach(string name in sidebar.Groups) { string group=name; menu.Items.Add(group,null,(s,e)=>assign(group)); } MenuLifetime.Attach(menu,this); menu.Show(Cursor.Position); }
 public void PinItems(List<Note> notes) { if(!FlushEditors()||notes.Count==0) return; bool pin=notes.Any(n=>!n.Pinned); var previous=notes.ToDictionary(n=>n,n=>n.Pinned); foreach(var n in notes) n.Pinned=pin; try { Store.Save(); } catch { foreach(var p in previous) p.Key.Pinned=p.Value; throw; } RefreshData(); }
 public void DeleteItems(List<Note> notes) { notes=notes.Where(n=>Store.Data.Notes.Contains(n)).Distinct().ToList(); if(notes.Count==0||!FlushEditors()) return; RemoveItems(notes); }
 public void RemoveItems(List<Note> notes) { if(!FlushEditors()) return; DeleteJournal.Delete(Store,notes); RefreshData(); }
 public void Reveal() { Show(); WindowState=FormWindowState.Normal; Activate(); composer.FocusInput(); }
 public void TestNotice() { var n=new Note { Title=DataText.T("Thông báo thử","Test notification"),Body=DataText.T("Thông báo của bạn sẽ xuất hiện ở đây.","Your reminders will appear here."),Due=DateTime.Now }; RecordNotice(n,true); Store.Save(); TestNotification(); }
 void TestNotification() { if(reminderWindow!=null&&!reminderWindow.IsDisposed) return; ShowReminder(new List<Note>{ new Note { Title=L.T("Thông báo thử đã sẵn sàng."),Due=DateTime.Now } },true); Store.Log("notification.test"); }
 void CheckReminders() {
  if(Store.Data.Settings.ColorMode=="system"&&ThemeEngine.Dark!=ThemeEngine.SystemDark()) ThemeEngine.Set(Store.Data.Settings);
  DateTime minute=new DateTime(DateTime.Now.Year,DateTime.Now.Month,DateTime.Now.Day,DateTime.Now.Hour,DateTime.Now.Minute,0); if(minute!=uiMinute) { uiMinute=minute; list.Today=minute.Date; RefreshData(); }
  if(Store.Data.Notes.Count==0) return;
  // 3.0: every due task joins one reminder queue; nothing waits behind an open popup.
  DateTime now=DateTime.Now; var due=Schedule.CollectDue(Store.Data,now,10);
  if(due.Count==0) return;
  foreach(var n in due) RecordNotice(n,false); Store.Save(); RefreshData(); Store.Log("notification.requested count="+due.Count);
  ShowReminder(due);
 }
 readonly List<Note> reminderQueue=new List<Note>();
 public int PendingReminders { get { return reminderQueue.Count; } }
 void SnoozeTask(Note n,DateTime until) { if(!Store.Data.Notes.Contains(n)||n.Done) return; DateTime old=n.SnoozeUntil; n.SnoozeUntil=until; try { Store.Save(); } catch { n.SnoozeUntil=old; throw; } Store.Log("notification.snoozed"); }
 void NextReminder(Form f,Note n) { reminderQueue.Remove(n); f.Tag="advance"; f.Close(); if(reminderQueue.Count>0&&!testMode) ShowQueued(false); }
 public Form BuildReminder(Note n,bool test) {
  var f=new ReminderToast { Text="NoteTasker",Icon=Icon,Font=Theme.Normal,BackColor=Theme.Surface,TopMost=true,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.FixedToolWindow,MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(340,146),StartPosition=FormStartPosition.Manual };
  BrandIcons.Apply(f); f.Shown+=(s,e)=>Bell.Play(Store); Rectangle a=(Visible?Screen.FromControl(this):Screen.FromPoint(Cursor.Position)).WorkingArea; f.Location=new Point(a.Right-f.Width-18,a.Bottom-f.Height-18);
  int others=reminderQueue.Count(x=>x!=n);
  f.Controls.Add(new Label { Text=n.Title,ForeColor=Theme.Ink,Font=Theme.Bold,AutoEllipsis=true,Left=14,Top=10,Width=others>0?250:312,Height=20 });
  if(others>0) f.Controls.Add(new Label { Name="queueCount",Text=DataText.T("+"+others+" việc nữa","+"+others+" more"),ForeColor=Theme.Muted,Font=Theme.Small,TextAlign=ContentAlignment.MiddleRight,Left=262,Top=11,Width=64,Height=18 });
  DateTime at=n.ReminderAt!=DateTime.MinValue?n.ReminderAt:n.Due;
  f.Controls.Add(new Label { Text=UiDate.Exact(at,DateTime.Today)+(n.Repeat!="none"?" · "+Schedule.Label(n):""),ForeColor=Theme.Muted,Font=Theme.Small,AutoEllipsis=true,Left=14,Top=32,Width=312,Height=18 });
  var bodyLabel=new Label { Text=string.IsNullOrWhiteSpace(n.Body)||n.Body.Trim()==n.Title.Trim()?"":n.Body,Font=Theme.Normal,AutoEllipsis=true,ForeColor=Theme.Ink,Left=14,Top=52,Width=312,Height=40,Cursor=Cursors.Hand }; f.Controls.Add(bodyLabel);
  Action open=()=>{ if(!test&&Store.Data.Notes.Contains(n)) { Reveal(); search.Clear(); Navigate(n.IsNote?3:0); Select(n); } NextReminder(f,n); };
  bodyLabel.Click+=(s,e)=>open();
  var complete=Theme.Button(L.T("Hoàn thành"),()=>{ if(!test&&Store.Data.Notes.Contains(n)&&!n.Done) { if(!detail.Flush()||!CommitCompletion(n)) return; Bell.Complete(Store); } NextReminder(f,n); },true); complete.SetBounds(14,102,112,32); f.Controls.Add(complete);
  var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),Font=Theme.Normal }; MenuLifetime.Attach(menu,f);
  menu.Items.Add(DataText.T("10 phút","10 minutes"),null,(s,e)=>{ if(!test) SnoozeTask(n,DateTime.Now.AddMinutes(10)); NextReminder(f,n); });
  menu.Items.Add(DataText.T("1 giờ","1 hour"),null,(s,e)=>{ if(!test) SnoozeTask(n,DateTime.Now.AddHours(1)); NextReminder(f,n); });
  menu.Items.Add(DataText.T("Ngày mai ","Tomorrow ")+Store.Data.Settings.Hour+"h"+Store.Data.Settings.Minute.ToString("00"),null,(s,e)=>{ if(!test) SnoozeTask(n,DateTime.Today.AddDays(1).AddHours(Store.Data.Settings.Hour).AddMinutes(Store.Data.Settings.Minute)); NextReminder(f,n); });
  Button snooze=null; snooze=Theme.Button(DataText.T("Hoãn ▾","Snooze ▾"),()=>menu.Show(snooze,new Point(0,snooze.Height)),false); snooze.Tag=menu; snooze.SetBounds(134,102,96,32); f.Controls.Add(snooze);
  var openButton=Theme.Button(DataText.T("Mở","Open"),open,false); openButton.SetBounds(238,102,88,32); f.Controls.Add(openButton);
  return f;
 }
 void ShowReminder(List<Note> notes,bool test=false) {
  if(test) { var t=BuildReminder(notes[0],true); t.FormClosed+=(s,e)=>t.Dispose(); t.Show(); return; }
  foreach(var n in notes) if(!reminderQueue.Contains(n)) reminderQueue.Add(n);
  ShowQueued(true);
 }
 void ShowQueued(bool arrived) {
  reminderQueue.RemoveAll(n=>!Store.Data.Notes.Contains(n)||n.Done); if(reminderQueue.Count==0) return;
  if(reminderWindow!=null&&!reminderWindow.IsDisposed) { reminderWindow.Tag="advance"; reminderWindow.Close(); }
  var f=BuildReminder(reminderQueue[0],false); reminderWindow=f; f.FormClosed+=(s,e)=>{ if(reminderWindow==f) reminderWindow=null; if(!"advance".Equals(f.Tag)) reminderQueue.Clear(); f.Dispose(); }; f.Show();
 }
 public void Pin(Note n,bool topmost) {
  if(topmost&&n.IsNote) { OpenNote(n,true); return; }
  bool old=n.Pinned; n.Pinned=!n.Pinned; try { Store.Save(); } catch { n.Pinned=old; throw; } Store.Log("note.pin_changed"); RefreshData();
 }
 public void ToggleFloating(Note n) {
  FloatingNote existing; if(floating.TryGetValue(n.Id,out existing)) { existing.Close(); return; }
  var pos=desktop.Windows.FirstOrDefault(p=>p.Id==n.Id); if(pos==null) { var area=Screen.PrimaryScreen.WorkingArea; pos=new Placement { Id=n.Id,X=area.Right-350,Y=area.Top+60 }; desktop.Windows.Add(pos); }
  var f=new FloatingNote(Store,n,pos,Icon,()=>{ if(Current==n) ShowDetails(n); RefreshData(); },()=>desktop.Save(Store)); floating[n.Id]=f;
  f.FormClosed+=(s,e)=>{ floating.Remove(n.Id); if(!f.AppClosing) { desktop.Windows.Remove(pos); desktop.Save(Store); } f.Dispose(); }; desktop.Save(Store); f.Show();
 }
 void RestoreWindows() { foreach(var pos in desktop.Windows.ToArray()) { var n=Store.Data.Notes.FirstOrDefault(x=>x.Id==pos.Id&&x.IsNote); if(n!=null) OpenNote(n,true); else desktop.Windows.Remove(pos); } desktop.Save(Store); }
 public void OpenNote(Note n,bool topmost) {
  var existing=n==null?null:noteEditors.FirstOrDefault(f=>f.Note==n&&f.TopLevel);
  if(existing!=null) { if(topmost) existing.TopMost=true; RememberNoteWindow(existing); if(!testMode) { existing.Show(); existing.Activate(); existing.FocusEnd(); } return; }
  var form=new RichNoteForm(Store,n,Icon,RefreshData); form.PreviewChanged=PreviewNote; form.PinRequested=n2=>Pin(n2,false); form.FloatRequested=n2=>OpenNote(n2,true); form.DeleteCommitted=QueueRefresh; noteEditors.Add(form); form.TopMost=topmost;
  var position=n==null?null:desktop.Windows.FirstOrDefault(p=>p.Id==n.Id);
  if(position!=null) { var area=Screen.FromPoint(new Point(position.X,position.Y)).WorkingArea; form.StartPosition=FormStartPosition.Manual; form.Size=new Size(Math.Min(area.Width,Math.Max(300,position.Width)),Math.Min(area.Height,Math.Max(260,position.Height))); form.Location=new Point(Math.Max(area.Left,Math.Min(position.X,area.Right-form.Width)),Math.Max(area.Top,Math.Min(position.Y,area.Bottom-form.Height))); }
  form.PositionChanged=()=>RememberNoteWindow(form); form.FormClosed+=(s,e)=>{ noteEditors.Remove(form); if(!form.AppClosing) { desktop.Windows.RemoveAll(p=>p.Id==form.Note.Id); desktop.Save(Store); } form.Dispose(); }; if(testMode) { IntPtr handle=form.Handle; } else form.Show(); RememberNoteWindow(form);
 }
 void RememberNoteWindow(RichNoteForm form) { var position=desktop.Windows.FirstOrDefault(p=>p.Id==form.Note.Id); if(!form.TopMost) { if(position!=null) desktop.Windows.Remove(position); } else { if(position==null) { position=new Placement { Id=form.Note.Id }; desktop.Windows.Add(position); } position.X=form.Left; position.Y=form.Top; position.Width=form.Width; position.Height=form.Height; } desktop.Save(Store); }
 void DeleteItem(Note n) { if(!FlushEditors()||!Store.Data.Notes.Contains(n)) return; RemoveItem(n); }
 public bool RemoveItem(Note n) { if(!FlushEditors()||!Store.Data.Notes.Contains(n)) return false; DeleteJournal.Delete(Store,new[]{n}); RefreshData(); return true; }
 public bool AddGroupName(string name) { name=(name??"").Trim(); if(name.Length==0||name.Length>80) return false; if(Store.Data.NoteGroups.Contains(name)||Store.Data.Notes.Any(n=>n.IsNote&&n.Group==name)) return false; Store.Data.NoteGroups.Add(name); try { Store.Save(); } catch { Store.Data.NoteGroups.Remove(name); throw; } RefreshData(); return true; }
 void CreateGroup() { if(!FlushEditors()) return; using(var dialog=new GroupNameForm()) if(dialog.ShowDialog(this)==DialogResult.OK) { AddGroupName(dialog.GroupName); currentGroup=dialog.GroupName; Navigate(3); if(draftNote.Persisted) ResetDraft(); else draftNote.FloatRequested=n=>OpenNote(n,true); draftNote.Note.Group=currentGroup; } }
 void RenameGroupItem(string oldName) { if(!FlushEditors()||string.IsNullOrEmpty(oldName)) return; using(var dialog=new GroupNameForm { Text=DataText.T("Đổi tên Group","Rename group") }) if(dialog.ShowDialog(this)==DialogResult.OK&&dialog.GroupName!=oldName) { string next=dialog.GroupName; if(Store.Data.NoteGroups.Remove(oldName)&&!Store.Data.NoteGroups.Contains(next)) Store.Data.NoteGroups.Add(next); foreach(var n in Store.Data.Notes.Where(x=>x.IsNote&&x.Group==oldName)) { n.Group=next; n.Updated=DateTime.UtcNow; } Store.Save(); if(currentGroup==oldName) currentGroup=next; RefreshData(); } }
 void DeleteGroupItem(string name) { if(!FlushEditors()||string.IsNullOrEmpty(name)) return; if(!ConfirmPopup.Ask(this,DataText.T("Xóa Group \""+name+"\"? Các note bên trong sẽ về Chưa phân nhóm.","Delete group \""+name+"\"? Notes inside become ungrouped."))) return; Store.Data.NoteGroups.Remove(name); foreach(var n in Store.Data.Notes.Where(x=>x.IsNote&&x.Group==name)) { n.Group=""; n.Updated=DateTime.UtcNow; } Store.Save(); if(currentGroup==name) currentGroup=""; RefreshData(); }
 public void AssignGroup(Note n,string group) { if(!FlushEditors()||!Store.Data.Notes.Contains(n)||!n.IsNote) return; string old=n.Group; DateTime oldUpdated=n.Updated; long oldOrder=n.ManualOrder; n.ManualOrder=0; n.Group=group; n.Updated=DateTime.UtcNow; try { Store.Save(); } catch { n.Group=old; n.ManualOrder=oldOrder; n.Updated=oldUpdated; throw; } RefreshData(); }
 void ChooseGroup(Note n) { var menu=new ContextMenuStrip { ShowImageMargin=false,Renderer=new FlatMenuRenderer(),Font=Theme.Normal }; menu.Items.Add(DataText.T("Chưa phân nhóm","Ungrouped"),null,(s,e)=>AssignGroup(n,"")); foreach(string name in sidebar.Groups) { string group=name; menu.Items.Add(group,null,(s,e)=>AssignGroup(n,group)); } menu.Items.Add(DataText.T("Tạo Group…","New group…"),null,(s,e)=>{ using(var dialog=new GroupNameForm()) if(dialog.ShowDialog(this)==DialogResult.OK) { AddGroupName(dialog.GroupName); AssignGroup(n,dialog.GroupName); } }); MenuLifetime.Attach(menu,this); menu.Show(Cursor.Position); }
 void PreviewNote(Note n,string title,string body) { if(title==null) livePreviews.Remove(n.Id); else livePreviews[n.Id]=TaskList.Preview(new Note { Title=title,Body=body,BodyRtf=RichNoteForm.LivePreviewRtf??"",TitleExplicit=n.TitleExplicit }); if(selectedNote!=null&&selectedNote.Note==n) { list.RefreshInlineHeight(); } else list.Invalidate(); }
 void QueueRefresh() { if(IsHandleCreated&&!IsDisposed) BeginInvoke((Action)(()=>{ if(!IsDisposed) RefreshData(); })); }
 void ResetDraft() {
  draftOpen=false; if(draftNote!=null) { if(!draftNote.Flush()) return; noteEditors.Remove(draftNote); addNote.Controls.Remove(draftNote); draftNote.Dispose(); }
  draftNote=new RichNoteForm(Store,null,null,RefreshData); draftNote.Editor.ScrollOutside=delta=>list.ScrollPage(delta); draftNote.PreviewChanged=PreviewNote; draftNote.DeleteCommitted=QueueRefresh; draftNote.AutoScaleMode=AutoScaleMode.None; draftNote.TopLevel=false; draftNote.FormBorderStyle=FormBorderStyle.None; draftNote.MinimumSize=Size.Empty; draftNote.Dock=DockStyle.Fill; draftNote.Padding=new Padding(12,8,12,4); draftNote.BackColor=Theme.Entry; draftNote.TitleInput.Visible=false; draftNote.Editor.BackColor=Theme.Entry; draftNote.CommitRequested=()=>{ if(draftNote.Flush()) { ResetDraft(); RefreshData(); } }; draftNote.PinRequested=n=>{ if(Store.Data.Notes.Contains(n)) Pin(n,false); else { n.Pinned=!n.Pinned; } }; draftNote.FloatRequested=n=>OpenNote(n,true); draftNote.Note.Group=currentGroup; draftNote.ConfigureDraft(expanded=>addNote.Height=draftNote.DesiredDraftHeight); addNote.Height=draftNote.DesiredDraftHeight; noteEditors.Add(draftNote); addNote.Controls.Add(draftNote); draftNote.Show();
 }
 public void OpenDraft() { if(!FlushEditors()) return; ShowDetails(null); Current=null; draftOpen=true; RefreshData(); draftNote.Editor.Focus(); }
 public bool CloseNotes() { if(IsDisposed) return true; if(!FlushEditors()) return false; ShowDetails(null); Current=null; list.Selected=null; list.Selection.Clear(); if(draftOpen) ResetDraft(); RefreshData(); return true; }
 public bool PreFilterMessage(ref Message message) { if(message.Msg==0x20A&&!IsDisposed&&IsHandleCreated&&Visible&&view==3&&list.Visible) { long wheelPoint=message.LParam.ToInt64(); Point pointer=new Point((short)wheelPoint,(short)(wheelPoint>>16)); var wheelTarget=Control.FromChildHandle(message.HWnd); if(wheelTarget!=null&&(wheelTarget==this||Contains(wheelTarget))&&center.RectangleToScreen(center.ClientRectangle).Contains(pointer)&&!(draftOpen&&addNote.Visible&&addNote.RectangleToScreen(addNote.ClientRectangle).Contains(pointer))) { int delta=(short)(message.WParam.ToInt64()>>16); list.ScrollPage(delta); return true; } } if(message.Msg!=0x201) return false; if(IsDisposed||!IsHandleCreated||!Visible) return false; var target=Control.FromChildHandle(message.HWnd); if(target==null||(target!=this&&!Contains(target))) return false; int xy=message.LParam.ToInt32(); bool blank=target==this||target==workspace||target==center||target==header||target.Name=="workspaceGap"||(target==list&&list.IsBlankAt(new Point((short)xy,(short)(xy>>16)))); if(!blank) return false; var active=selectedNote; var openDraft=draftOpen&&addNote.Visible?draftNote:null; if(active!=null||openDraft!=null) BeginInvoke((Action)(()=>{ if(!IsDisposed&&((active!=null&&selectedNote==active)||(openDraft!=null&&draftOpen&&draftNote==openDraft))) CloseNotes(); })); return false; }

 void ShowDetails(Note n) {
  if(rightColumn==null) { detail.ShowNote(n); return; }
  if(selectedNote!=null&&selectedNote.Note==n) { selectedNote.Reload(); return; }
  if(selectedNote!=null) { if(!selectedNote.Flush()) return; var old=selectedNote; selectedNote=null; noteEditors.Remove(old); list.AttachInline(null,null); if(old.Parent!=null) old.Parent.Controls.Remove(old); old.Dispose(); }
  detail.ShowNote(n!=null&&!n.IsNote?n:null); detail.Visible=n==null||!n.IsNote;
  if(n!=null&&n.IsNote) { selectedNote=new RichNoteForm(Store,n,Icon,RefreshData); selectedNote.PreviewChanged=PreviewNote; selectedNote.DeleteCommitted=QueueRefresh; selectedNote.PinRequested=n2=>Pin(n2,false); selectedNote.FloatRequested=n2=>OpenNote(n2,true); selectedNote.AutoScaleMode=AutoScaleMode.None; selectedNote.TopLevel=false; selectedNote.FormBorderStyle=FormBorderStyle.None; selectedNote.MinimumSize=Size.Empty; selectedNote.Padding=new Padding(16,12,16,10); selectedNote.Dock=DockStyle.Fill; selectedNote.CommitRequested=()=>CloseNotes(); noteEditors.Add(selectedNote); rightColumn.Controls.Add(selectedNote); selectedNote.Show(); selectedNote.BringToFront(); selectedNote.FocusEnd(); rightColumn.Visible=listDivider.Visible=true; }
 }
 // 3.0: after a deletion an Undo bar stays visible for about 10 seconds; Ctrl+Z keeps working for 5 minutes.
 void UpdateUndo(){if(undoDeleteButton==null)return;var last=Store.Data.DeletedUndo.Count>0?Store.Data.DeletedUndo[Store.Data.DeletedUndo.Count-1]:null;bool show=last!=null&&last.At>undoConsumed&&DateTime.UtcNow-last.At<TimeSpan.FromSeconds(10)&&DeleteJournal.Available(Store);if(show){int count=last.Notes.Count(n=>!Store.Data.Notes.Any(x=>x.Id==n.Id));undoDeleteButton.Text=DataText.T("Đã xoá "+count+" mục  ·  Hoàn tác (Ctrl+Z)","Deleted "+count+" item(s)  ·  Undo (Ctrl+Z)");}undoDeleteButton.Visible=show;}
 DateTime undoConsumed=DateTime.MinValue;
 public void UndoLastDelete(){if(!FlushEditors())return;undoConsumed=DateTime.UtcNow;var restored=DeleteJournal.Restore(Store,DateTime.UtcNow);UpdateUndo();if(restored.Count==0)return;search.Clear();currentGroup="";Navigate(restored[0].IsNote?3:0);Select(restored[0]);}
 protected override bool ProcessCmdKey(ref Message message,Keys keys){if(keys==(Keys.Control|Keys.Z)&&DeleteJournal.Available(Store)){var input=FocusedText(this);if(input==null||!input.CanUndo){UndoLastDelete();return true;}}return base.ProcessCmdKey(ref message,keys);}
 static TextBoxBase FocusedText(Control parent){foreach(Control child in parent.Controls)if(child.ContainsFocus){var input=child as TextBoxBase;if(input!=null)return input;var inner=FocusedText(child);if(inner!=null)return inner;}return null;}
 bool FlushEditors() { if(IsDisposed||!detail.Flush()) return false; foreach(var f in floating.Values.ToArray()) if(!f.Flush()) return false; foreach(var f in noteEditors.ToArray()) if(!f.Flush()) return false; return true; }
 protected override void Dispose(bool disposing) { if(disposing) { Application.RemoveMessageFilter(this); ThemeEngine.Changed-=ThemeChanged; if(sync!=null) sync.Dispose(); } base.Dispose(disposing); }
 public void InstallPendingUpdate() { if(!Updates.Ready||!FlushEditors()) return; if(Updates.StartInstall(true)) { exiting=true; Close(); } }
 public void ExitApp() { if(!FlushEditors()) return; foreach(var f in floating.Values.ToArray()) if(!f.Flush()) return; list.FinishAll(); if(Store.Data.Settings.AutoUpdates&&Updates.Ready) Updates.StartInstall(false); exiting=true; Close(); }
 protected override void SetVisibleCore(bool value) { if(background&&!IsHandleCreated) { CreateHandle(); value=false; background=false; if(!testMode) ChangeHotkey(Store.Data.Settings.HotModifiers,Store.Data.Settings.HotKey); } base.SetVisibleCore(value); }
}
}

