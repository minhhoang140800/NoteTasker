using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly:AssemblyTitle("NoteTasker")]
[assembly:AssemblyProduct("NoteTasker")]
[assembly:AssemblyDescription("Ghi nhanh, l?ch âm duong và nh?c vi?c trên Windows")]
[assembly:AssemblyVersion("3.1.1.0")]
[assembly:AssemblyFileVersion("3.1.1.0")]

namespace NoteTasker {
static class Program {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string text);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 public static readonly int WakeMessage=RegisterWindowMessage("NoteTasker.Wake.1");
 static string ErrorDetails(Exception error) { return error.GetType().Name+" stack="+new StackTrace(error,false).ToString().Replace("\r","").Replace("\n"," | "); }
 [STAThread] static void Main(string[] args) {
  SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if SELFTEST
  if(args.Length>0&&args[0]=="--self-test") { Tests.Run(args.Length>1?args[1]:"test-results.txt"); return; }
  if(args.Length>0&&args[0]=="--render-preview") { Tests.Render(args[1]); return; }
  if(args.Length>0&&args[0]=="--benchmark") { Tests.Benchmark(args[1]); return; }
  if(args.Length>0&&args[0]=="--benchmark-sync") { SyncTests.Benchmark(args[1]); return; }
#endif
  bool first; using(var mutex=new Mutex(true,"Local\\NoteTasker.Personal.1",out first)) {
   if(!first) { PostMessage((IntPtr)0xffff,WakeMessage,IntPtr.Zero,IntPtr.Zero); return; }
   string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data");
   Store store=null;
   try {
    store=new Store(root); store.Load(); L.Language=store.Data.Settings.Language; store.Log("app.started version="+AppUpdates.Current);
    var st=store;
    Application.ThreadException+=(s,e)=> { st.Log("error.ui type="+ErrorDetails(e.Exception)); MessageBox.Show("Thao tác chua hoàn t?t. N?i dung l?i k? thu?t dã du?c ghi log; hãy ki?m tra d? li?u tru?c khi th? l?i.","NoteTasker"); };
    AppDomain.CurrentDomain.UnhandledException+=(s,e)=>{ var fatal=e.ExceptionObject as Exception; st.Log("error.fatal type="+(fatal!=null?ErrorDetails(fatal):e.ExceptionObject.GetType().Name)); };
    Application.Run(new MainForm(store,args.Contains("--background"),false)); store.Log("app.stopped");
   } catch(Exception ex) { if(store!=null) store.Log("error.startup type="+ErrorDetails(ex)); MessageBox.Show("Không m? du?c NoteTasker: "+ex.Message,"NoteTasker",MessageBoxButtons.OK,MessageBoxIcon.Error); }
  }
 }
}
#if SELFTEST
static class Tests {
 static int count; static System.Text.StringBuilder report=new System.Text.StringBuilder();
 static void Check(bool ok,string name) { if(!ok) throw new Exception("FAIL: "+name); count++; report.AppendLine("PASS "+name); }
 public static void Run(string output) {
  try {
   var p=new Preferences(); DateTime now=new DateTime(2026,10,15,14,0,0);
   Check(TextRules.Parse("ABC 20h 20/10",p,now).Due==new DateTime(2026,10,20,20,0,0),"Vietnamese time and explicit date");
   Check(TextRules.Parse("ABC 8pm",p,now).Due==new DateTime(2026,10,15,20,0,0),"8pm is 20:00 today");
   Check(TextRules.Parse("ABC 8h30",p,now).Due==new DateTime(2026,10,16,8,30,0),"8h30 is next morning");
   Check(TextRules.Parse("ABC 20h30",p,now).Due==new DateTime(2026,10,15,20,30,0),"20h30 is 20:30");
   Check(TextRules.Parse("ABC 12am",p,now).Due.Hour==0,"12am is midnight");
   Check(TextRules.Parse("ABC 12pm",p,now).Due.Hour==12,"12pm is noon");
   Check(TextRules.Parse("ABC",p,now).Due==new DateTime(2026,10,16,9,0,0),"Default hour uses next future occurrence");
   Check(TextRules.Parse("ABC 20h 1/1",p,now).Due.Year==2027,"Date without year rolls into future");
   Check(TextRules.Parse("ABC 29/2",p,now).Due==new DateTime(2028,2,29,9,0,0),"Leap day without year");
   Check(TextRules.Parse("ABC 20h 20/10",p,now).Title=="ABC","Removes recognized date from simple title");
   Check(TextRules.Parse("ABC 17h everyday",p,now).Repeat=="daily","everyday recurrence");
   Check(TextRules.Create("Mua 2 h?p s?a",p,now).IsNote,"3.0: '2 h?p' is not a time");
   Check(TextRules.Create("Nghe nh?c thu giãn",p,now).IsNote,"3.0: 'nh?c' is not the remind keyword");
   Check(!TextRules.Create("nh?c g?i m?",p,now).IsNote&&!TextRules.Create("nhac goi me",p,now).IsNote,"3.0: 'nh?c' and unaccented 'nhac' still create a task");
   Check(TextRules.Create("Nâng c?p RAM laptop",p,now).IsNote,"3.0: 'RAM' is not r?m");
   Check(!TextRules.Create("Cúng r?m",p,now).IsNote&&TextRules.Create("Cúng r?m",p,now).Repeat=="none"&&TextRules.Create("Cúng r?m",p,now).LunarDay==15,"3.0: 'r?m' with diacritics is lunar day 15");
   Check(TextRules.Create("Mua 1/2 kg th?t",p,now).IsNote&&TextRules.Create("Gi?m 3/4 %",p,now).IsNote,"3.0: fractions before units are not dates");
   Check(TextRules.Create("H?p 20/10",p,now).Due.Day==20,"3.0: plain d/m is still a date");
   Check(TextRules.Parse("H?p 9 gi? 30",p,now).Due==new DateTime(2026,10,16,9,30,0)&&TextRules.Parse("H?p 9:30",p,now).Due.Minute==30,"3.0: '9 gi? 30' and '9:30' are times");
   Check(TextRules.Parse("Mua 2 h?p s?a",p,now).Due==new DateTime(2026,10,16,9,0,0),"3.0: forced task without time uses the default hour");
   Check(!TextRules.Create("Mua s?a",p,now,true).IsNote&&TextRules.Create("Mua s?a",p,now,true).Title=="Mua s?a","3.0: Task tab always creates a task");
   Check(TextRules.Create("Tôi mong mu?n",p,now).IsNote,"3.0: 'mong' without a day number is not lunar");
   Check(TextRules.Parse("ABC 17h every week",p,now).Repeat=="weekly","every week recurrence");
   Check(TextRules.Parse("ABC 17h m?i ngày",p,now).Repeat=="daily","Vietnamese recurrence");
   var a=TextRules.Parse("Nh?c tru?c r?m 1 ngày, lúc 17h, l?p m?i tháng âm",p,now);
   Check(a.Repeat=="lunar-month"&&a.Due.Hour==17&&Lunar.FromSolar(a.Due)[0]==14,"Full moon minus one day at 17h");
   var b=TextRules.Parse("Nh?c tru?c mùng 1 m?t ngày, 17h, m?i tháng âm",p,now);
   Check(b.Repeat=="lunar-month"&&b.Due.Hour==17&&Lunar.FromSolar(b.Due.AddDays(1))[0]==1,"New lunar month minus one day at 17h");
   int[] tet=Lunar.FromSolar(new DateTime(2026,2,17)); Check(tet[0]==1&&tet[1]==1&&tet[2]==2026,"Tet 2026 reference date");
   int[] mid=Lunar.FromSolar(new DateTime(2026,9,25)); Check(mid[0]==15&&mid[1]==8,"Mid Autumn 2026 reference date");
   // UTC+7 differs from Chinese calendar on this date.
   int[] vn=Lunar.FromSolar(new DateTime(2007,2,17)); Check(vn[0]==1&&vn[1]==1,"Vietnamese timezone difference, Tet 2007");
   int prev=0; for(DateTime d=new DateTime(2025,1,1);d<new DateTime(2028,1,1);d=d.AddDays(1)) { int day=Lunar.FromSolar(d)[0]; if(day<1||day>30||(prev>0&&day!=1&&day!=prev+1)) throw new Exception("Lunar day continuity"); prev=day; } Check(true,"1095 days of lunar continuity");
   var weekly=TextRules.Parse("ABC 17h every week",p,now); var db=new Database(); db.Notes.Add(weekly); DateTime first=weekly.Due; Schedule.Complete(db,weekly,first); Check(db.Notes.Count==2&&db.Notes.Count(n=>n.Done)==1&&weekly.Due==first.AddDays(7),"Recurring completion preserves occurrence history");
   Schedule.Complete(db,weekly,weekly.Due.AddDays(20)); Check(weekly.Due>first.AddDays(27),"Late completion skips elapsed recurrence without drift");
   var monthly=new Note { Due=new DateTime(2026,1,31,9,0,0),Anchor=new DateTime(2026,1,31,9,0,0),Repeat="monthly" }; monthly.Due=Schedule.Next(monthly,monthly.Due); Check(monthly.Due.Day==28,"Month end clamps February"); monthly.Due=Schedule.Next(monthly,monthly.Due); Check(monthly.Due.Day==31,"Month end restores March anchor");
   Check(Schedule.Next(a,a.Due)>a.Due&&Lunar.FromSolar(Schedule.Next(a,a.Due))[0]==14,"Next full moon reminder retains lunar rule");
   var occurrences=Schedule.Occurrences(TextRules.Parse("ABC 17h everyday",p,now),now.Date,now.Date.AddDays(31)); Check(occurrences.Count==31,"Calendar projects all future daily occurrences");
   bool invalid=false; try { TextRules.Parse("ABC 25h",p,now); } catch(FormatException) { invalid=true; } Check(invalid,"Invalid hour detected for fallback");
   string temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)),"test-data-"+Guid.NewGuid().ToString("N"));
   var store=new Store(temp); store.Data=db; weekly.Images.Add("test.png"); store.Save(); store.Data.Settings.Hour=17; store.Save(); var other=new Store(temp); other.Load(); Check(other.Data.Notes.Count==3&&other.Data.Settings.Hour==17&&other.Data.Notes[0].Images.Count==1,"Atomic persistence round trip with attachments and settings");
   File.WriteAllText(Path.Combine(temp,"notes.xml"),"invalid xml"); other.Load(); Check(other.Data.Settings.Hour==9,"Corrupt file recovers last good backup");
   for(int i=0;i<5000;i++) store.Log("test.event"); Check(new FileInfo(Path.Combine(temp,"app.log")).Length<270000,"Log is bounded");
   var reminderDb=new Database(); var daily=TextRules.Parse("ABC 17h everyday",p,now); reminderDb.Notes.Add(daily);
   DateTime dueBefore=daily.Due; var due=Schedule.CollectDue(reminderDb,daily.Due.AddSeconds(1),10); Check(due.Count==1&&due[0].Notified&&due[0].Repeat=="daily"&&daily.Due==dueBefore&&reminderDb.Notes.Count==1,"Notification keeps one recurring task and its current date");
   Check(Schedule.CollectDue(reminderDb,daily.Due.AddSeconds(2),10).Count==0,"Notification is not duplicated on next timer tick");
   Check(Schedule.CollectDue(reminderDb,daily.Due.AddMinutes(15).AddSeconds(1),10).Count==1,"One automatic missed reminder after fifteen minutes");
   var nextDay=Schedule.CollectDue(reminderDb,now.AddDays(1).Date.AddHours(18),10); Check(nextDay.Count==1&&nextDay[0]==daily&&daily.Due==dueBefore&&daily.ReminderAt==dueBefore.AddDays(1)&&reminderDb.Notes.Count==1,"3.0: unticked recurring task reminds again at the next occurrence without a second task");
   Check(Schedule.CollectDue(reminderDb,now.AddDays(1).Date.AddHours(18).AddSeconds(5),10).Count==0,"3.0: next occurrence reminder is not duplicated");
   due[0].SnoozeUntil=now.AddDays(2); Check(Schedule.CollectDue(reminderDb,now.AddDays(2),10).Contains(due[0]),"Snoozed reminder fires again");
   var uiStore=new Store(Path.Combine(temp,"ui"));
   using(var input=new Composer(uiStore)) {
    input.Input.Text="ABC 20h 20/10"; input.Submit(); Check(uiStore.Data.Notes.Count==1&&input.Input.Text=="","Quick entry saves immediately and clears input");
    using(var im=new Bitmap(40,40)) input.Attach(im); input.Submit(); Check(uiStore.Data.Notes.Count==2&&File.Exists(uiStore.ImagePath(uiStore.Data.Notes[1].Images[0])),"Image-only quick note persists PNG attachment");
    input.Input.Text="ABC 25h"; input.Submit(); Check(uiStore.Data.Notes.Last().Title=="ABC 25h"&&uiStore.Data.Notes.Count==3,"Unrecognized time still saves original note with default schedule");
   }
   using(var detail=new Detail(uiStore)) {
    var n=uiStore.Data.Notes[0]; detail.ShowNote(n); var controls=All(detail).ToArray();
    Check(!controls.Any(c=>c is DateTimePicker||c is ComboBox||c is NumericUpDown),"Detail has no native date picker, dropdown arrows or spin buttons");
    Check(controls.OfType<InputBox>().All(c=>c.BorderStyle==BorderStyle.None&&c.ScrollBars==ScrollBars.None),"Detail inputs borderless with no scrollbars");
    Check(controls.OfType<ScrollableControl>().All(c=>!c.AutoScroll),"Detail has no extra scrollable panels");
    var inputs=All(detail).OfType<InputBox>().ToArray(); n.Repeat="weekly"; n.Due=new DateTime(2026,10,19,17,0,0); n.Anchor=n.Due; DateTime kept=n.Due; inputs[1].Text="Update d?i soát m?i t6 9h, mang 2 h?p h? so"; Check(detail.Flush(),"Body edit flush succeeds");
    Check(n.Repeat=="weekly"&&n.Due==kept,"3.0: editing task body never changes its date, time or recurrence");
    inputs[0].Text="Update d?i soát m?i t7 8h30"; detail.Flush(); Check(n.Due==kept&&n.Repeat=="weekly","Editing headline preserves existing date time and recurrence");
    var saved=new Store(uiStore.Root); saved.Load(); Check(saved.Data.Notes[0].Title.Contains("t7")&&saved.Data.Notes[0].Due==n.Due,"Autosave persists changed content and schedule together");
    DateTime manual=new DateTime(2027,1,21,18,15,0); var schedule=n.Copy(); schedule.Due=manual; schedule.ReminderMinutes=10; detail.ApplySchedule(schedule); Check(n.Due==manual&&n.ReminderMinutes==10,"Popup schedule persists exact date and reminder offset");
    Check(!controls.Any(c=>c.Text=="Luu thay d?i"||c.Text=="Hoàn thành"||c.Text=="Dán ?nh"||c.Text=="B? ?nh"||c.Text=="?nh dính kèm"||c.Text=="Th?i gian thông báo"),"Redundant controls and reminder heading removed");
    var trash=controls.OfType<Button>().First(c=>c.Text=="Xóa task"); Check(trash.Parent.Dock==DockStyle.Bottom,"Delete button stays docked to bottom");
    inputs[1].Text="N?i dung 25h"; detail.Flush(); Check(n.Body=="N?i dung 25h"&&n.Due==manual,"Incomplete time edit saves text and preserves last valid date");
    inputs[1].Text="Hoàn thi?n báo cáo"; detail.Flush(); Check(n.Body=="Hoàn thi?n báo cáo"&&n.Title.Contains("t7")&&n.Due==manual,"Plain text edit preserves manually assigned schedule");
    Check(All(detail).OfType<OptionButton>().First().Text==UiDate.Exact(n.Due,DateTime.Today),"Detail displays clickable exact weekday date and time");
   }
   Check(UiDate.Exact(new DateTime(2026,10,19,16,30,0),now.Date)=="T2 - 19/10, 16h30","Requested date format matches T2 - 19/10, 16h30");
   Check(UiDate.Group(now.AddDays(1),now)=="Ngày mai"&&UiDate.Group(now.AddDays(2),now)=="Ngày kia","Tomorrow and day after group labels");
   Check(UiDate.Group(now.AddDays(-1),now)=="Hôm qua"&&UiDate.Group(now.AddDays(-2),now)=="Hôm kia","Yesterday and day before group labels");
   Check(UiDate.Group(new DateTime(2026,10,19),now)=="T2"&&UiDate.Group(new DateTime(2026,10,10),now)=="10/10","Upcoming weekday and older missed date labels");
   Check(UiDate.ColorFor(new Note { Due=now.AddMinutes(-1) },now)==Theme.Red&&UiDate.ColorFor(new Note { Due=now.AddDays(1) },now)==Theme.Blue,"Overdue dates red and upcoming dates blue");
   Check(UiDate.ColorFor(new Note { Done=true,Due=now.AddDays(-1) },now)==Theme.Muted,"Completed dates are muted instead of overdue red");
   using(var list=new TaskList()) { list.Today=now.Date; list.RefreshItems(new System.Collections.Generic.List<Note>{ new Note { Due=now.AddDays(-1) },new Note { Due=now.AddDays(1) },new Note { Due=now.AddDays(1) },new Note { Due=now.AddDays(2) } }); Check(list.Groups.SequenceEqual(new string[]{"Hôm qua","Ngày mai","Ngày kia"}),"Task list creates one header per date"); }
   using(var list=new TaskList { Width=500,Height=300 }) { var n=new Note { Due=now }; list.RefreshItems(new System.Collections.Generic.List<Note>{n}); int opens=0; list.EditDate=x=>opens++; var mouse=typeof(TaskList).GetMethod("OnMouseDown",BindingFlags.NonPublic|BindingFlags.Instance); mouse.Invoke(list,new object[]{new MouseEventArgs(MouseButtons.Left,1,90,47,0)}); Check(opens==0,"Clicking task title selects without opening date picker"); var dateRect=list.DateBounds(n); mouse.Invoke(list,new object[]{new MouseEventArgs(MouseButtons.Left,1,dateRect.X+8,dateRect.Y+8,0)}); Check(opens==1,"Clicking task date opens custom schedule editor "+dateRect+" actual="+list.DateBounds(n)+" keys="+Control.ModifierKeys+" opens="+opens); }
   DateTime parsedDate; int parsedHour,parsedMinute;
   Check(UiDate.TryDate("29/2",2028,out parsedDate)&&parsedDate==new DateTime(2028,2,29),"Custom date entry handles leap year");
   Check(!UiDate.TryDate("31/2/2026",2026,out parsedDate),"Custom date entry rejects invalid dates");
   Check(UiDate.TryTime("8pm",out parsedHour,out parsedMinute)&&parsedHour==20&&parsedMinute==0,"Custom time entry supports am pm");
   Check(UiDate.TryTime("20h30",out parsedHour,out parsedMinute)&&parsedHour==20&&parsedMinute==30&&!UiDate.TryTime("25:99",out parsedHour,out parsedMinute),"Custom time entry supports h notation and validates range");
   var original=TextRules.Parse("Update m?i th? 2 16h30",p,now); DateTime originalDue=original.Due;
   using(var popup=new SchedulePopup(original,p)) { Check(!All(popup).Any(c=>c is DateTimePicker||c is ComboBox),"Schedule popup uses custom calendar and borderless fields"); Check(!All(popup).Any(c=>c.Text=="Ð?t theo l?ch âm"),"Lunar rule UI hidden by default"); var fields=All(popup).OfType<InputBox>().ToArray(); fields[0].Text="21/10/2026"; fields[1].Text="8pm"; popup.Result.ReminderMinutes=30; popup.Result.Repeat="daily"; Check(popup.Apply(),"Custom schedule popup accepts valid input"); Check(popup.Result.Due==new DateTime(2026,10,21,20,0,0)&&popup.Result.ReminderMinutes==30&&popup.Result.Repeat=="daily","Popup commits date time reminder and recurrence together"); Check(original.Due==originalDue&&original.ReminderMinutes==0,"Popup edits a copy until applied to task"); }
   using(var popup=new SchedulePopup(original,p)) { var fields=All(popup).OfType<InputBox>().ToArray(); fields[0].Text="31/2/2026"; Check(!popup.Apply()&&original.Due==originalDue,"Invalid custom date cannot mutate task"); }
   var lunarPreferences=new Preferences { LunarUI=true }; using(var popup=new SchedulePopup(a,lunarPreferences)) Check(All(popup).Any(c=>c.Text=="Ð?t theo l?ch âm"),"Lunar toggle exposes custom lunar rule entry");
   using(var month=new MonthView { Width=926,Height=552,Month=now }) { for(int i=0;i<42;i++) { Check(!month.SolarBounds(i).IntersectsWith(month.LunarBounds(i))&&month.Cell(i).Contains(month.SolarBounds(i))&&month.Cell(i).Contains(month.LunarBounds(i)),"Solar lunar corner bounds cell "+i); } month.Width=376; Check(!month.SolarBounds(0).IntersectsWith(month.LunarBounds(0)),"Solar lunar corners stay separate in narrow calendar"); }
   var reminderOffsetDb=new Database(); var early=new Note { Due=now.AddHours(1),Anchor=now.AddHours(1),ReminderMinutes=30 }; reminderOffsetDb.Notes.Add(early);
   Check(Schedule.CollectDue(reminderOffsetDb,now.AddMinutes(29),10).Count==0&&Schedule.CollectDue(reminderOffsetDb,now.AddMinutes(30),10).Count==1,"Reminder offset fires at selected time before deadline");
   early.SnoozeUntil=now.AddMinutes(40); Check(Schedule.CollectDue(reminderOffsetDb,now.AddMinutes(39),10).Count==0&&Schedule.CollectDue(reminderOffsetDb,now.AddMinutes(40),10).Count==1,"Snooze works before original task deadline");
   Check(TextRules.Edit(early,"Task m?i th? 2 17h",p,now).ReminderMinutes==30,"Editing task text preserves custom reminder offset");

   for(int day=2;day<=7;day++) { var n=TextRules.Parse("Vi?c t"+day+" 17h",p,now); Check((int)n.Due.DayOfWeek==day-1&&n.Due>now,"Short weekday t"+day); }
   Check(TextRules.Parse("Vi?c CN 17h",p,now).Due==new DateTime(2026,10,18,17,0,0),"CN maps to Sunday");
   Check(TextRules.Parse("Vi?c th? 2 hàng tu?n",p,now).Due==new DateTime(2026,10,19,9,0,0),"Full weekday with weekly recurrence uses upcoming Monday");
   foreach(string text in new string[]{"Vi?c m?i th? 2","Vi?c m?i t2","Vi?c th? 2 hàng tu?n","Vi?c m?i th? hai","Vi?c m?i CN"}) Check(TextRules.Parse(text,p,now).Repeat=="weekly","Weekly grammar: "+text);
   Check(TextRules.Parse("Vi?c t2 8h",p,new DateTime(2026,10,19,7,0,0)).Due==new DateTime(2026,10,19,8,0,0),"Same weekday before time uses today");
   Check(TextRules.Parse("Vi?c t2 8h",p,new DateTime(2026,10,19,9,0,0)).Due==new DateTime(2026,10,26,8,0,0),"Same weekday after time uses following week");
   Check(TextRules.Parse("Vi?c th? b?y 20h",p,now).Due.DayOfWeek==DayOfWeek.Saturday,"Vietnamese spelled weekday");
   using(var tasks=new TaskList()) { var n=new Note(); int called=0; tasks.BeginFade(n,()=>called++); tasks.BeginFade(n,()=>called++); Check(tasks.IsFading(n)&&called==0,"Completion waits for fade and ignores repeated ticks"); tasks.FinishAll(); Check(!tasks.IsFading(n)&&called==1,"Fade completes once before next task is created"); }
   using(var tasks=new TaskList()) {
    var n=TextRules.Parse("Vi?c m?i th? 2 17h",p,now); var fadeDb=new Database(); fadeDb.Notes.Add(n); DateTime firstDue=n.Due; long completedMs=0; var watch=Stopwatch.StartNew();
    tasks.BeginFade(n,()=> { completedMs=watch.ElapsedMilliseconds; Schedule.Complete(fadeDb,n,firstDue); });
    Check(n.Due==firstDue&&fadeDb.Notes.Count==1,"Next recurring task absent before fade finishes");
    using(var stop=new System.Windows.Forms.Timer { Interval=750 }) { stop.Tick+=(s,e)=> { stop.Stop(); Application.ExitThread(); }; stop.Start(); Application.Run(); }
    Check(completedMs>=400&&completedMs<750&&n.Due==firstDue.AddDays(7)&&fadeDb.Notes.Count==2&&fadeDb.Notes.Count(x=>x.Done)==1,"Real message loop completes fade then advances weekly task once");
   }
   Check(Assembly.GetExecutingAssembly().GetManifestResourceNames().OrderBy(x=>x).SequenceEqual(new[]{"NoteTasker.AppIcon","NoteTasker.Sound.Complete","NoteTasker.Sound.Pop","NoteTasker.UpdateScript"}),"Icon, WAV sounds and verified update helper are embedded without external runtime dependencies");
   var globalStore=new Store(Path.Combine(temp,"global-search")); globalStore.Data.Notes.Add(new Note { Title="Ð?i soát dang làm",Due=now.AddDays(1) }); globalStore.Data.Notes.Add(new Note { Title="Ð?i soát xong",Done=true,Due=now,CompletedAt=now }); globalStore.Data.Notes.Add(new Note { Title="Vi?c khác",Due=now });
   using(var form=new MainForm(globalStore,false,true)) {
    var input=All(form).OfType<InputBox>().First(c=>c.Hint=="Tìm ki?m"); var list=All(form).OfType<TaskList>().First(); var sidebar=All(form).OfType<Sidebar>().First();
    Check(input.Parent.Parent==sidebar&&input.Parent.Top==91,"Search field sits in sidebar in clean sidebar");
    Check(object.ReferenceEquals(sidebar.AppIcon,form.Icon),"Sidebar and window title use the same application icon");
    input.Text="doi soat"; Check(list.Notes.Count==2&&list.Notes.Any(n=>n.Done)&&list.Notes.Any(n=>!n.Done),"Global search includes completed and unfinished tasks without accents");
    form.Navigate(2); Check(list.Notes.Count==2,"Global search remains global in Completed view"); form.Navigate(1); Check(list.Notes.Count==2,"Global search remains global in Calendar view");
    input.Clear(); form.Navigate(0); Check(list.Notes.Count==2&&list.Notes.All(n=>!n.Done),"Clearing search restores regular task filtering");
    list.Width=500; var bounds=list.DateBounds(list.Notes[0]); Check(bounds.Right==list.Width-16&&bounds.Left>list.Width/2,"Time is aligned at the end of each task row");
   }
   UpdateTests.Run(Check,temp,now);
   SyncTests.Run(Check,temp,now);
   ModernTests.Run(Check,temp,now); RedesignTests.Run(Check,temp,now); V2Tests.Run(Check,temp,now); Release240Tests.Run(Check,temp); Release300Tests.Run(Check,temp);
   report.AppendLine("TOTAL "+count+" PASSED");
  } catch(Exception ex) { report.AppendLine(ex.ToString()); Environment.ExitCode=1; }
  File.WriteAllText(output,report.ToString(),System.Text.Encoding.UTF8);
 }
 static System.Collections.Generic.IEnumerable<Control> All(Control c) { foreach(Control child in c.Controls) { yield return child; foreach(Control nested in All(child)) yield return nested; } }
 public static void Benchmark(string dir) {
  Directory.CreateDirectory(dir); var store=new Store(Path.Combine(dir,"benchmark-data"));
  for(int i=0;i<1000;i++) { var n=new Note { Title="Note th? nghi?m "+i,Body="N?i dung ki?m tra t?i danh sách",Due=DateTime.Today.AddDays(1+i%90).AddHours(9),Anchor=DateTime.Today.AddDays(1+i%90).AddHours(9) }; if(i%4==0) n.Repeat="weekly"; store.Data.Notes.Add(n); }
  using(var form=new MainForm(store,true,false)) {
   var log=new System.Text.StringBuilder(); int phase=0; var pins=new System.Collections.Generic.List<RichNoteForm>(); Action<int> addPins=count=>{ while(pins.Count<count) { var n=new Note { IsNote=true,Title="Ghi chú ghim "+pins.Count,Body="N?i dung ki?m tra c?a s? ghim" }; store.Data.Notes.Add(n); var f=new RichNoteForm(store,n,form.Icon,()=>{}); IntPtr h=f.Handle; VirtualVisible(f); LayoutAll(f); using(var b=new Bitmap(f.Width,f.Height)) f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height)); pins.Add(f); } }; var timer=new System.Windows.Forms.Timer { Interval=2000 };
   timer.Tick+=(s,e)=>{
    if(phase==0) { VirtualVisible(form); LayoutAll(form); form.Navigate(0); form.Select(store.Data.Notes[0]); LayoutAll(form); PaintBenchmark(form); }
    if(phase==1) { Sample(log,"List and detail, 1000 tasks"); form.Navigate(1); LayoutAll(form); PaintBenchmark(form); }
    if(phase==2) { Sample(log,"Calendar, 1000 tasks"); form.Navigate(2); LayoutAll(form); PaintBenchmark(form); }
    if(phase==3) { Sample(log,"Completed, 1000 tasks"); using(var popup=new SchedulePopup(store.Data.Notes[0],store.Data.Settings)) { IntPtr h=popup.Handle; VirtualVisible(popup); LayoutAll(popup); using(var b=new Bitmap(popup.Width,popup.Height)) popup.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height)); Sample(log,"Custom schedule popup, 1000 tasks"); } form.Hide(); }
    if(phase==4) { Sample(log,"Background, 1000 tasks"); addPins(1); }
    if(phase==5) { Sample(log,"1 floating note, 1000 tasks"); addPins(5); }
    if(phase==6) { Sample(log,"5 floating notes, 1000 tasks"); addPins(10); }
    if(phase==7) { Sample(log,"10 floating notes, 1000 tasks"); foreach(var f in pins) f.Dispose(); File.WriteAllText(Path.Combine(dir,"benchmark.txt"),log.ToString()); timer.Stop(); form.ExitApp(); }
    phase++;
   };
   timer.Start(); Application.Run(form); timer.Dispose();
  }
 }
 public static MainForm BenchmarkWindow(Store store) { var form=new MainForm(store,false,true); IntPtr handle=form.Handle; VirtualVisible(form); LayoutAll(form); form.Navigate(0); PaintBenchmark(form); return form; }
 static void PaintBenchmark(MainForm f) { using(var b=new Bitmap(f.Width,f.Height)) f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height)); }
 static void Sample(System.Text.StringBuilder b,string stage) { GC.Collect(); GC.WaitForPendingFinalizers(); var p=Process.GetCurrentProcess(); p.Refresh(); b.AppendLine(stage+": WorkingSet="+(p.WorkingSet64/1048576.0).ToString("F1")+" MiB; Private="+(p.PrivateMemorySize64/1048576.0).ToString("F1")+" MiB; Threads="+p.Threads.Count+"; Handles="+p.HandleCount); }
 public static void Render(string dir) {
  Directory.CreateDirectory(dir); var store=new Store(Path.Combine(dir,"preview-data"));
  DateTime now=new DateTime(2026,10,15,14,0,0);
  foreach(string s in new[]{"G?i báo cáo 17h 15/10","Ð?c 20 trang sách 20h30 everyday","Nh?c tru?c r?m 1 ngày, lúc 17h, l?p m?i tháng âm","Update d?i soát m?i th? 2 16h30","Mua cà phê t7 8h30"}) store.Data.Notes.Add(TextRules.Parse(s,store.Data.Settings,now));
  var done=TextRules.Parse("Hoàn thi?n k? ho?ch tu?n",store.Data.Settings,now); done.Done=true; done.CompletedAt=now; store.Data.Notes.Add(done);
  using(var form=new MainForm(store,false,true)) {
   IntPtr handle=form.Handle; VirtualVisible(form); form.CreateControl(); LayoutAll(form); form.Navigate(0); form.Select(store.Data.Notes[0]); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-list.png"));
   form.Navigate(1); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-calendar.png"));
   form.Navigate(2); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-completed.png"));
   form.Navigate(0); var recurring=store.Data.Notes.First(n=>n.Repeat=="weekly"); form.Select(recurring); LayoutAll(form);
   using(var popup=new SchedulePopup(recurring,store.Data.Settings)) { IntPtr h=popup.Handle; VirtualVisible(popup); LayoutAll(popup); Draw(popup,Path.Combine(dir,"NoteTasker-date-popup.png")); }
   form.Complete(recurring); int frame=0;
   using(var frames=new System.Windows.Forms.Timer { Interval=210 }) { frames.Tick+=(s,e)=> { frame++; if(frame==1) Draw(form,Path.Combine(dir,"NoteTasker-fading.png")); if(frame==3) { LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-after-complete.png")); frames.Stop(); Application.ExitThread(); } }; frames.Start(); Application.Run(); }
   using(var settings=new SettingsForm(store,(m,k)=>true,()=>{})) { IntPtr h=settings.Handle; VirtualVisible(settings); LayoutAll(settings); Draw(settings,Path.Combine(dir,"NoteTasker-settings.png")); }
   using(var quick=new QuickForm(store,n=>{},form.Icon)) { IntPtr h=quick.Handle; VirtualVisible(quick); quick.Composer.Input.Text="Nh?c tru?c r?m 1 ngày, 17h, m?i tháng âm"; LayoutAll(quick); Draw(quick,Path.Combine(dir,"NoteTasker-quick.png")); }
   store.Data.Notes.Add(TextRules.Parse("Ð?i soát hôm qua 16h 14/10/2026",store.Data.Settings,now)); store.Data.Notes.Add(TextRules.Parse("G?i tài li?u 10h 16/10/2026",store.Data.Settings,now)); form.Navigate(0); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-grouped.png"));
   var globalSearch=All(form).OfType<InputBox>().First(c=>c.Hint=="Tìm ki?m"); globalSearch.Text="hoàn"; LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-search.png"));
   globalSearch.Clear();
   var plain=TextRules.Create("note: Ý tu?ng chuy?n v? quê",store.Data.Settings,now); plain.Body="Chu?n b? quà, d?t xe và ghi l?i nh?ng vi?c c?n nh?.\r\nNh?p dúp note d? m? c?a s? luôn n?i."; plain.Pinned=true; plain.Group="Ý tu?ng"; store.Data.NoteGroups.Add("Ý tu?ng"); store.Data.NoteGroups.Add("Cá nhân"); store.Data.Notes.Add(plain); var single=new Note { IsNote=true,Title="Ð?c l?i k? ho?ch",Body="Ð?c l?i k? ho?ch",Group="Cá nhân" }; store.Data.Notes.Add(single);
   form.Navigate(3); form.Select(plain); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-notes.png")); form.Select(single); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-note-singleline.png")); form.Select(plain);
    var draft=All(form).OfType<RichNoteForm>().First(f=>!f.Persisted); draft.ExpandDraft(true); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-note-compose.png")); draft.ExpandDraft(false);
   using(var floating=new RichNoteForm(store,plain,form.Icon,()=>{})) { IntPtr h=floating.Handle; VirtualVisible(floating); LayoutAll(floating); Draw(floating,Path.Combine(dir,"NoteTasker-floating-note.png")); }
   using(var reminder=form.BuildReminder(store.Data.Notes[0],true)) { IntPtr h=reminder.Handle; VirtualVisible(reminder); LayoutAll(reminder); Draw(reminder,Path.Combine(dir,"NoteTasker-reminder.png")); }
   store.Data.Settings.Language="en"; L.Language="en"; L.Apply(form); form.Navigate(0); form.Select(store.Data.Notes[0]); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-english.png"));
   using(var settings=new SettingsForm(store,(m,k)=>true,()=>{})) { IntPtr h=settings.Handle; VirtualVisible(settings); LayoutAll(settings); Draw(settings,Path.Combine(dir,"NoteTasker-settings-english.png")); }
   L.Language="vi";
   using(var engine=new SyncEngine(store,()=>true,()=>{},false)) using(var sync=new SyncForm(engine)) { IntPtr h=sync.Handle; VirtualVisible(sync); LayoutAll(sync); Draw(sync,Path.Combine(dir,"NoteTasker-sync.png")); }
   using(var import=new StickyImportForm(store,()=>{})) { IntPtr h=import.Handle; VirtualVisible(import); LayoutAll(import); Draw(import,Path.Combine(dir,"NoteTasker-import.png")); }
   var ordinal=TextRules.Create("Ð?i soát T2 th? 3 c?a tháng 16h30",store.Data.Settings,now); store.Data.Notes.Add(ordinal); L.Apply(form); form.Navigate(0); form.Select(ordinal); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-ordinal.png"));
   var longTask=TextRules.Parse("Mùng 1, nh?c tru?c mùng 1 m?t ngày vào 17h, m?i tháng âm, chu?n b? d? d?c và ki?m tra k? ho?ch v? quê",store.Data.Settings,now); store.Data.Notes.Add(longTask); form.Navigate(0); form.Select(longTask); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-long-task.png"));
   foreach(var size in new[]{new Size(760,500),new Size(900,600)}) { form.ClientSize=size; form.Navigate(0); form.Select(longTask); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-small-task-"+size.Width+".png")); var month=All(form).OfType<MonthView>().Single(); month.Month=new DateTime(2026,12,1); form.Navigate(1); LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-small-calendar-"+size.Width+".png")); }
   form.ClientSize=new Size(1160,740); form.Navigate(3); store.Data.Notes.Add(new Note { IsNote=true,Title="Ki?m tra NoteTasker",Body="Ki?m tra NoteTasker trên máy th? hai" }); store.Data.Notes.Add(TextRules.Parse("Ki?m tra NoteTasker 17h",store.Data.Settings,now)); form.RefreshData(); globalSearch.Text="NoteTasker"; LayoutAll(form); Draw(form,Path.Combine(dir,"NoteTasker-mixed-search.png")); globalSearch.Clear();
   using(var confirm=new ConfirmPopup("Xóa m?c này?")) { IntPtr confirmHandle=confirm.Handle; VirtualVisible(confirm); LayoutAll(confirm); Draw(confirm,Path.Combine(dir,"NoteTasker-delete-confirm.png")); }
   form.ClientSize=new Size(1160,740); store.Data.Settings.Language="vi"; L.Language="vi";
   foreach(string theme in ThemeEngine.Names) foreach(string mode in new[]{"light","dark"}) { store.Data.Settings.ThemeName=theme; store.Data.Settings.ColorMode=mode; ThemeEngine.Set(store.Data.Settings); form.Navigate(0); form.Select(longTask); LayoutAll(form); Draw(form,Path.Combine(dir,"2.0-"+theme+"-"+mode+".png")); }
   store.Data.Settings.ThemeName="lilac"; store.Data.Settings.ColorMode="light"; ThemeEngine.Set(store.Data.Settings); form.Navigate(4); LayoutAll(form); Draw(form,Path.Combine(dir,"2.0-settings.png")); form.RecordNotice(longTask,false); form.RecordNotice(recurring,false); form.Navigate(5); LayoutAll(form); Draw(form,Path.Combine(dir,"2.0-notifications.png"));
   form.ClientSize=new Size(760,500); form.Navigate(4); LayoutAll(form); Draw(form,Path.Combine(dir,"2.0-settings-small.png")); form.Navigate(3); form.Select(plain); LayoutAll(form); Draw(form,Path.Combine(dir,"2.0-notes-small.png"));
   GC.Collect(); GC.WaitForPendingFinalizers(); var proc=Process.GetCurrentProcess(); proc.Refresh();
   File.WriteAllText(Path.Combine(dir,"memory-preview.txt"),"Hidden render process: working set "+(proc.WorkingSet64/1048576.0).ToString("F1")+" MiB; private "+(proc.PrivateMemorySize64/1048576.0).ToString("F1")+" MiB. Includes rendering buffers and sample data.");
  }
 }
 static void LayoutAll(Control c) { c.CreateControl(); c.PerformLayout(); foreach(Control child in c.Controls) LayoutAll(child); }
 // Enable managed layout/painting while keeping the native top-level window hidden.
 static void VirtualVisible(Form f) { typeof(Control).GetMethod("SetState",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(f,new object[]{2,true}); }
 [StructLayout(LayoutKind.Sequential)] struct PrintRect { public int Left,Top,Right,Bottom; public PrintRect(int l,int t,int r,int b) { Left=l; Top=t; Right=r; Bottom=b; } }
 [StructLayout(LayoutKind.Sequential)] struct PrintRange { public IntPtr Hdc,Target; public PrintRect Area,Page; public int First,Last; }
 [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr PrintRich(IntPtr handle,int message,IntPtr draw,ref PrintRange range);
 [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr ClearRichPrint(IntPtr handle,int message,IntPtr w,IntPtr l);
 static void Draw(Form f,string p) { using(var b=new Bitmap(f.Width,f.Height)) {
  f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));
  // RichEdit does not paint its text through DrawToBitmap; use its print API for previews.
  using(var g=Graphics.FromImage(b)) foreach(var rich in All(f).OfType<RichTextBox>().Where(c=>c.Visible&&c.TextLength>0)) {
   var at=rich.PointToScreen(Point.Empty); float sx=1440f/g.DpiX,sy=1440f/g.DpiY; int x=at.X-f.Left,y=at.Y-f.Top; IntPtr hdc=g.GetHdc();
   try { var range=new PrintRange { Hdc=hdc,Target=hdc,Area=new PrintRect((int)(x*sx),(int)(y*sy),(int)((x+rich.ClientSize.Width)*sx),(int)((y+rich.ClientSize.Height)*sy)),Page=new PrintRect(0,0,(int)(b.Width*sx),(int)(b.Height*sy)),First=0,Last=-1 }; PrintRich(rich.Handle,0x439,(IntPtr)1,ref range); ClearRichPrint(rich.Handle,0x439,IntPtr.Zero,IntPtr.Zero); } finally { g.ReleaseHdc(hdc); }
  }
  b.Save(p,System.Drawing.Imaging.ImageFormat.Png);
 } }
}
#endif
}
