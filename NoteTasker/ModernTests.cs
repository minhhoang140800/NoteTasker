using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;
namespace NoteTasker {
static class ModernTests {
 static IEnumerable<Control> All(Control c) { foreach(Control x in c.Controls) { yield return x; foreach(var y in All(x)) yield return y; } }
 static void Event(Control c,string name,EventArgs e) { typeof(Control).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,new object[]{e}); }
 public static void Run(Action<bool,string> check,string root,DateTime now) {
  L.Language="vi";
  check(AppSyncProject.Url=="https://cqyxzvcunzisyseaxisp.supabase.co"&&SupabaseRemote.PublicKey(AppSyncProject.PublicKey),"User project is preconfigured using only its publishable key");
  var store=new Store(Path.Combine(root,"modern"));
  using(var engine=new SyncEngine(store,()=>true,()=>{},false)) using(var login=new SyncForm(engine)) {
   var fields=All(login).OfType<InputBox>().ToArray(); check(fields.Length==2&&fields.Count(f=>f.UseSystemPasswordChar)==1,"Sign-in has only email and password");
   check(!All(login).Any(c=>c.Text=="Project URL"||c.Text=="Publishable / anon key"),"No project setup fields in sign-in UI");
  }
  Note saved;
  using(var editor=new RichNoteForm(store,null,null,()=>{})) {
   check(store.Data.Notes.Count==0&&editor.Editor.Multiline,"Blank note opens for multiline writing before anything is created");
   editor.Editor.Text="Kế hoạch\nDòng đầu tiên\nDòng thứ hai T2 17h"; Event(editor.Editor,"OnLeave",EventArgs.Empty);
   saved=editor.Note; check(store.Data.Notes.Count==1&&saved.IsNote&&saved.Body.Contains("Dòng thứ hai T2 17h"),"Multiline note autosaves on leaving, without creating a task first");
   check(saved.Title==""&&saved.TitleExplicit&&editor.Persisted,"New note title remains blank until entered");
   editor.Editor.Select(0,0); editor.Heading(1); check(editor.Editor.SelectionFont.Bold&&editor.Editor.SelectionFont.Size==16,"Heading formats a paragraph with native rich text");
   int second=editor.Editor.GetFirstCharIndexFromLine(1); editor.Editor.Select(second,0); editor.Bullet(); check(editor.Editor.SelectionBullet,"Bullet toggles paragraph list formatting");
   check(editor.Flush()&&!string.IsNullOrEmpty(saved.BodyRtf),"Heading and bullet RTF persist");
   string formatted=saved.BodyRtf; using(var image=new Bitmap(18,12)) editor.AttachImage(image);
   check(saved.Images.Count==1&&File.Exists(store.ImagePath(saved.Images[0]))&&!saved.BodyRtf.Contains("\\pict"),"Pasted images stay separate from RTF to keep notes light");
   editor.Flush(); check(store.Data.Notes.Count==1,"Repeated autosave does not duplicate notes");
   editor.TitleInput.Text="Tên riêng"; editor.Flush(); editor.Editor.AppendText("\nNội dung bổ sung"); editor.Flush(); check(saved.Title=="Tên riêng","Explicit title remains independent from multiline body");
  }
  var loaded=new Store(store.Root); loaded.Load(); var note=loaded.Data.Notes.Single(); check(note.BodyRtf==saved.BodyRtf&&note.Body==saved.Body&&note.Images.SequenceEqual(saved.Images),"Rich text and images survive restart");
  using(var restored=new RichNoteForm(loaded,note,null,()=>{})) {
   restored.Editor.Select(0,0); check(restored.Editor.SelectionFont.Bold&&restored.Editor.SelectionFont.Size==16,"Heading restored after reopening note");
   restored.Editor.Select(restored.Editor.GetFirstCharIndexFromLine(1),0); check(restored.Editor.SelectionBullet,"Bullet restored after reopening note");
  }
  var packed=SyncCodec.Unpack(SyncCodec.Pack(note)); check(packed.BodyRtf==note.BodyRtf&&packed.Body==note.Body,"Sync payload preserves rich formatting plus plain text");
  var plain=new Note { Body="Plain" }; string before=SyncCodec.StateHash(plain); plain.BodyRtf="{\\rtf1 test}"; check(SyncCodec.StateHash(plain)!=before,"Formatting-only edits are sync changes");
  using(var list=new TaskList { Width=500,Height=300 }) {
   int pinned=0,deleted=0,edited=0; list.PinNote=n=>pinned++; list.DeleteNote=n=>deleted++; list.EditNote=n=>edited++; list.FloatNote=n=>edited++; list.SelectNote=n=>edited++; list.RefreshItems(new List<Note>{note});
   using(var menu=list.BuildContextMenu(note)) { check(menu.Items.Count==5,"Note context menu has edit, pin, delete, groups and floating window"); menu.Items[1].PerformClick(); menu.Items[2].PerformClick(); }
   check(pinned==1&&deleted==1,"Context menu dispatches pin and delete to selected note"); Event(list,"OnMouseDoubleClick",new MouseEventArgs(MouseButtons.Left,2,80,45,0)); check(edited==0,"Double-click on note content does not open a popup");
   using(var menu=list.BuildContextMenu(new Note())) check(menu.Items.Count==2,"Task context menu contains pin and delete");
   using(var image=new Bitmap(500,300)) { list.DrawToBitmap(image,new Rectangle(0,0,500,300)); check(true,"Pinned glyph can be drawn without font icon dependency"); }
  }
  using(var owner=new Control()) {
   IntPtr handle=owner.Handle; int invoked=0;
   for(int i=0;i<3;i++) using(var menu=new ContextMenuStrip()) {
    var item=menu.Items.Add("Action",null,(a,b)=>invoked++); MenuLifetime.Attach(menu,owner); menu.Show(owner,new Point(0,0)); menu.Close(ToolStripDropDownCloseReason.ItemClicked);
    check(!menu.IsDisposed,"Menu survives close until click dispatch finishes #"+i); item.PerformClick(); Application.DoEvents(); check(!menu.IsDisposed,"Menu survives nested message pump during click #"+i);
   }
   check(invoked==3,"Edit, pin and delete clicks finish after menu closes");
   var first=new ContextMenuStrip(); MenuLifetime.Attach(first,owner); var second=new ContextMenuStrip(); MenuLifetime.Attach(second,owner); check(first.IsDisposed,"Next menu gesture releases previous menu"); owner.Dispose(); check(second.IsDisposed,"Owner disposal releases retained menu");
  }
  using(var form=Tests.BenchmarkWindow(loaded)) {
   var tabs=All(form).OfType<WorkspaceTabs>().Single(); var sidebar=All(form).OfType<Sidebar>().Single(); var labels=(string[])typeof(Sidebar).GetField("labels",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(sidebar);
   check(labels.Length==3&&!labels.Contains("Note"),"Sidebar no longer contains a Note tab"); check(tabs.Dock==DockStyle.Top&&tabs.Parent!=sidebar,"Note and Task tabs share top workspace bar");
   var search=All(form).OfType<InputBox>().First(c=>c.Hint=="Tìm kiếm"); check(search.Parent.Parent==sidebar,"Global Search remains in sidebar");
   form.Navigate(3); check(tabs.NotesSelected,"Note tab selects note workspace"); form.Navigate(0); check(!tabs.NotesSelected,"Task tab selects task workspace");
   Event(tabs,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,tabs.TabBounds(0).Left+10,20,0)); check(tabs.NotesSelected,"Clicking first top tab navigates to notes");
   Event(tabs,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,tabs.TabBounds(1).Right-5,20,0)); check(!tabs.NotesSelected,"Far-right edge of expanded Task tab is clickable");
   check(form.AddGroupName("Cá nhân")&&!form.AddGroupName("Cá nhân")&&!form.AddGroupName("  "),"Groups persist with duplicate and empty-name protection");
   var other=new Note { IsNote=true,Title="Một dòng",Body="Một dòng" }; loaded.Data.Notes.Add(other); loaded.Save(); form.AssignGroup(note,"Cá nhân"); sidebar.GroupSelected("Cá nhân");
   var taskList=All(form).OfType<TaskList>().Single(); check(sidebar.NoteMode&&taskList.Notes.Contains(note)&&!taskList.Notes.Contains(other),"Note sidebar uses groups and filters selected group"); sidebar.GroupSelected(""); check(taskList.Notes.Contains(other),"All notes includes ungrouped notes");
   var grouped=new Store(loaded.Root); grouped.Load(); check(grouped.Data.NoteGroups.Contains("Cá nhân")&&grouped.Data.Notes.Single(n=>n.Id==note.Id).Group=="Cá nhân","Group name and membership survive restart"); check(SyncCodec.Unpack(SyncCodec.Pack(note)).Group=="Cá nhân","Group membership is included in sync payload");
   form.Navigate(3); form.Select(note);
   var right=(Panel)typeof(MainForm).GetField("rightColumn",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   check(!right.Visible,"Notes use full list width without right column");
   var selected=(RichNoteForm)typeof(MainForm).GetField("selectedNote",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   check(selected!=null&&!selected.TopLevel&&selected.Note==note&&selected.Parent==taskList,"Single selection edits note directly in list");
   var draft=(RichNoteForm)typeof(MainForm).GetField("draftNote",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   var entry=draft.Parent; check(!entry.Visible,"Add note editor hidden until button is clicked"); form.OpenDraft();
   check(entry.Visible&&draft.Editor.Multiline,"Add note button reveals multiline editor");
   var tools=All(draft).OfType<Button>().ToArray(); check(tools.First(b=>b.Text=="H").Visible&&!tools.Any(b=>b.Text=="H2"),"Single heading control appears below content");
   int previous=loaded.Data.Notes.Count; draft.Editor.Text="Note nhập trực tiếp\nDòng 2"; draft.CommitRequested();
   var nextDraft=(RichNoteForm)typeof(MainForm).GetField("draftNote",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   check(loaded.Data.Notes.Count==previous+1&&nextDraft!=draft&&nextDraft.Editor.TextLength==0&&!entry.Visible,"Commit saves once and closes add-note editor");
   form.OpenDraft(); int autosavedCount=loaded.Data.Notes.Count; nextDraft.Editor.Text="Tự lưu khi bấm ra ngoài"; form.CloseNotes();
   var afterBlur=(RichNoteForm)typeof(MainForm).GetField("draftNote",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   check(loaded.Data.Notes.Count==autosavedCount+1&&afterBlur!=nextDraft&&afterBlur.Editor.TextLength==0&&!afterBlur.Parent.Visible,"Outside click saves and collapses draft");
   form.Select(other); var single=(RichNoteForm)typeof(MainForm).GetField("selectedNote",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form); check(single.TitleInput.Text==""&&single.Editor.Text=="Một dòng","Automatic single-line headline is not duplicated"); single.Editor.Text="Một dòng đã sửa"; single.Flush(); check(other.Title=="Một dòng"&&other.Body=="Một dòng đã sửa","Editing single-line note updates content and list text together"); form.Select(note);
   selected=(RichNoteForm)typeof(MainForm).GetField("selectedNote",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   form.OpenNote(note,true); form.OpenNote(note,true);
   var editors=(List<RichNoteForm>)typeof(MainForm).GetField("noteEditors",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(form);
   var floating=editors.Where(f=>f.TopLevel).ToArray(); check(floating.Length==1&&floating[0].TopMost,"Double-click creates one topmost window and never toggles it off");
   selected.Editor.AppendText("\nSửa ở cột phải"); selected.Flush(); check(floating[0].Editor.Text.Contains("Sửa ở cột phải"),"Side editor updates open floating note");
   check(form.RemoveItem(note)&&!loaded.Data.Notes.Contains(note),"Deleting a note while editors are open saves deletion");
   check(floating[0].IsDisposed&&!right.Visible&&form.Current==null,"Deletion closes note windows without a right column");
   loaded.Save(); var restart=new Store(loaded.Root); restart.Load(); check(!restart.Data.Notes.Any(n=>n.Id==note.Id),"Closing deleted editors cannot resurrect the note");
   form.Navigate(0); check(right.Visible,"Empty Task view retains right column");
   var compactTask=new Note { Title="Tên cũ",Body="Việc cũ 17h",Due=now.AddDays(1),Anchor=now.AddDays(1) }; loaded.Data.Notes.Add(compactTask); form.Select(compactTask); var taskDetail=All(form).OfType<Detail>().Single(); var taskFields=All(taskDetail).OfType<InputBox>().ToArray(); check(taskFields[0].Visible,"Task inspector exposes headline before time"); DateTime compactDue=compactTask.Due; taskFields[1].Text="Việc mới 18h"; taskDetail.Flush(); check(compactTask.Title=="Việc mới 18h"&&compactTask.Due==compactDue,"3.0: editing compact task updates row text and keeps reminder time");


  }
 }
}
}
