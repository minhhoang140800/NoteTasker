using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace NoteTasker {
public static class UiDate {
 public static string Weekday(DateTime d) { if(L.Language=="en") return d.ToString("ddd",System.Globalization.CultureInfo.GetCultureInfo("en-US")); return d.DayOfWeek==DayOfWeek.Sunday?"CN":"T"+((int)d.DayOfWeek+1); }
 public static string Row(Note n,DateTime today) { if(n.IsNote) return n.Pinned?L.T("Đã ghim"):""; int delta=(n.Due.Date-today.Date).Days; return delta==0?L.T("Hôm nay"):delta==1?L.T("Ngày mai"):delta==-1?L.T("Hôm qua"):Exact(n.Due,today); }
 public static string Exact(DateTime d,DateTime today) { return Weekday(d)+" - "+d.ToString(d.Year==today.Year?"dd/MM":"dd/MM/yyyy")+", "+d.Hour+"h"+d.Minute.ToString("00"); }
 public static string Group(DateTime d,DateTime today) { int days=(d.Date-today.Date).Days; if(days==0) return L.T("Hôm nay"); if(days==1) return L.T("Ngày mai"); if(days==2) return L.T("Ngày kia"); if(days==-1) return L.T("Hôm qua"); if(days==-2) return L.T("Hôm kia"); if(days>2&&days<7) return Weekday(d); return d.ToString(d.Year==today.Year?"dd/MM":"dd/MM/yyyy"); }
 public static Color ColorFor(Note n,DateTime now) { return n.IsNote?Theme.Muted:n.Done?Theme.Muted:n.Due<now?Theme.Red:Theme.Blue; }
 public static bool TryTime(string s,out int hour,out int minute) { hour=0; minute=0; var m=Regex.Match(s.Trim().ToLowerInvariant(),@"^(\d{1,2})(?:(?:h|:)(\d{1,2})?)?\s*(am|pm)?$"); if(!m.Success) return false; hour=int.Parse(m.Groups[1].Value); minute=m.Groups[2].Success?int.Parse(m.Groups[2].Value):0; string ap=m.Groups[3].Value; if(hour>23||minute>59||(ap!=""&&(hour<1||hour>12))) return false; if(ap!="") hour=hour%12+(ap=="pm"?12:0); return true; }
 public static bool TryDate(string s,int year,out DateTime date) { date=DateTime.MinValue; var m=Regex.Match(s.Trim(),@"^(\d{1,2})/(\d{1,2})(?:/(\d{2}|\d{4}))?$"); if(!m.Success) return false; if(m.Groups[3].Success) { year=int.Parse(m.Groups[3].Value); if(m.Groups[3].Length==2) year+=2000; } try { date=new DateTime(year,int.Parse(m.Groups[2].Value),int.Parse(m.Groups[1].Value)); return true; } catch { return false; } }
 public static void PutSchedule(Note target,Note source) { target.LastOccurrence=DateTime.MinValue; target.MonthWeekday=source.MonthWeekday; target.MonthOrdinal=source.MonthOrdinal; target.MonthWeekdays=new System.Collections.Generic.List<int>(source.MonthWeekdays); target.Due=source.Due; target.Anchor=source.Due; target.Repeat=source.Repeat; target.LunarDay=source.LunarDay; target.LunarMonth=source.LunarMonth; target.BeforeDays=source.BeforeDays; target.IncludeLeap=source.IncludeLeap; target.ReminderMinutes=source.ReminderMinutes; target.Notified=false; target.SnoozeUntil=DateTime.MinValue; }
}
// 3.0.1: menus follow the app look: rounded 10px card, theme border, roomy 34px rows, rounded hover in the theme tint.
public class FlatMenuRenderer:ToolStripProfessionalRenderer {
 const int Radius=10;
 public FlatMenuRenderer() { RoundedEdges=false; }
 protected override void Initialize(ToolStrip toolStrip) { base.Initialize(toolStrip); toolStrip.Padding=new Padding(6,6,6,6); toolStrip.BackColor=Theme.Surface; toolStrip.ForeColor=Theme.Ink; var drop=toolStrip as ToolStripDropDown; if(drop!=null) { drop.DropShadowEnabled=true; drop.Opened+=(s,e)=>Round(drop); drop.SizeChanged+=(s,e)=>Round(drop); } }
 static void Round(Control c) { if(c.Width<1||c.Height<1) return; using(var path=Theme.Rounded(new Rectangle(0,0,c.Width,c.Height),Radius)) { var old=c.Region; c.Region=new Region(path); if(old!=null) old.Dispose(); } }
 protected override void InitializeItem(ToolStripItem item) { base.InitializeItem(item); if(item is ToolStripMenuItem) item.Padding=new Padding(8,6,28,6); }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(Theme.Surface); }
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; using(var path=Theme.Rounded(new Rectangle(0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1),Radius)) using(var p=new Pen(Theme.Line)) g.DrawPath(p,path); }
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { if(e.Item.Selected&&e.Item.Enabled) { e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; Theme.FillRound(e.Graphics,Theme.Selected,new Rectangle(0,1,e.Item.Width-1,e.Item.Height-2),7); } }
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) { int y=e.Item.Height/2; using(var p=new Pen(Theme.Line)) e.Graphics.DrawLine(p,8,y,e.Item.Width-8,y); }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { var menuItem=e.Item as ToolStripMenuItem; bool on=menuItem!=null&&menuItem.Checked; e.TextColor=!e.Item.Enabled?Theme.Muted:e.Item.Selected||on?Theme.Blue:Theme.Ink; base.OnRenderItemText(e); if(on) TextRenderer.DrawText(e.Graphics,"✓",e.Item.Font,new Rectangle(e.Item.Width-28,0,22,e.Item.Height),Theme.Blue,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix); }
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor=Theme.Muted; base.OnRenderArrow(e); }
}
public class OptionButton:Control {
 public int HorizontalInset=12;
 public OptionButton() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); Height=38; BackColor=Theme.Field; ForeColor=Theme.Ink; Font=Theme.Normal; Cursor=Cursors.Hand; TabStop=true; }
 protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Parent==null?Theme.Surface:Parent.BackColor); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; Theme.FillRound(e.Graphics,BackColor,ClientRectangle,8); Theme.Text(e.Graphics,Text,Font,ForeColor,new Rectangle(HorizontalInset,0,Width-HorizontalInset*2,Height)); }
 protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
 protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter) { OnClick(EventArgs.Empty); e.Handled=true; } }
}
public class MiniCalendar:Control {
 public DateTime Month { get; set; } public DateTime Selected { get; set; } public Action<DateTime> Changed;
 public MiniCalendar() { Month=Selected=DateTime.Today; DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); Width=280; Height=250; BackColor=Theme.Surface; Cursor=Cursors.Hand; }
 public DateTime First { get { var d=new DateTime(Month.Year,Month.Month,1); return d.AddDays(-((int)d.DayOfWeek+6)%7); } }
 public void Choose(DateTime d) { Selected=d.Date; Month=d.Date; Invalidate(); }
 protected override void OnPaint(PaintEventArgs e) {
  base.OnPaint(e); var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
  Theme.Text(g,L.Month(Month),Theme.Bold,Theme.Ink,new Rectangle(4,0,Width-76,34));
  Theme.Text(g,"‹",Theme.Bold,Theme.Muted,new Rectangle(Width-66,0,30,34)); Theme.Text(g,"›",Theme.Bold,Theme.Muted,new Rectangle(Width-30,0,30,34));
  string[] names=L.Language=="en"?new string[]{"M","T","W","T","F","S","S"}:new string[]{"T2","T3","T4","T5","T6","T7","CN"};
  for(int i=0;i<7;i++) TextRenderer.DrawText(g,names[i],Theme.Small,new Rectangle(i*Width/7,35,Width/7,25),Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  for(int i=0;i<42;i++) { DateTime d=First.AddDays(i); int x=i%7*Width/7,y=61+i/7*31,w=Width/7; Rectangle circle=new Rectangle(x+(w-28)/2,y+1,28,28); if(d==Selected) using(var b=new SolidBrush(Theme.Blue)) g.FillEllipse(b,circle); else if(d==DateTime.Today) using(var b=new SolidBrush(Theme.Pale)) g.FillEllipse(b,circle);
   using(var b=new SolidBrush(d==Selected?Theme.Surface:d.Month!=Month.Month?Color.FromArgb(182,185,193):d==DateTime.Today?Theme.Blue:Theme.Ink)) using(var sf=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center }) g.DrawString(d.Day.ToString(),Theme.Normal,b,circle,sf);
  }
 }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Y<35) { if(e.X>Width-34) Month=Month.AddMonths(1); else if(e.X>Width-72) Month=Month.AddMonths(-1); Invalidate(); return; } if(e.Y<61||e.Y>=247) return; int col=Math.Min(6,e.X*7/Width),row=(e.Y-61)/31; Choose(First.AddDays(row*7+col)); if(Changed!=null) Changed(Selected); }
}
public class LunarRuleForm:Form {
 public Note Result; InputBox day,month,before; CheckBox leap; Label error; Action commit;
 public LunarRuleForm(Note n) {
  Text=L.T("Lịch âm"); FormBorderStyle=FormBorderStyle.FixedToolWindow; StartPosition=FormStartPosition.CenterParent; BackColor=Theme.Surface; ClientSize=new Size(290,286); Font=Theme.Normal;
  Result=n.Copy(); int[] current=Lunar.FromSolar(n.Due.AddDays(n.BeforeDays));
  day=Field(L.T("Ngày âm"),n.LunarDay>0?n.LunarDay:current[0],20); month=Field(L.T("Tháng (0 = mỗi tháng)"),n.LunarMonth,67); before=Field(L.T("Nhắc trước (ngày)"),n.BeforeDays,114);
  leap=new CheckBox { Text=L.T("Bao gồm tháng nhuận"),Checked=n.IncludeLeap,Left=16,Top=163,Width=260,Height=25 }; Controls.Add(leap);
  error=new Label { ForeColor=Theme.Red,Left=16,Top=192,Width=260,Height=27,Font=Theme.Small }; Controls.Add(error);
  commit=()=>{ int d,m,b; if(!int.TryParse(day.Text,out d)||d<1||d>30||!int.TryParse(month.Text,out m)||m<0||m>12||!int.TryParse(before.Text,out b)||b<0||b>29) { error.Text=L.T("Ngày 1–30, tháng 0–12, nhắc trước 0–29."); return; } Result.LunarDay=d; Result.LunarMonth=m; Result.BeforeDays=b; Result.IncludeLeap=leap.Checked; Result.Repeat=m==0?"lunar-month":"lunar-year"; DialogResult=DialogResult.OK; Close(); }; var ok=Theme.Button(L.T("Áp dụng"),()=>commit(),true); Deactivate+=(s,e)=>{ commit(); if(!IsDisposed&&DialogResult!=DialogResult.OK) Close(); }; ok.SetBounds(16,231,258,36); Controls.Add(ok); L.Apply(this);
 }
 InputBox Field(string label,int value,int top) { var l=new Label { Text=label,Left=16,Top=top+6,Width=176,Height=26,Font=Theme.Small }; Controls.Add(l); var p=new SoftPanel { Left=196,Top=top,Width=78,Height=34,Padding=new Padding(10,7,10,4),BackColor=Theme.Field }; var input=new InputBox { Text=value.ToString(),BorderStyle=BorderStyle.None,BackColor=Theme.Field,Dock=DockStyle.Fill,Font=Theme.Normal }; p.Controls.Add(input); Controls.Add(p); return input; }
}
public class SchedulePopup:Form,IMessageFilter {
 public Note Result; MiniCalendar calendar; InputBox date,time; OptionButton reminder,repeat; Label error; Preferences prefs; bool menuOpen,dismissing; Form lunarWindow;
 public SchedulePopup(Note note,Preferences p) {
  prefs=p; Result=note.Copy(); Font=Theme.Normal; BackColor=Theme.Surface; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; StartPosition=FormStartPosition.Manual; ClientSize=new Size(320,p.LunarUI?626:578); KeyPreview=true; Theme.ClipRound(this,14);
  Deactivate+=(s,e)=>{ if(IsHandleCreated) BeginInvoke((Action)(()=>{ if(!IsDisposed&&!ContainsFocus&&!menuOpen&&lunarWindow==null) Dismiss(); })); };
  FormClosed+=(s,e)=>{ Application.RemoveMessageFilter(this); if(lunarWindow!=null&&!lunarWindow.IsDisposed) lunarWindow.Close(); };
  KeyDown+=(s,e)=> { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; Close(); } };
  Controls.Add(new Label { Text=L.T("Ngày và giờ"),Font=new Font("Segoe UI",13,FontStyle.Bold),ForeColor=Theme.Ink,Left=20,Top=16,Width=275,Height=29 });
  string[] quick={L.T("Hôm nay"),L.T("Ngày mai"),L.T("+7 ngày")}; int[] offsets={0,1,7};
  for(int i=0;i<3;i++) { int offset=offsets[i]; var b=Theme.Button(quick[i],()=>Pick(DateTime.Today.AddDays(offset),true),false); b.SetBounds(20+i*94,55,88,32); Controls.Add(b); }
  calendar=new MiniCalendar { Left=20,Top=96 }; calendar.Choose(note.Due); calendar.Changed=d=>Pick(d,true); Controls.Add(calendar);
  date=Entry(note.Due.ToString("dd/MM/yyyy"),20,355,172); time=Entry(note.Due.ToString("HH:mm"),202,355,98);
  date.Leave+=(s,e)=> { DateTime d; if(UiDate.TryDate(date.Text,calendar.Selected.Year,out d)) Pick(d,d!=calendar.Selected); };
  reminder=new OptionButton { Left=20,Top=403,Width=280 }; reminder.Click+=(s,e)=>ReminderMenu(); Controls.Add(reminder);
  repeat=new OptionButton { Left=20,Top=449,Width=280 }; repeat.Click+=(s,e)=>RepeatMenu(); Controls.Add(repeat);
  if(p.LunarUI) { var lunar=new OptionButton { Left=20,Top=495,Width=280,Text=L.T("Đặt theo lịch âm") }; lunar.Click+=(s,e)=>OpenLunar(); Controls.Add(lunar); }
  int footer=p.LunarUI?549:501; error=new Label { Left=20,Top=footer,Width=280,Height=24,ForeColor=Theme.Red,Font=Theme.Small }; Controls.Add(error);
  var cancel=Theme.Button(L.T("Hủy"),()=>{ DialogResult=DialogResult.Cancel; Close(); },false); cancel.SetBounds(20,footer+28,92,36); Controls.Add(cancel);
  var apply=Theme.Button(L.T("Áp dụng"),()=>Apply(),true); apply.SetBounds(122,footer+28,178,36); Controls.Add(apply); L.Apply(this); RefreshLabels();
 }
 protected override CreateParams CreateParams { get { var p=base.CreateParams; p.ClassStyle|=0x20000; return p; } }
 InputBox Entry(string value,int left,int top,int width) { var shell=new SoftPanel { Left=left,Top=top,Width=width,Height=38,Padding=new Padding(12,9,12,6),BackColor=Theme.Field }; var input=new InputBox { Text=value,BorderStyle=BorderStyle.None,BackColor=Theme.Field,Dock=DockStyle.Fill,Font=Theme.Normal }; shell.Controls.Add(input); Controls.Add(shell); return input; }
 void Pick(DateTime d,bool solar) { calendar.Choose(d); date.Text=d.ToString("dd/MM/yyyy"); if(solar&&Result.Repeat.StartsWith("lunar")) Result.Repeat="none"; RefreshLabels(); }
 void RefreshLabels() { reminder.Text=L.T("Nhắc  ·  ")+(Result.ReminderMinutes==0?L.T("Đúng giờ"):Result.ReminderMinutes==1440?L.T("Trước 1 ngày"):L.T("Trước ")+Result.ReminderMinutes+L.T(" phút")); repeat.Text=L.T("Lặp lại  ·  ")+Schedule.Label(Result); }
 ContextMenuStrip MakeMenu() { return new ContextMenuStrip { Font=Theme.Normal,ShowImageMargin=false,Renderer=new FlatMenuRenderer(),BackColor=Theme.Surface }; }
 void ReminderMenu() { var menu=MakeMenu(); foreach(int value in new int[]{0,5,10,30,60,1440}) { int minutes=value; menu.Items.Add(minutes==0?L.T("Đúng giờ"):minutes==1440?L.T("Trước 1 ngày"):L.T("Trước ")+minutes+L.T(" phút"),null,(s,e)=> { Result.ReminderMinutes=minutes; RefreshLabels(); }); } menuOpen=true; MenuLifetime.Attach(menu,this); menu.Closed+=(s,e)=>{ menuOpen=false; if((e.CloseReason==ToolStripDropDownCloseReason.AppClicked||e.CloseReason==ToolStripDropDownCloseReason.AppFocusChange)&&IsHandleCreated) BeginInvoke((Action)(()=>{ if(!IsDisposed&&lunarWindow==null) Dismiss(); })); }; menu.Show(reminder,new Point(0,reminder.Height)); }
 void RepeatMenu() { var menu=MakeMenu(); string[] values={"none","daily","weekdays","weekly","monthly"}; string[] labels={L.T("Không lặp"),L.T("Mỗi ngày"),DataText.T("Mỗi T2–T6","Every weekday"),L.T("Mỗi tuần"),L.T("Mỗi tháng")}; for(int i=0;i<values.Length;i++) { string rule=values[i]; menu.Items.Add(labels[i],null,(s,e)=>{ Result.Repeat=rule; RefreshLabels(); }); } if(prefs.LunarUI) menu.Items.Add(L.T("Theo lịch âm…"),null,(s,e)=>OpenLunar()); menuOpen=true; MenuLifetime.Attach(menu,this); menu.Closed+=(s,e)=>{ menuOpen=false; if((e.CloseReason==ToolStripDropDownCloseReason.AppClicked||e.CloseReason==ToolStripDropDownCloseReason.AppFocusChange)&&IsHandleCreated) BeginInvoke((Action)(()=>{ if(!IsDisposed&&lunarWindow==null) Dismiss(); })); }; menu.Show(repeat,new Point(0,repeat.Height)); }
 void OpenLunar() {
  if(lunarWindow!=null) return;
  var lunar=new LunarRuleForm(Result); lunarWindow=lunar;
  lunar.FormClosed+=(s,e)=>{ lunarWindow=null; if(!IsDisposed&&lunar.DialogResult==DialogResult.OK) { Result=lunar.Result; int h,m; if(!UiDate.TryTime(time.Text,out h,out m)) { h=Result.Due.Hour; m=Result.Due.Minute; } Result.Due=Schedule.NextLunar(Result,DateTime.Now,h,m); Pick(Result.Due,false); } lunar.Dispose(); if(!IsDisposed&&Form.ActiveForm!=this) Dismiss(); };
  lunar.Show(this);
 }
 public bool PreFilterMessage(ref Message m) {
  if(dismissing||IsDisposed||!Visible||menuOpen||lunarWindow!=null) return false;
  if(m.Msg==0x201||m.Msg==0x204||m.Msg==0x207||m.Msg==0xa1||m.Msg==0xa4) if(!Bounds.Contains(Control.MousePosition)) Dismiss();
  return false;
 }
 void Dismiss() { if(dismissing||IsDisposed) return; dismissing=true; if(!Apply()) { DialogResult=DialogResult.Cancel; Close(); } }
 public bool Apply() { DateTime d; int h,m; if(!UiDate.TryDate(date.Text,calendar.Selected.Year,out d)) { error.Text=L.T("Ngày chưa hợp lệ. Ví dụ: 19/10/2026."); return false; } if(!UiDate.TryTime(time.Text,out h,out m)) { error.Text=L.T("Giờ chưa hợp lệ. Ví dụ: 16:30 hoặc 8pm."); return false; } if(d.Date!=calendar.Selected&&Result.Repeat.StartsWith("lunar")) Result.Repeat="none"; Result.Due=d.Date.AddHours(h).AddMinutes(m); if(Result.Repeat=="weekdays") Result.Due=Schedule.Workday(Result.Due); Result.Anchor=Result.Due; DialogResult=DialogResult.OK; Close(); return true; }
 public void ShowAt(Control owner,Point screenPoint) { Rectangle area=Screen.FromPoint(screenPoint).WorkingArea; Location=new Point(Math.Max(area.Left+8,Math.Min(screenPoint.X,area.Right-Width-8)),Math.Max(area.Top+8,Math.Min(screenPoint.Y,area.Bottom-Height-8))); Application.AddMessageFilter(this); Show(owner.FindForm()); }
}
}
