using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;
namespace NoteTasker {
static class UpdateTests {
 static IEnumerable<Control> All(Control c) { foreach(Control x in c.Controls) { yield return x; foreach(var y in All(x)) yield return y; } }
 static void Event(Control c,string name,EventArgs e) { typeof(Control).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,new object[]{e}); }
 public static void Run(Action<bool,string> check,string temp,DateTime now) {
  var prefs=new Preferences();
  foreach(var raw in new[]{"Mùng 1, mỗi mùng 1 âm lịch hàng tháng, báo trước 1 ngày vào 17h","Mùng 1 mỗi tháng âm, trước 1 ngày, 17h","Mồng 1 mỗi tháng âm, trước một ngày, 5pm"}) {
   var n=TextRules.Create(raw,prefs,now); check(!n.IsNote&&n.Due.Hour==17&&n.BeforeDays==1&&n.Repeat=="lunar-month"&&Lunar.FromSolar(n.Due.AddDays(1))[0]==1,"Mung 1 regression, not 1AM: "+raw);
   check(Schedule.Next(n,n.Due)>n.Due&&Lunar.FromSolar(Schedule.Next(n,n.Due).AddDays(1))[0]==1,"Lunar next occurrence uses actual last day, no fixed 30-day jump");
  }
  check(TextRules.Parse("Call 1 am",prefs,now).Due.Hour==1&&TextRules.Parse("Call 1 am",prefs,now).LunarDay==0,"English 1 am remains a time, not a lunar day");
  var full=TextRules.Create("Rằm mỗi tháng âm 17h, trước 1 ngày",prefs,now); check(full.Due.Hour==17&&Lunar.FromSolar(full.Due)[0]==14,"Full moon reminder keyword order");
  var visit=TextRules.Create("Về quê 14/11 âm lịch",prefs,now); var lunar=Lunar.FromSolar(visit.Due); check(!visit.IsNote&&visit.Repeat=="none"&&lunar[0]==14&&lunar[1]==11&&visit.Due.Hour==9,"Lunar dated visit is one-time by default");
  check(TextRules.Create("Về quê 14/11 AL",prefs,now).Due==visit.Due,"AL lunar abbreviation");
  check(TextRules.Create("Về quê 14/11 âm lịch mỗi năm 17h",prefs,now).Repeat=="lunar-year","Explicit yearly lunar recurrence");
  check(TextRules.Create("T2 mỗi tuần 16h30",prefs,now).Repeat=="weekly","Weekday followed by repeat");
  foreach(string input in new[]{"Ngày T2 đầu tiên mỗi tháng 9h","thứ Hai đầu tháng 9h"}) {
   var n=TextRules.Create(input,prefs,now); check(n.Repeat=="nth-weekday"&&n.Due==new DateTime(2026,11,2,9,0,0)&&n.MonthWeekday==1,"First Monday parser: "+input);
   check(Schedule.Next(n,n.Due)==new DateTime(2026,12,7,9,0,0),"First Monday next month recomputed, not plus four weeks");
   var end=new DateTime(2028,1,1); var dates=Schedule.Occurrences(n,n.Due,end); check(dates.All(d=>d.Day<=7&&d.DayOfWeek==DayOfWeek.Monday)&&dates.Count==14,"First-weekday calendar projection over year boundary");
  }
  foreach(string input in new[]{"Ý tưởng cho chuyến về quê","Địa chỉ số 20 đường Nguyễn Trãi","note: Ghi lại lịch hẹn 20/10 lúc 17h"}) check(TextRules.Create(input,prefs,now).IsNote,"Plain or forced note: "+input);
  check(!TextRules.Create("task: Đọc sách",prefs,now).IsNote,"task prefix forces a task without a date");
  check(TextRules.Create("note: T2 mỗi tuần",prefs,now).Title=="T2 mỗi tuần","Prefix removed without stripping note content");
  var db=new Database(); db.Notes.Add(new Note { IsNote=true,Due=now.AddDays(-1) }); check(Schedule.CollectDue(db,now,10).Count==0&&Schedule.Occurrences(db.Notes[0],now.AddDays(-2),now.AddDays(2)).Count==0,"Notes never notify or appear as dated tasks");
  check(UiDate.Row(new Note { Due=now },now)=="Hôm nay"&&UiDate.Row(new Note { Due=now.AddDays(1) },now)=="Ngày mai"&&UiDate.Row(new Note { Due=now.AddDays(-1) },now)=="Hôm qua","Exactly three relative row dates");
  check(UiDate.Row(new Note { Due=now.AddDays(2) },now)==UiDate.Exact(now.AddDays(2),now),"Other row dates retain full date and time");
  var store=new Store(Path.Combine(temp,"v130")); var task=TextRules.Parse("Đối soát T2 16h30",prefs,now); store.Data.Notes.Add(task); store.Save();
  using(var detail=new Detail(store)) {
   detail.ShowNote(task); var inputs=All(detail).OfType<InputBox>().ToArray(); string originalBody=task.Body;
   inputs[0].Text="Đối soát T2"; Event(inputs[0],"OnKeyDown",new KeyEventArgs(Keys.Enter));
   check(task.Title=="Đối soát T2"&&task.Body==originalBody,"Enter saves exact title, retains weekday and independent body");
   DateTime keptDue=task.Due; string keptRepeat=task.Repeat; inputs[1].Text="Nội dung mới T7 17h"; Event(inputs[1],"OnLeave",EventArgs.Empty);
   check(task.Body=="Nội dung mới T7 17h"&&task.Title=="Đối soát T2"&&task.Due==keptDue&&task.Repeat==keptRepeat,"3.0: leaving body saves exact content, keeps title and keeps the schedule");
   var reload=new Store(store.Root); reload.Load(); check(reload.Data.Notes[0].Title==task.Title&&reload.Data.Notes[0].Body==task.Body,"Title/body edits survive reload");
   inputs[0].Text="Tiêu đề đang sửa"; inputs[1].Text="Nội dung đang sửa"; detail.Flush(); check(task.Title=="Tiêu đề đang sửa"&&task.Body=="Nội dung đang sửa","Both fields persisted together even before focus transition");
  }
  var item=new Note { IsNote=true,Title="Ghi chú",Body="Nội dung",Pinned=true }; store.Data.Notes.Add(item); store.Data.Settings.Language="en"; store.Save(); var migrated=new Store(store.Root); migrated.Load(); check(migrated.Data.Notes[1].IsNote&&migrated.Data.Notes[1].Pinned&&migrated.Data.Settings.Language=="en","Note kind, pin, language round trip");
  using(var form=new MainForm(store,false,true)) {
   var list=All(form).OfType<TaskList>().First(); form.Navigate(3); check(list.Notes.Count==1&&list.Notes[0]==item,"Note view separated from Task view"); form.Navigate(0); check(list.Notes.All(n=>!n.IsNote),"Task view excludes notes");
   form.Pin(task,false); check(task.Pinned&&list.Notes[0]==task&&list.Groups[0]=="Pinned","Pin sorts task first without changing date");
   form.Pin(task,false); check(!task.Pinned,"Unpin persists");
   using(var reminder=form.BuildReminder(task,false)) { var buttons=All(reminder).OfType<Button>().ToArray(); check(buttons.Length==3&&reminder.ClientSize==new Size(340,146)&&buttons.Any(b=>b.Text=="Open"),"3.0: reminder offers Complete, Snooze choices and Open"); DateTime before=DateTime.Now; var snoozeMenu=(ContextMenuStrip)buttons.First(b=>b.Text=="Snooze ▾").Tag; check(snoozeMenu.Items.Count==3,"3.0: snooze offers 10 minutes, 1 hour and tomorrow"); snoozeMenu.Items[0].PerformClick(); check(task.SnoozeUntil>=before.AddMinutes(10)&&task.SnoozeUntil<DateTime.Now.AddMinutes(10).AddSeconds(1),"Snooze button persists ten minutes"); }
   var once=new Note { Title="One-time",Due=now,Anchor=now }; store.Data.Notes.Add(once);
   using(var reminder=form.BuildReminder(once,false)) { Event(All(reminder).OfType<Button>().First(b=>b.Text=="Complete"),"OnClick",EventArgs.Empty); check(once.Done,"Reminder Complete commits once without waiting for hidden list fade"); }

   All(form).OfType<InputBox>().First(c=>c.Hint.Contains("Tìm")).Text="Nội dung"; check(list.Notes.Any(n=>n.IsNote)&&list.Notes.Any(n=>!n.IsNote),"Global search covers both note and task content");
  }
  L.Language="vi";
  using(var month=new MonthView { Width=926,Height=552,Month=now }) { int changes=0; month.MonthChanged=()=>changes++; Event(month,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,50,50,-120)); check(month.Month.Month==11&&changes==1,"Calendar scrolls down to next month"); Event(month,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,50,50,120)); check(month.Month.Month==10&&changes==2,"Calendar scrolls up to previous month"); check(Math.Abs(Theme.CalendarSolar.Size-12)<.01&&Math.Abs(Theme.CalendarLunar.Size-9)<.01&&Math.Abs(Theme.CalendarText.Size-9.35)<.01,"Lunar dates slightly smaller than readable solar dates"); }
  using(var popup=new SchedulePopup(task,prefs)) { var fields=All(popup).OfType<InputBox>().ToArray(); fields[0].Text="20/10/2026"; fields[1].Text="17h"; typeof(SchedulePopup).GetMethod("Dismiss",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(popup,null); check(popup.DialogResult==DialogResult.OK&&popup.Result.Due==new DateTime(2026,10,20,17,0,0),"Outside-dismiss applies valid schedule"); }
  using(var popup=new SchedulePopup(task,prefs)) { DateTime beforeInvalid=task.Due; All(popup).OfType<InputBox>().First().Text="31/02/2026"; typeof(SchedulePopup).GetMethod("Dismiss",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(popup,null); check(popup.DialogResult==DialogResult.Cancel&&task.Due==beforeInvalid,"Outside-dismiss cancels incomplete invalid schedule"); }
  using(var popup=new SchedulePopup(task,prefs)) { Event(popup,"OnKeyDown",new KeyEventArgs(Keys.Escape)); check(popup.DialogResult==DialogResult.Cancel,"Escape cancels popup"); }
  var pos=new Placement { Id=item.Id,X=50,Y=50 }; using(var floating=new FloatingNote(store,item,pos,null,()=>{},()=>{})) { check(floating.TopMost,"Pinned note uses Windows topmost window"); var inputs=All(floating).OfType<InputBox>().ToArray(); inputs.First(c=>!c.Multiline).Text="Tên nổi"; inputs.First(c=>c.Multiline).Text="Nội dung nổi"; check(floating.Flush(),"Floating note flush succeeds"); var again=new Store(store.Root); again.Load(); check(again.Data.Notes.Single(n=>n.Id==item.Id).Title=="Tên nổi"&&again.Data.Notes.Single(n=>n.Id==item.Id).Body=="Nội dung nổi","Floating edits persist both fields"); }
  var desktop=new DesktopState(); desktop.Windows.Add(pos); desktop.Save(store); check(DesktopState.Load(store).Windows[0].Id==item.Id,"Desktop pin placement saved separately");
  L.Language="en"; check(UiDate.Group(now,now)=="Today"&&UiDate.Row(new Note { Due=now.AddDays(1) },now)=="Tomorrow"&&UiDate.Weekday(now)=="Thu","English date labels");
  using(var settings=new SettingsForm(store,(m,k)=>true,()=>{})) { var language=All(settings).OfType<ComboBox>().Single(); check(language.Items.Count==2&&language.Items[0].ToString()=="Tiếng Việt"&&language.Items[1].ToString()=="English","Exactly two language options"); IntPtr native=language.Handle; check(language.SelectedIndex==1&&language.Text=="English","Language selection survives native handle creation"); check(All(settings).OfType<DateTimePicker>().Single().Value.Hour==store.Data.Settings.Hour,"Settings time keeps configured hour"); check(All(settings).Any(c=>c.Text=="Save settings"),"English settings controls translated"); }
  using(var popup=new SchedulePopup(task,prefs)) check(All(popup).Any(c=>c.Text=="Date and time")&&All(popup).Any(c=>c.Text.StartsWith("Repeat")),"English schedule popup labels");
  L.Language="vi"; check(L.T("Today")=="Hôm nay","Language can return to Vietnamese");
  var pending=new Database(); pending.Notes.AddRange(new[]{new Note { Due=now },new Note { Due=now },new Note { IsNote=true,Due=now }}); check(Schedule.CollectDue(pending,now,1).Count==1&&pending.Notes.Count(n=>n.Notified)==1,"Reminder queue marks only one visible task"); check(Schedule.CollectDue(pending,now,1).Count==1&&Schedule.CollectDue(pending,now,1).Count==0,"Queue does not duplicate occurrences or notify notes");
 }
}
}
