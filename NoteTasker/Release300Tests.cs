using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;
namespace NoteTasker {
// 3.0 regression tests: update housekeeping, keyboard list navigation, bulk completion,
// empty-note handling, recurring history untick.
static class Release300Tests {
 public static void Run(Action<bool,string> check,string temp) {
  string updates=Path.Combine(temp,"updates300"); Directory.CreateDirectory(Path.Combine(updates,"backups"));
  for(int i=1;i<=5;i++) { File.WriteAllText(Path.Combine(updates,"previous-2026110"+i+"-100000.exe"),"x"); Directory.CreateDirectory(Path.Combine(updates,"backups","2026110"+i+"-100000")); }
  foreach(var v in new[]{"2.6.7","3.0.0","3.0.1"}) File.WriteAllText(Path.Combine(updates,"NoteTasker-"+v+".exe"),"x");
  AppUpdates.Prune(updates,new Version(3,0,0,0));
  check(Directory.GetFiles(updates,"previous-*.exe").Length==2&&File.Exists(Path.Combine(updates,"previous-20261105-100000.exe")),"3.0: prune keeps the two newest previous executables");
  check(Directory.GetDirectories(Path.Combine(updates,"backups")).Length==3,"3.0: prune keeps the three newest data backups");
  check(!File.Exists(Path.Combine(updates,"NoteTasker-2.6.7.exe"))&&!File.Exists(Path.Combine(updates,"NoteTasker-3.0.0.exe"))&&File.Exists(Path.Combine(updates,"NoteTasker-3.0.1.exe")),"3.0: prune removes installed packages and keeps a newer pending one");
  File.WriteAllText(Path.Combine(updates,"result.txt"),"Update failed: test");
  check(AppUpdates.TakeResult(updates)=="Update failed: test"&&!File.Exists(Path.Combine(updates,"result.txt"))&&AppUpdates.TakeResult(updates)==null,"3.0: update result is read once and reported");

  var store=new Store(Path.Combine(temp,"ui300")); DateTime now=DateTime.Now;
  var a=new Note { Title="Việc A",Due=now.AddHours(1),Anchor=now.AddHours(1) }; var b=new Note { Title="Việc B",Due=now.AddHours(2),Anchor=now.AddHours(2) }; var c=new Note { Title="Việc C",Due=now.AddHours(3),Anchor=now.AddHours(3) };
  store.Data.Notes.AddRange(new[]{a,b,c}); store.Save();
  using(var form=new MainForm(store,false,true)) {
   form.Navigate(0); var list=(TaskList)typeof(MainForm).GetField("list",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
   list.MoveSelection(int.MinValue,false); check(list.Selected==a,"3.0: Home selects the first task");
   list.MoveSelection(1,false); check(list.Selected==b&&form.Current==b,"3.0: Down moves selection and opens the task");
   list.MoveSelection(1,true); check(list.Selection.Count==2&&list.Selection.Contains(b)&&list.Selection.Contains(c),"3.0: Shift+Down extends the selection");
   form.CompleteItems(new List<Note>{b,c}); check(b.Done&&c.Done&&!a.Done,"3.0: bulk complete finishes only the selected tasks");
  }

  var p=new Preferences(); var db=new Database(); var daily=TextRules.Parse("Uống thuốc 8h hàng ngày",p,new DateTime(2026,11,1,7,0,0)); db.Notes.Add(daily);
  DateTime first=daily.Due; Schedule.Complete(db,daily,first.AddMinutes(5)); var history=db.Notes.Single(n=>n.Done);
  check(daily.Due>first&&db.Notes.Count==2,"Completing a recurring task keeps one history entry");
  Schedule.Complete(db,history,first.AddMinutes(10)); check(db.Notes.Count==1&&daily.Due==first&&!daily.Done,"3.0: unticking a recurring history entry undoes that completion without a duplicate");

  var noteStore=new Store(Path.Combine(temp,"empty300")); var note=new Note { IsNote=true,Title="Giữ",Body="Nội dung",TitleExplicit=false }; noteStore.Data.Notes.Add(note); noteStore.Save();
  using(var editor=new RichNoteForm(noteStore,note,null,()=>{})) {
   IntPtr h=editor.Handle; editor.Editor.Text=""; var typing=typeof(RichNoteForm).GetField("typingFlush",BindingFlags.Instance|BindingFlags.NonPublic);
   typing.SetValue(editor,true); editor.Flush(); typing.SetValue(editor,false);
   check(noteStore.Data.Notes.Contains(note),"3.0: clearing a note while typing never deletes it");
   editor.Flush(); check(!noteStore.Data.Notes.Contains(note)&&DeleteJournal.Available(noteStore),"3.0: an emptied note is removed on leave and can be undone");
  }
  SyncTests.Run300(check,temp);
 }
}
}
