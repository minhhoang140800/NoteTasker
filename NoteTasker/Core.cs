using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace NoteTasker {
public class Note {
 public string Id = Guid.NewGuid().ToString("N");
 public string Title = "", Body = "", BodyRtf="", Group="", Repeat = "none";
 public bool TitleExplicit; public long ManualOrder;
 public DateTime Updated;
 public DateTime Due, Anchor, Created = DateTime.Now, CompletedAt;
 public bool Done, Notified, IsNote, Pinned;
 public int MonthWeekday=-1, MonthOrdinal=1;
 public List<int> MonthWeekdays=new List<int>();
 public bool RetryMissed=true,MissedRepeated; public DateTime LastReminderAt;
 public DateTime LastSnooze;
 public DateTime SnoozeUntil;
 // 3.0: last recurring occurrence already reminded while the task stayed unticked. Device-local; not part of the sync payload.
 public DateTime LastOccurrence; public bool ShouldSerializeLastOccurrence() { return LastOccurrence!=DateTime.MinValue; }
 [XmlIgnore] public DateTime ReminderAt;
 public int LunarDay, LunarMonth, BeforeDays, ReminderMinutes;
 public bool IncludeLeap = true;
 public List<string> Images = new List<string>();
 public Note Copy() { var n=(Note)MemberwiseClone(); n.Id=Guid.NewGuid().ToString("N"); n.Images=new List<string>(Images); n.MonthWeekdays=new List<int>(MonthWeekdays); return n; }
 public void TakeEditable(Note n) { RetryMissed=n.RetryMissed; IsNote=n.IsNote; TitleExplicit=n.TitleExplicit; ManualOrder=n.ManualOrder; Updated=n.Updated; Pinned=n.Pinned; MonthWeekday=n.MonthWeekday; MonthOrdinal=n.MonthOrdinal; MonthWeekdays=new List<int>(n.MonthWeekdays); LastSnooze=n.LastSnooze; Title=n.Title; Body=n.Body; BodyRtf=n.BodyRtf; Group=n.Group; Due=n.Due; Anchor=n.Anchor; Repeat=n.Repeat; LunarDay=n.LunarDay; LunarMonth=n.LunarMonth; BeforeDays=n.BeforeDays; ReminderMinutes=n.ReminderMinutes; IncludeLeap=n.IncludeLeap; Notified=n.Notified; SnoozeUntil=n.SnoozeUntil; }
}
public class Preferences {
 public int Hour=9, Minute=0, HotModifiers=3, HotKey=78;
 public bool RetryMissed=true; public bool ThemeDesktopShortcut=false;
 public bool LunarUI=false, StartWithWindows=false,AutoUpdates=true; public DateTime UpdateCheckedAt;
 public string Language="vi",ThemeName="lilac",ColorMode="light";
}
public class Database {
 public Preferences Settings = new Preferences();
 public List<Note> Notes = new List<Note>();
 public List<string> NoteGroups=new List<string>();
 public List<NoticeRecord> Notifications=new List<NoticeRecord>();
 public SyncBook Sync=new SyncBook();
 public List<DeleteBatch> DeletedUndo=new List<DeleteBatch>();
}
public class Store {
 public readonly string Root;
 public Database Data = new Database();
 public event Action Saved;
 public Store(string root) { Root=root; Directory.CreateDirectory(Root); Directory.CreateDirectory(Path.Combine(Root,"images")); }
 public string ImagePath(string name) { return Path.Combine(Root,"images",Path.GetFileName(name)); }
 public void Load() {
  string path=Path.Combine(Root,"notes.xml");
  if(!File.Exists(path)) { CleanupImages(); return; }
  try { Data=Read(path); }
  catch { Log("storage.load_failed"); try { Data=Read(path+".bak"); Log("storage.backup_recovered"); } catch { throw new InvalidDataException("Không đọc được dữ liệu và bản sao lưu. Dữ liệu gốc được giữ nguyên."); } }
  CleanupImages();
 }
 void CleanupImages() {
  // Only collect app-created orphan attachments on startup; pending composers are untouched.
  try {
   var keep=new HashSet<string>(Data.Notes.Concat(Data.DeletedUndo.SelectMany(b=>b.Notes)).SelectMany(n=>n.Images),StringComparer.OrdinalIgnoreCase);
   string backup=Path.Combine(Root,"notes.xml.bak"); if(File.Exists(backup)) foreach(var n in Read(backup).Notes.Concat(Read(backup).DeletedUndo.SelectMany(b=>b.Notes))) foreach(string im in n.Images) keep.Add(im);
   foreach(string path in Directory.GetFiles(Path.Combine(Root,"images"),"*.png")) { string name=Path.GetFileName(path); Guid id; if(Guid.TryParseExact(Path.GetFileNameWithoutExtension(name),"N",out id)&&!keep.Contains(name)) File.Delete(path); }
  } catch { Log("image.cleanup_skipped"); }
 }
 Database Read(string p) { using(var f=File.OpenRead(p)) return (Database)new XmlSerializer(typeof(Database)).Deserialize(f); }
 public void Save() {
  DeleteJournal.Prune(Data,DateTime.UtcNow);
  if(Data.Sync.Scope!="") SyncTracker.Track(Data);
  string p=Path.Combine(Root,"notes.xml"), tmp=p+".tmp";
  using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)) { new XmlSerializer(typeof(Database)).Serialize(f,Data); f.Flush(true); }
  if(File.Exists(p)) File.Replace(tmp,p,p+".bak"); else File.Move(tmp,p);
  if(Saved!=null) Saved();
 }
 public void Log(string type) {
  try { string p=Path.Combine(Root,"app.log"); if(File.Exists(p)&&new FileInfo(p).Length>256*1024) { File.Copy(p,p+".1",true); File.Delete(p); } File.AppendAllText(p,DateTime.Now.ToString("s")+" "+type+Environment.NewLine,Encoding.UTF8); } catch { }
 }
}
public static class TextRules {
 const string WorkdaysPattern=@"\b(?:every\s+weekdays?|weekdays|(?:moi|hang)\s+(?:t|thu)\s*2\s*(?:[-–—]|den|toi)\s*(?:t|thu)?\s*6|moi\s+t2\s+t3\s+t4\s+t5\s+t6)\b";
 const string WeekdayPattern=@"(?<!\w)(?:(?:t|thu)\s*([2-7])|thu\s+(hai|ba|tu|nam|sau|bay)|cn|chu\s*nhat)(?!\w)";
 // 3.0: stricter recognition. "2 hộp" is not 2h, "nhạc" is not "nhắc", "RAM" is not "rằm", "1/2 kg" is not a date.
 public const string TimePattern=@"(?<![\w/:])\d{1,2}(?:h(?:\d{2})?|:\d{2}|\s*(?:am|pm)|\s+giờ(?:\s+\d{1,2})?)(?![\w:])";
 const string UnitAfterDate=@"(?!\s*(?:%|(?:kg|g|gr|gram|l|lit|ml|m|cm|mm|km|cai|hop|chai|goi|phan|qua|ly|coc)\b))";
 public const string DatePattern=@"(?<![\d/])(\d{1,2})/(\d{1,2})(?:/(\d{4}|\d{2}))?(?!\d|/)"+UnitAfterDate;
 public static bool HasRemind(string raw) { return Regex.IsMatch(raw.ToLowerInvariant().Normalize(NormalizationForm.FormC),@"(?<!\w)(?:nhắc|nhac|remind)(?!\w)"); }
 public static bool HasRam(string raw) { string lower=raw.ToLowerInvariant().Normalize(NormalizationForm.FormC); return Regex.IsMatch(lower,@"(?<!\w)rằm(?!\w)")||Regex.IsMatch(Fold(raw),@"\bram\s+thang\b"); }
 public static bool HasSchedule(string raw) { string s=Fold(raw); return Regex.IsMatch(s,WorkdaysPattern)||Regex.IsMatch(s,WeekdayPattern)||Regex.IsMatch(raw.ToLowerInvariant(),TimePattern)||Regex.IsMatch(s,DatePattern)||HasRemind(raw)||HasRam(raw)||Regex.IsMatch(s,@"\b(?:mung|mong)\s*\d{1,2}\b|\b(today|tomorrow|hom nay|ngay mai|every\s*day|every\s*week|every\s*month|daily|weekly|monthly|hang ngay|moi ngay|hang tuan|moi tuan|hang thang|moi thang|am lich|moi nam|hang nam|every year|yearly|khong lap)\b"); }
 public static Note Create(string raw,Preferences p,DateTime now) { return Create(raw,p,now,false); }
 public static Note Create(string raw,Preferences p,DateTime now,bool taskTab) {
  bool forceNote=Regex.IsMatch(raw,@"^\s*note\s*:",RegexOptions.IgnoreCase),forceTask=taskTab||Regex.IsMatch(raw,@"^\s*task\s*:",RegexOptions.IgnoreCase);
  string text=Regex.Replace(raw,@"^\s*(note|task)\s*:\s*","",RegexOptions.IgnoreCase);
  if(forceNote||(!forceTask&&!HasSchedule(text))) return new Note { Title=text.Replace("\r","").Split('\n')[0].Trim(),Body=text,IsNote=true };
  return Parse(text,p,now);
 }
 public static Note Edit(Note original,string raw,Preferences p,DateTime now) {
  if(!HasSchedule(raw)) { var copy=original.Copy(); copy.Title=raw.Trim(); copy.Body=raw; return copy; }
  var local=new Preferences { Hour=original.Due.Hour,Minute=original.Due.Minute };
  var parsed=Parse(raw,local,now); parsed.Title=raw.Trim(); parsed.Body=raw; parsed.IsNote=original.IsNote; parsed.Pinned=original.Pinned; parsed.TitleExplicit=original.TitleExplicit; parsed.ManualOrder=original.ManualOrder; parsed.Group=original.Group; parsed.ReminderMinutes=original.ReminderMinutes; parsed.IncludeLeap=original.IncludeLeap; return parsed;
 }
 public static string Fold(string s) {
  var b=new StringBuilder(); foreach(char c in s.ToLowerInvariant().Normalize(NormalizationForm.FormD)) if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark) b.Append(c=='đ'?'d':c);
  return b.ToString().Normalize(NormalizationForm.FormC);
 }
 public static Note Parse(string raw, Preferences p, DateTime now) {
  var n=new Note { RetryMissed=p.RetryMissed }; n.Title=raw.Trim(); string s=Fold(raw); var remove=new List<Tuple<int,int>>();
  int hour=p.Hour,min=p.Minute;
  // Hour and "h" must touch ("9h", "9h30"); "9:30", "8pm", "9 giờ 30" are also accepted. Matched on the folded text so indexes stay aligned with s.
  Match tm=Regex.Match(raw.ToLowerInvariant(),@"(?<![\w/:])(\d{1,2})(?:(h|:)(\d{2})?|\s+(giờ|gio)(?:\s+(\d{1,2}))?(?!\s*(?:ngày|ngay|tuần|tuan|tháng|thang)(?!\w)))\s*(am|pm)?(?![\w:])|(?<![\w/:])(\d{1,2})\s*(am|pm)(?!\w)");
  if(tm.Success&&tm.Groups[2].Value==":"&&!tm.Groups[3].Success) tm=Match.Empty;
  if(tm.Success) {
   hour=int.Parse(tm.Groups[1].Success?tm.Groups[1].Value:tm.Groups[7].Value);
   min=tm.Groups[3].Success?int.Parse(tm.Groups[3].Value):tm.Groups[5].Success?int.Parse(tm.Groups[5].Value):0;
   string ap=tm.Groups[6].Success?tm.Groups[6].Value:tm.Groups[8].Value;
   if((ap!=""&&(hour<1||hour>12))||hour>23||min>59) throw new FormatException("Giờ không hợp lệ. Ví dụ: 20h30 hoặc 8pm.");
   if(ap!="") hour=hour%12+(ap=="pm"?12:0);
   remove.Add(Tuple.Create(tm.Index,tm.Length));
  }
  n.Due=now.Date.AddHours(hour).AddMinutes(min);
  bool lunar=HasRam(raw)||Regex.IsMatch(s,@"\b(?:mung|mong)\s*\d+\b|\bthang am\b|\bam lich\b|\bal\b")||Regex.IsMatch(raw,@"\bâm\b",RegexOptions.IgnoreCase);
  Match workdays=Regex.Match(s,WorkdaysPattern);
  if(workdays.Success) { n.Repeat="weekdays"; remove.Add(Tuple.Create(workdays.Index,workdays.Length)); }
  Match rep=Regex.Match(s,@"\b(every\s*day|daily|hang ngay|moi ngay|lap hang ngay|every\s*week|weekly|hang tuan|moi tuan|lap hang tuan|every\s*month|monthly|hang thang|moi thang|lap moi thang|moi nam|hang nam|every year|yearly)(\s+am)?\b");
  if(rep.Success&&!workdays.Success) { string r=rep.Value; n.Repeat=r.Contains("year")||r.Contains("nam")?"yearly":r.Contains("week")||r.Contains("tuan")?"weekly":r.Contains("month")||r.Contains("thang")?"monthly":"daily"; remove.Add(Tuple.Create(rep.Index,rep.Length)); }
  Match dm=Regex.Match(s,DatePattern);
  Match wd=Regex.Match(s,WeekdayPattern); int weekday=-1;
  if(wd.Success&&!workdays.Success) {
   weekday=wd.Groups[1].Success?int.Parse(wd.Groups[1].Value)-1:wd.Groups[2].Success?Array.IndexOf(new string[]{"hai","ba","tu","nam","sau","bay"},wd.Groups[2].Value)+1:0;
   bool monthly=Regex.IsMatch(s,@"\b(thang|month)\b");
   Match ordinal=Regex.Match(s.Substring(wd.Index+wd.Length),@"\b(?:lan|thu)\s*(\d+|mot|nhat|hai|ba|tu|nam)\s*(?:cua|moi|hang|trong)?\s*thang\b");
   bool last=Regex.IsMatch(s,@"\b(cuoi cung|cuoi thang|last)\b");
   bool first=Regex.IsMatch(s,@"\b(dau tien|dau thang|first)\b");
   if(monthly&&(first||last||ordinal.Success)) {
    n.Repeat="nth-weekday"; n.MonthWeekday=weekday; n.MonthOrdinal=last?-1:1;
    if(ordinal.Success) { string value=ordinal.Groups[1].Value; int number; n.MonthOrdinal=int.TryParse(value,out number)?number:value=="nhat"?1:Array.IndexOf(new string[]{"mot","hai","ba","tu","nam"},value)+1; if(n.MonthOrdinal<1||n.MonthOrdinal>5) throw new FormatException("Thứ trong tháng cần lần 1 đến 5 hoặc cuối cùng."); }
    int ordinalStart=ordinal.Success?wd.Index+wd.Length+ordinal.Index:-1;
    foreach(Match day in Regex.Matches(s,WeekdayPattern)) {
     if(ordinal.Success&&day.Index>=ordinalStart&&day.Index<ordinalStart+ordinal.Length) continue;
     int index=day.Groups[1].Success?int.Parse(day.Groups[1].Value)-1:day.Groups[2].Success?Array.IndexOf(new string[]{"hai","ba","tu","nam","sau","bay"},day.Groups[2].Value)+1:0;
     if(!n.MonthWeekdays.Contains(index)) n.MonthWeekdays.Add(index);
    }
   }
   Match each=Regex.Match(s.Substring(0,wd.Index),@"\bmoi\s*$");
   if(each.Success) { if(n.Repeat!="nth-weekday") n.Repeat="weekly"; remove.Add(Tuple.Create(each.Index,wd.Index+wd.Length-each.Index)); }
   else remove.Add(Tuple.Create(wd.Index,wd.Length));
  }
  if(lunar) {
   Match before=Regex.Match(s,@"truoc.*?(\d+|mot|hai|ba)\s*ngay");
   if(before.Success) { int b; n.BeforeDays=int.TryParse(before.Groups[1].Value,out b)?b:before.Groups[1].Value=="mot"?1:before.Groups[1].Value=="hai"?2:3; }
   if(n.BeforeDays>29) throw new FormatException("Khoảng nhắc trước lịch âm cần từ 0 đến 29 ngày.");
   var lunarDay=Regex.Match(s,@"\b(?:mung|mong)\s*(\d{1,2})\b|(?<!\d)(\d{1,2})\s+am\b");
   n.LunarDay=HasRam(raw)?15:dm.Success?int.Parse(dm.Groups[1].Value):lunarDay.Success?int.Parse(lunarDay.Groups[1].Success?lunarDay.Groups[1].Value:lunarDay.Groups[2].Value):0;
   n.LunarMonth=dm.Success?int.Parse(dm.Groups[2].Value):0;
   if(n.LunarDay<1||n.LunarDay>30||n.LunarMonth>12) throw new FormatException("Chưa nhận diện được ngày âm. Ví dụ: trước rằm 1 ngày, 17h, mỗi tháng âm.");
   bool recurring=n.Repeat!="none"||Regex.IsMatch(s,@"\b(moi|hang|every)\b");
   n.Repeat=recurring?(n.LunarMonth>0?"lunar-year":"lunar-month"):"none";
   n.Due=Schedule.NextLunar(n,now,hour,min);
  } else if(dm.Success) {
   int day=int.Parse(dm.Groups[1].Value),month=int.Parse(dm.Groups[2].Value),year=now.Year;
   if(dm.Groups[3].Success) { year=int.Parse(dm.Groups[3].Value); if(year<100) year+=2000; }
   bool valid=false;
   for(int j=0;j<(dm.Groups[3].Success?1:9);j++,year++) {
    try { n.Due=new DateTime(year,month,day,hour,min,0); valid=true; if(n.Due>now||dm.Groups[3].Success) break; } catch(ArgumentOutOfRangeException) { if(dm.Groups[3].Success) break; }
   }
   if(!valid) throw new FormatException("Ngày không hợp lệ.");
   remove.Add(Tuple.Create(dm.Index,dm.Length));
  } else if(n.Repeat=="nth-weekday") {
   n.Due=Schedule.NextMonthWeekday(n,now,hour,min);
  } else if(weekday>=0) {
   int delta=(weekday-(int)now.DayOfWeek+7)%7; n.Due=n.Due.AddDays(delta); if(n.Due<=now) n.Due=n.Due.AddDays(7);
  } else {
   Match tomorrow=Regex.Match(s,@"\b(ngay mai|tomorrow|hom nay|today)\b");
   if(tomorrow.Success) { if(tomorrow.Value=="ngay mai"||tomorrow.Value=="tomorrow") n.Due=n.Due.AddDays(1); remove.Add(Tuple.Create(tomorrow.Index,tomorrow.Length)); }
   else if(n.Due<=now) n.Due=n.Due.AddDays(1);
  }
  if(n.Repeat=="weekdays") n.Due=Schedule.Workday(n.Due);
  // Keep complete natural-language lunar reminders as their meaningful title.
  if(!lunar&&n.Repeat!="nth-weekday") { string title=raw; foreach(var a in remove.OrderByDescending(x=>x.Item1)) title=title.Remove(a.Item1,a.Item2); title=Regex.Replace(title,@"\s+"," ").Trim(' ', ',', ';'); if(title.Length>0) n.Title=title; }
  if(Regex.IsMatch(s,@"\bkhong lap\b")) n.Repeat="none";
  if(raw.Contains("\n")) n.Title=raw.Replace("\r","").Split('\n')[0].Trim(); n.Body=raw; n.Anchor=n.Due; return n;
 }
}
public static class Schedule {
 public static DateTime Workday(DateTime d) { while(d.DayOfWeek==DayOfWeek.Saturday||d.DayOfWeek==DayOfWeek.Sunday) d=d.AddDays(1); return d; }
 public static List<Note> CollectDue(Database db,DateTime now,int limit) {
  var result=new List<Note>();
  var due=db.Notes.Where(n=>!n.IsNote&&!n.Done&&(n.SnoozeUntil!=DateTime.MinValue?(n.LastSnooze!=n.SnoozeUntil&&n.SnoozeUntil<=now):(!n.Notified&&n.Due.AddMinutes(-Math.Max(0,n.ReminderMinutes))<=now))).OrderBy(n=>n.Due).Take(limit).ToList();
  foreach(var n in due) {
   // A reminder never creates a second task. The next occurrence is created on completion.
   n.ReminderAt=n.SnoozeUntil!=DateTime.MinValue?n.SnoozeUntil:n.Due; n.Notified=true; n.LastSnooze=n.SnoozeUntil; n.LastReminderAt=now; n.MissedRepeated=false; result.Add(n);
  }
  result.AddRange(CollectRecurring(db,now,Math.Max(0,limit-result.Count),result));
  result.AddRange(CollectMissed(db,now,Math.Max(0,limit-result.Count))); return result;
 }
 // 3.0: an unticked recurring task keeps reminding at each later occurrence instead of going silent after one miss.
 public static DateTime PendingOccurrence(Note n,DateTime now) {
  if(n.IsNote||n.Done||n.Repeat=="none"||!n.Notified||n.SnoozeUntil!=DateTime.MinValue) return DateTime.MinValue;
  DateTime after=n.LastOccurrence>n.Due?n.LastOccurrence:n.Due; DateTime latest=DateTime.MinValue;
  try { for(int i=0;i<400;i++) { DateTime next=Next(n,after); if(next<=after||next.AddMinutes(-Math.Max(0,n.ReminderMinutes))>now) break; latest=next; after=next; } } catch(InvalidOperationException) { } catch(FormatException) { }
  return latest;
 }
 public static List<Note> CollectRecurring(Database db,DateTime now,int limit,List<Note> skip) {
  var result=new List<Note>(); if(limit<=0) return result;
  foreach(var n in db.Notes.Where(x=>!x.IsNote&&!x.Done&&x.Repeat!="none"&&x.Notified&&!skip.Contains(x)).OrderBy(x=>x.Due)) {
   DateTime occurrence=PendingOccurrence(n,now); if(occurrence==DateTime.MinValue) continue;
   n.LastOccurrence=occurrence; n.ReminderAt=occurrence; n.LastReminderAt=now; n.MissedRepeated=false; result.Add(n); if(result.Count>=limit) break;
  }
  return result;
 }
 public static List<Note> CollectMissed(Database db,DateTime now,int limit) { var due=db.Notes.Where(n=>!n.IsNote&&!n.Done&&n.RetryMissed&&n.Notified&&!n.MissedRepeated&&n.LastReminderAt!=DateTime.MinValue&&n.SnoozeUntil==DateTime.MinValue&&n.LastReminderAt.AddMinutes(15)<=now).OrderBy(n=>n.LastReminderAt).Take(limit).ToList(); foreach(var n in due)n.MissedRepeated=true; return due; }
 public static DateTime NextLunar(Note n,DateTime after,int hour,int minute) {
  for(DateTime d=after.Date;d<after.Date.AddYears(9);d=d.AddDays(1)) {
   int[] lunar=Lunar.FromSolar(d.AddDays(n.BeforeDays));
   if(lunar[0]==n.LunarDay&&(n.LunarMonth==0||lunar[1]==n.LunarMonth)&&(n.IncludeLeap||lunar[3]==0)) { DateTime candidate=d.AddHours(hour).AddMinutes(minute); if(candidate>after) return candidate; }
  }
  throw new InvalidOperationException("Không tìm được lịch âm tiếp theo.");
 }
 public static DateTime FirstWeekday(int year,int month,int weekday,int hour,int minute) {
  DateTime first=new DateTime(year,month,1,hour,minute,0); return first.AddDays((weekday-(int)first.DayOfWeek+7)%7);
 }
 public static DateTime NthWeekday(int year,int month,int day,int ordinal,int hour,int minute) {
  if(ordinal==-1) { var end=new DateTime(year,month,DateTime.DaysInMonth(year,month),hour,minute,0); return end.AddDays(-((int)end.DayOfWeek-day+7)%7); }
  if(ordinal<1||ordinal>5||day<0||day>6) throw new FormatException("Invalid weekday rule");
  var first=FirstWeekday(year,month,day,hour,minute); var date=first.AddDays((ordinal-1)*7); return date.Month==month?date:DateTime.MinValue;
 }
 public static DateTime NextMonthWeekday(Note n,DateTime after,int hour,int minute) {
  var days=n.MonthWeekdays.Count>0?n.MonthWeekdays:new List<int>{n.MonthWeekday}; var month=new DateTime(after.Year,after.Month,1);
  for(int i=0;i<120;i++,month=month.AddMonths(1)) { var dates=days.Select(day=>NthWeekday(month.Year,month.Month,day,n.MonthOrdinal,hour,minute)).Where(d=>d>after).OrderBy(d=>d).ToList(); if(dates.Count>0) return dates[0]; }
  throw new InvalidOperationException("No matching weekday");
 }
 public static DateTime Next(Note n,DateTime after) {
  if(n.Repeat=="nth-weekday") return NextMonthWeekday(n,after,n.Anchor.Hour,n.Anchor.Minute);
  if(n.Repeat=="yearly") { int y=Math.Max(1,after.Year-n.Anchor.Year); DateTime next=n.Anchor.AddYears(y); while(next<=after) next=n.Anchor.AddYears(++y); return next; }
  if(n.Repeat.StartsWith("lunar")) return NextLunar(n,after,n.Anchor.Hour,n.Anchor.Minute);
  DateTime d=n.Due;
  if(n.Repeat=="weekdays") { DateTime candidate=after.Date.Add(d.TimeOfDay); if(candidate<=after) candidate=candidate.AddDays(1); if(candidate<=d) candidate=d.AddDays(1); return Workday(candidate); }
  if(n.Repeat=="daily") { int jump=Math.Max(1,(int)Math.Floor((after-d).TotalDays)+1); return d.AddDays(jump); }
  if(n.Repeat=="weekly") { int jump=Math.Max(1,(int)Math.Floor((after-d).TotalDays/7)+1); return d.AddDays(7*jump); }
  if(n.Repeat=="monthly") { int m=Math.Max(1,(after.Year-n.Anchor.Year)*12+after.Month-n.Anchor.Month); d=n.Anchor.AddMonths(m); while(d<=after) d=n.Anchor.AddMonths(++m); return d; }
  return d;
 }
 public static List<DateTime> Occurrences(Note n,DateTime start,DateTime end) {
  var list=new List<DateTime>(); if(n.IsNote) return list; DateTime d=n.Due;
  if(n.Done) { if(d>=start&&d<end) list.Add(d); return list; }
  if(n.Repeat!="none"&&d<start) d=Next(n,start.AddTicks(-1));
  for(int i=0;i<100&&d<end;i++) { if(d>=start) list.Add(d); if(n.Repeat=="none") break; var copy=n.Copy(); copy.Due=d; DateTime next=Next(copy,d); if(next<=d) break; d=next; }
  return list;
 }
 public static void Complete(Database db,Note n,DateTime now) {
  if(n.IsNote) return;
  if(n.Done) {
   // 3.0: unticking a completed occurrence of a recurring task undoes that completion instead of creating a live duplicate.
   var owner=db.Notes.FirstOrDefault(x=>!x.Done&&!x.IsNote&&x.Repeat!="none"&&SyncCodec.StableId("history:"+x.Id+":"+n.Due.Ticks)==n.Id);
   if(owner!=null) { db.Notes.Remove(n); if(owner.Due>n.Due) { owner.Due=n.Due; owner.Notified=n.Due<=now; owner.LastOccurrence=DateTime.MinValue; owner.SnoozeUntil=DateTime.MinValue; owner.LastSnooze=DateTime.MinValue; } return; }
   n.Done=false; n.CompletedAt=DateTime.MinValue; n.Notified=n.Due<=now; return;
  }
  if(n.Repeat!="none") { var h=n.Copy(); h.Id=SyncCodec.StableId("history:"+n.Id+":"+n.Due.Ticks); h.Done=true; h.CompletedAt=now; h.Repeat="none"; if(!db.Notes.Any(x=>x.Id==h.Id)) db.Notes.Add(h); n.Due=Next(n,now>n.Due?now:n.Due); n.Notified=false; n.LastOccurrence=DateTime.MinValue; n.LastReminderAt=DateTime.MinValue; n.MissedRepeated=false; n.SnoozeUntil=DateTime.MinValue; n.LastSnooze=DateTime.MinValue; }
  else { n.Done=true; n.CompletedAt=now; }
 }
 public static string Label(Note n) {
  if(n.IsNote) return L.T("Ghi chú"); if(n.Repeat=="nth-weekday") return (L.Language=="en"?(n.MonthOrdinal==-1?"Last weekday each month":"Weekday #"+n.MonthOrdinal+" each month"):(n.MonthOrdinal==-1?"Thứ cuối cùng mỗi tháng":"Thứ lần "+n.MonthOrdinal+" mỗi tháng"))+" · "+string.Join(", ",(n.MonthWeekdays.Count>0?n.MonthWeekdays:new List<int>{n.MonthWeekday}).Select(d=>UiDate.Weekday(Schedule.FirstWeekday(2026,1,d,0,0)))); if(n.Repeat=="yearly") return L.T("Mỗi năm"); if(n.Repeat=="weekdays") return DataText.T("Mỗi T2–T6","Every weekday"); if(n.Repeat=="daily") return L.T("Mỗi ngày"); if(n.Repeat=="weekly") return L.T("Mỗi tuần"); if(n.Repeat=="monthly") return L.T("Mỗi tháng");
  if(n.Repeat.StartsWith("lunar")) return L.T(n.LunarMonth>0?"Mỗi năm âm":"Mỗi tháng âm")+" · "+n.LunarDay+(n.LunarMonth>0?"/"+n.LunarMonth:"")+" · "+L.T("Trước ")+n.BeforeDays+L.T(" ngày");
  return L.T("Không lặp");
 }
}
// Vietnamese lunar calculation (UTC+7), adapted from Ho Ngoc Duc's published algorithms.
// Copyright (c) 2006 Ho Ngoc Duc. All Rights Reserved.
// Permission to use, copy, modify, and redistribute this software and its documentation
// for personal, non-commercial use is hereby granted provided that this copyright notice
// and appropriate documentation appears in all copies.
// Source: https://www.informatik.uni-leipzig.de/~duc/amlich/calrules.html
public static class Lunar {
 static int I(double x) { return (int)Math.Floor(x); }
 static double S(double x) { return Math.Sin(x*Math.PI/180); }
 static int JD(int d,int m,int y) { int a=(14-m)/12; y+=4800-a; m+=12*a-3; return d+(153*m+2)/5+365*y+y/4-y/100+y/400-32045; }
 static int Moon(int k) {
  double t=k/1236.85,t2=t*t,t3=t2*t;
  double j=2415020.75933+29.53058868*k+.0001178*t2-.000000155*t3+.00033*S(166.56+132.87*t-.009173*t2);
  double m=359.2242+29.10535608*k-.0000333*t2-.00000347*t3,p=306.0253+385.81691806*k+.0107306*t2+.00001236*t3,f=21.2964+390.67050646*k-.0016528*t2-.00000239*t3;
  double c=(.1734-.000393*t)*S(m)+.0021*S(2*m)-.4068*S(p)+.0161*S(2*p)-.0004*S(3*p)+.0104*S(2*f)-.0051*S(m+p)-.0074*S(m-p)+.0004*S(2*f+m)-.0004*S(2*f-m)-.0006*S(2*f+p)+.001*S(2*f-p)+.0005*S(2*p+m);
  double dt=t< -11?.001+.000839*t+.0002261*t2-.00000845*t3-.000000081*t*t3:-.000278+.000265*t+.000262*t2;
  return I(j+c-dt+.5+7.0/24);
 }
 static int Sun(int jd) { double t=(jd-2451545.5-7.0/24)/36525,t2=t*t,m=357.52910+35999.05030*t-.0001559*t2-.00000048*t*t2,l=280.46645+36000.76983*t+.0003032*t2+(1.914600-.004817*t-.000014*t2)*S(m)+(.019993-.000101*t)*S(2*m)+.000290*S(3*m); l*=Math.PI/180; l-=Math.PI*2*I(l/(Math.PI*2)); return I(l/Math.PI*6); }
 static int Month11(int y) { int k=I((JD(31,12,y)-2415021)/29.530588853),nm=Moon(k); if(Sun(nm)>=9) nm=Moon(k-1); return nm; }
 static int Leap(int a) { int k=I((a-2415021.076998695)/29.530588853+.5),i=1,arc=Sun(Moon(k+1)),last; do { last=arc; arc=Sun(Moon(k+(++i))); } while(arc!=last&&i<14); return i-1; }
 public static int[] FromSolar(DateTime d) {
  int day=JD(d.Day,d.Month,d.Year),k=I((day-2415021.076998695)/29.530588853),start=Moon(k+1); if(start>day) start=Moon(k);
  int a=Month11(d.Year),b=a,y;
  if(a>=start) { y=d.Year; a=Month11(d.Year-1); } else { y=d.Year+1; b=Month11(d.Year+1); }
  int ld=day-start+1,diff=I((start-a)/29.0),leap=0,m=diff+11;
  if(b-a>365) { int off=Leap(a); if(diff>=off) { m=diff+10; if(diff==off) leap=1; } }
  if(m>12) m-=12; if(m>=11&&diff<4) y--;
  return new int[]{ld,m,y,leap};
 }
}
}
