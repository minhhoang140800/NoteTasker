using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;
namespace NoteTasker {
static class RedesignTests {
 static IEnumerable<Control> All(Control c) { foreach(Control x in c.Controls) { yield return x; foreach(var y in All(x)) yield return y; } }
 static T Field<T>(object item,string name) { return (T)item.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(item); }
 static void Layout(Control c) { c.CreateControl(); c.PerformLayout(); foreach(Control x in c.Controls) Layout(x); }
 static bool Fits(Control c) { return c.Left>=0&&c.Top>=0&&c.Right<=c.Parent.ClientSize.Width+1&&c.Bottom<=c.Parent.ClientSize.Height+1; }
 public static void Run(Action<bool,string> check,string root,DateTime now) {
  var store=new Store(Path.Combine(root,"redesign")); var pinned=new Note { IsNote=true,Pinned=true,Title="Pinned",Body="Pinned",Created=DateTime.Now.AddDays(-4) }; var old=new Note { IsNote=true,Title="Older",Body="Older",Created=DateTime.Now.AddDays(-3) }; var recent=new Note { IsNote=true,Title="Recent",Body="Recent",Created=DateTime.Now.AddDays(-1) }; var task=TextRules.Parse("Nhắc trước mùng 1 một ngày vào 17h và chuẩn bị những việc cần thiết cho chuyến về quê, mỗi tháng âm",store.Data.Settings,now); store.Data.Notes.AddRange(new[]{pinned,old,recent,task}); store.Save();
  using(var form=Tests.BenchmarkWindow(store)) {
   var list=All(form).OfType<TaskList>().Single(); var month=All(form).OfType<MonthView>().Single(); var tabs=All(form).OfType<WorkspaceTabs>().Single(); var right=Field<Panel>(form,"rightColumn"); var center=Field<Panel>(form,"center");
   form.Navigate(3); check(list.Notes.SequenceEqual(new[]{pinned,recent,old}),"Notes begin newest-first after pinned items"); form.Select(old); var edit=Field<RichNoteForm>(form,"selectedNote"); edit.Editor.Text="Older edited most recently"; edit.Flush(); check(list.Notes.SequenceEqual(new[]{pinned,recent,old})&&old.Updated!=DateTime.MinValue,"Active edited note retains its position after pinned notes");
   var loaded=new Store(store.Root); loaded.Load(); check(loaded.Data.Notes.Single(n=>n.Id==old.Id).Updated==old.Updated,"Last edit timestamp survives restart"); check(SyncCodec.Unpack(SyncCodec.Pack(old)).Updated==old.Updated,"Last edit timestamp is included in sync payload");
   foreach(var size in new[]{new Size(760,500),new Size(900,600),new Size(1160,740),new Size(1440,900)}) foreach(int view in new[]{0,1,3,2}) {
    form.ClientSize=size; form.Navigate(view); if(view==0) form.Select(task); if(view==3) form.Select(recent); Layout(form);
    check(Fits(tabs)&&Fits(center)&&center.ClientSize.Width>180,"Tabs and main viewport fit at "+size+" view "+view);
    check(tabs.TabBounds(0).Left==18&&tabs.TabBounds(1).Right==tabs.Width-18&&Math.Abs(tabs.TabBounds(0).Width-tabs.TabBounds(1).Width)<=1,"Two tabs equally span list width at "+size+" view "+view);
    if(view==1) { check(!right.Visible&&month.Width>form.ClientSize.Width-230,"Calendar uses full workspace at "+size); check(month.Cell(month.WeekRows*7-1).Right==month.Width&&month.Cell(month.WeekRows*7-1).Bottom<=month.Height,"All seven calendar columns fit at "+size); }
    else if(view==3) { check(!right.Visible&&center.Width>form.ClientSize.Width-230,"Notes fill workspace at "+size); } else { check(right.Visible&&Fits(right)&&center.Right<=right.Left,"Detail column fits beside list at "+size+" view "+view); }
    using(var bitmap=new Bitmap(form.Width,form.Height)) form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));
   }
   form.ClientSize=new Size(900,600); form.Navigate(0); form.Select(task); Layout(form); var date=list.DateBounds(task); check(date.Top>50&&date.Right<=list.Width&&date.Bottom<=list.Height,"Long selected task wraps and puts date below text");
   var detail=All(form).OfType<Detail>().Single(); var buttons=All(detail).OfType<Button>().ToArray(); check(buttons.OfType<PinButton>().Count()==1&&!buttons.Any(b=>b.Text=="Ghim"||b.Text=="Pin"),"Task pin is an icon instead of footer button"); foreach(var button in buttons.Where(b=>!(b is PinButton))) check(Fits(button)&&Math.Abs((button.Left+button.Right)-button.Parent.ClientSize.Width)<=2,"Task footer button is centered and fits: "+button.Text);
   var search=All(form).OfType<InputBox>().First(c=>c.Hint=="Tìm kiếm"); search.Text=""; search.Text="e"; check(list.SearchMode&&list.Notes.Any(n=>n.IsNote)&&list.Notes.Any(n=>!n.IsNote),"Global search enables distinct Note/Task glyphs for mixed results"); search.Clear();
   form.Navigate(3); form.Select(recent); form.OpenNote(recent,true); var editors=Field<List<RichNoteForm>>(form,"noteEditors"); var floating=editors.Single(e=>e.TopLevel&&e.Note==recent); var selected=Field<RichNoteForm>(form,"selectedNote"); selected.Editor.SelectAll(); selected.Editor.SelectedText=""; check(selected.Flush(),"Clearing all note text commits deletion without placeholder note"); Application.DoEvents(); check(!store.Data.Notes.Contains(recent)&&!list.Notes.Contains(recent)&&floating.IsDisposed,"Empty-note deletion clears list and all open editors"); loaded.Load(); check(!loaded.Data.Notes.Any(n=>n.Id==recent.Id)&&!loaded.Data.Notes.Any(n=>n.Title=="Ghi chú"),"Empty-note deletion persists and never creates Ghi chú");
   form.Navigate(1); var heading=Field<Label>(form,"heading"); var previous=Field<Button>(form,"previousMonth"); var next=Field<Button>(form,"nextMonth"); check(heading.Text==month.Month.ToString("MM/yyyy")&&heading.Top+heading.Height/2==previous.Top+previous.Height/2&&heading.Top+heading.Height/2==next.Top+next.Height/2,"Month is compact MM/yyyy and aligned with both arrows");
  }
  using(var month=new MonthView { Width=580,Height=400,Month=new DateTime(2026,12,1),Notes=store.Data.Notes }) { for(int i=0;i<month.WeekRows*7;i++) { var solar=month.SolarBounds(i); var lunar=month.LunarBounds(i); check(solar.Top==lunar.Top&&solar.Height==lunar.Height&&solar.Right<=lunar.Left&&month.Cell(i).Contains(lunar),"Lunar/solar bounds align without overlap in cell "+i); } month.Month=new DateTime(2026,8,1); check(month.WeekRows==6,"Six-week calendar month retains every date"); }
  foreach(int size in new[]{16,20,24,28,32,36,40,48,56,64,96,128,256}) check(BrandIcons.Get(size).Size==new Size(size,size),"Native icon frame is exact size "+size);
  var legacyStore=new Store(Path.Combine(root,"legacy-empty")); var legacy=new Note { IsNote=true,Title="Only title",Body="" }; legacyStore.Data.Notes.Add(legacy); legacyStore.Save(); using(var editor=new RichNoteForm(legacyStore,legacy,null,()=>{})) { editor.TitleInput.Clear(); editor.Flush(); check(!legacyStore.Data.Notes.Contains(legacy),"Clearing a legacy title-only note deletes it without placeholder"); }
  using(var popup=new ConfirmPopup("Xóa mục này?")) check(All(popup).OfType<Button>().Count()==2&&!All(popup).Any(c=>c.Text=="Yes"||c.Text=="No"),"Delete confirmation uses localized styled actions");
 }
}
}
