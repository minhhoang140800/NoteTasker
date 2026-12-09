using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
namespace NoteTasker {
static class SyncTests {
 class Server { public long Version; public Dictionary<string,RemoteRow> Rows=new Dictionary<string,RemoteRow>(); public Dictionary<string,byte[]> Images=new Dictionary<string,byte[]>(); }
 class Remote:ISyncRemote {
  public Server Server; public bool Offline; public Action BeforeWrite; public string User="owner"; public string Scope { get { return "test-project|"+User; } }
  RemoteRow Clone(RemoteRow r) { return new RemoteRow { Id=r.Id,Version=r.Version,Payload=r.Payload,Deleted=r.Deleted,Accepted=r.Accepted }; }
  public Task<List<RemoteRow>> Pull(long after) { if(Offline) throw new IOException("offline"); return Task.FromResult(Server.Rows.Where(p=>p.Key.StartsWith(User+":" )&&p.Value.Version>after).Select(p=>Clone(p.Value)).OrderBy(r=>r.Version).Take(200).ToList()); }
  public Task<RemoteRow> Write(string id,long expected,string payload,bool deleted) { if(Offline) throw new IOException("offline"); if(BeforeWrite!=null) { var action=BeforeWrite; BeforeWrite=null; action(); } RemoteRow existing; string key=User+":"+id; Server.Rows.TryGetValue(key,out existing); if(existing!=null&&existing.Version!=expected) { var conflict=Clone(existing); conflict.Accepted=false; return Task.FromResult(conflict); } if(existing==null&&expected!=0) throw new InvalidDataException(); var row=new RemoteRow { Id=id,Version=++Server.Version,Payload=payload,Deleted=deleted,Accepted=true }; Server.Rows[key]=row; return Task.FromResult(Clone(row)); }
  public Task Upload(string name,string path) { if(Offline) throw new IOException(); Server.Images[User+":"+name]=File.ReadAllBytes(path); return Task.FromResult(0); }
  public Task Download(string name,string path) { if(!File.Exists(path)) File.WriteAllBytes(path,Server.Images[User+":"+name]); return Task.FromResult(0); }
 }
 class Handler:HttpMessageHandler {
  public Func<HttpRequestMessage,HttpResponseMessage> Reply; protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel) { return Task.FromResult(Reply(request)); }
 }
 static HttpResponseMessage Response(object obj) { return new HttpResponseMessage(HttpStatusCode.OK) { Content=new StringContent(new JavaScriptSerializer().Serialize(obj),Encoding.UTF8,"application/json") }; }
 static void Cycle(SyncEngine e) { e.Run().GetAwaiter().GetResult(); }
 // 3.0: an item whose image file is missing is skipped and reported; other changes still reach the server.
 public static void Run300(Action<bool,string> check,string temp) {
  var server=new Server(); var store=new Store(Path.Combine(temp,"sync300"));
  using(var engine=new SyncEngine(store,()=>true,()=>{},false)) {
   engine.UseRemoteForTests(new Remote { Server=server });
   var broken=new Note { Title="Ảnh bị mất",IsNote=true,Body="x" }; broken.Images.Add(Guid.NewGuid().ToString("N")+".png"); var fine=new Note { Title="Note bình thường",IsNote=true,Body="y" };
   store.Data.Notes.Add(broken); store.Data.Notes.Add(fine); store.Save(); Cycle(engine);
   check(server.Rows.Keys.Any(k=>k.EndsWith(fine.Id))&&!server.Rows.Keys.Any(k=>k.EndsWith(broken.Id)),"3.0: a missing image skips only its own item; other changes still sync");
   check(engine.Stuck.Count==1&&engine.Stuck[0].Contains("Ảnh bị mất")&&engine.Status.Contains("1"),"3.0: skipped item is named in sync status");
  }
 }
 public static void Benchmark(string directory) {
  Directory.CreateDirectory(directory); var store=new Store(Path.Combine(directory,"data")); var server=new Server(); var remote=new Remote { Server=server };
  for(int i=0;i<1000;i++) store.Data.Notes.Add(new Note { Title="Benchmark "+i,Body="Sync body "+i,Due=DateTime.Today.AddDays(i%30),Anchor=DateTime.Today.AddDays(i%30) });
  using(var engine=new SyncEngine(store,()=>true,()=>{},false)) using(var form=Tests.BenchmarkWindow(store)) {
   engine.UseRemoteForTests(remote); store.Save(); Cycle(engine);
   var c=new SyncCredentials { Url="https://unit.supabase.co",Key="unit",AccessToken="unit",Expires=DateTime.UtcNow.AddHours(1) };
   using(var http=new SupabaseRemote(c,()=>{},new Handler { Reply=r=>Response(new object[0]) })) http.Pull(0).GetAwaiter().GetResult();
   GC.Collect(); GC.WaitForPendingFinalizers(); var process=System.Diagnostics.Process.GetCurrentProcess(); process.Refresh();
   File.WriteAllText(Path.Combine(directory,"benchmark-sync.txt"),"Hidden list UI, 1000 tasks, local sync ledger, 50 simulated uploads, HTTP/JSON adapter initialized: WorkingSet="+(process.WorkingSet64/1048576.0).ToString("F1")+" MiB; Private="+(process.PrivateMemorySize64/1048576.0).ToString("F1")+" MiB. No real account/network or large attachments.");
  }
 }
 public static void Run(Action<bool,string> check,string temp,DateTime now) {
  var previousContext=SynchronizationContext.Current;
  SynchronizationContext.SetSynchronizationContext(null);
  try {
  L.Language="vi"; var p=new Preferences();
  foreach(int weekday in Enumerable.Range(0,7)) foreach(int ordinal in new[]{1,2,3,4,5,-1}) {
   string day=weekday==0?"CN":"T"+(weekday+1); string rule=ordinal==-1?"cuối cùng":"thứ "+ordinal; var note=TextRules.Parse("Việc "+day+" "+rule+" của tháng 17h",p,now);
   check(note.Repeat=="nth-weekday"&&note.MonthOrdinal==ordinal&&note.MonthWeekdays.SequenceEqual(new[]{weekday}),"Parse ordinal "+day+" "+rule);
   DateTime after=now; for(int i=0;i<24;i++) { DateTime date=Schedule.NextMonthWeekday(note,after,17,0); check(date>after&&(int)date.DayOfWeek==weekday&&(ordinal==-1?date.AddDays(7).Month!=date.Month:(date.Day-1)/7+1==ordinal),"Ordinal progression "+day+" #"+ordinal+" month "+i); after=date; }
  }
  var multiple=TextRules.Parse("T2, T3 đầu tiên mỗi tháng 9h",p,now); check(multiple.MonthWeekdays.SequenceEqual(new[]{1,2})&&multiple.Due==new DateTime(2026,11,2,9,0,0)&&Schedule.Next(multiple,multiple.Due)==new DateTime(2026,11,3,9,0,0),"Multiple first weekdays produce sequential occurrences");
  check(TextRules.Parse("ngày t2 thứ 3 của tháng",p,now).MonthWeekdays.SequenceEqual(new[]{1}),"Ordinal thứ 3 is not misread as Tuesday");
  check(TextRules.Parse("thứ Hai thứ ba trong tháng",p,now).MonthOrdinal==3,"Spelled ordinal and trong tháng");
  var fifth=TextRules.Parse("T2 thứ 5 của tháng 9h",p,new DateTime(2026,2,1)); check(fifth.Due==new DateTime(2026,3,30,9,0,0),"Fifth weekday skips a month without that occurrence");
  var migrationStore=new Store(Path.Combine(temp,"migration")); var migrationNote=new Note { Title="Retain headline",Body="Retain body",Pinned=true,Repeat="weekly",Due=now,Anchor=now }; migrationStore.Data.Notes.Add(migrationNote); migrationStore.Data.Sync.Scope=ProjectMigration.OldUrl+"|old-user"; migrationStore.Data.Sync.Cursor=1234; migrationStore.Save();
  new SyncCredentials { Url=ProjectMigration.OldUrl,Email="owner@example.invalid",UserId="old-user" }.Save(migrationStore);
  var targetCredential=new SyncCredentials { Url=AppSyncProject.Url,Email="owner@example.invalid",UserId="new-user" }; bool refused=false; try { ProjectMigration.Prepare(migrationStore,new SyncCredentials { Url=AppSyncProject.Url,Email="other@example.invalid",UserId="other" }); } catch(InvalidOperationException) { refused=true; }
  check(refused&&migrationStore.Data.Sync.Cursor==1234,"Migration refuses a different email without changing original state");
  string beforeMigration=SyncCodec.StateHash(migrationNote); check(ProjectMigration.Prepare(migrationStore,targetCredential),"Old project migrates to the configured Singapore project");
  check(migrationStore.Data.Notes.Count==1&&SyncCodec.StateHash(migrationStore.Data.Notes[0])==beforeMigration,"Migration preserves every local note field");
  check(migrationStore.Data.Sync.Cursor==0&&migrationStore.Data.Sync.Records.Single().Version==0&&migrationStore.Data.Sync.Records.Single().Dirty,"Migration rebases cursor and queues previously synced notes for upload");
  check(Directory.GetFiles(Path.Combine(migrationStore.Root,"server-migration-backups"),"notes.xml",SearchOption.AllDirectories).Length==1&&!ProjectMigration.Prepare(migrationStore,targetCredential),"Migration creates a durable snapshot and does not rerun");
  var server=new Server(); var a=new Store(Path.Combine(temp,"pc-a")); var b=new Store(Path.Combine(temp,"pc-b")); var ra=new Remote { Server=server }; var rb=new Remote { Server=server };
  using(var ea=new SyncEngine(a,()=>true,()=>{},false)) using(var eb=new SyncEngine(b,()=>true,()=>{},false)) {
   ea.UseRemoteForTests(ra); eb.UseRemoteForTests(rb);
   var note=TextRules.Create("note: Nội dung gốc",p,now); a.Data.Notes.Add(note); a.Save(); Cycle(ea); Cycle(eb);
   check(b.Data.Notes.Single().Body==note.Body&&a.Data.Sync.Records.All(r=>!r.Dirty),"Initial two-PC sync and acknowledgement");
   int idleSaves=0; Action observe=()=>idleSaves++; b.Saved+=observe; Cycle(eb); b.Saved-=observe; check(idleSaves==0,"Idle sync does not rewrite the note database");
   note.BodyRtf=@"{\rtf1\ansi\b Heading\b0\par}"; a.Save(); Cycle(ea); Cycle(eb); check(b.Data.Notes.Single().BodyRtf==note.BodyRtf,"Rich note formatting reaches another PC");
   b.Data.Notes.Single().BodyRtf=@"{\rtf1\ansi\i Heading\i0\par}"; b.Save(); Cycle(eb); Cycle(ea); check(note.BodyRtf==b.Data.Notes.Single().BodyRtf,"Formatting-only edit syncs back without changing plain text");
   note.Group="Cá nhân"; a.Save(); Cycle(ea); Cycle(eb); check(b.Data.Notes.Single().Group=="Cá nhân","Note group membership syncs to another PC"); b.Data.Notes.Single().Group="Công việc"; b.Save(); Cycle(eb); Cycle(ea); check(note.Group=="Công việc","Moving a note to another group syncs back");
   note.Updated=DateTime.UtcNow; a.Save(); Cycle(ea); Cycle(eb); check(b.Data.Notes.Single().Updated==note.Updated,"Last-edited ordering timestamp syncs between PCs");
   note.BodyRtf=""; note.Body="Sửa tự động"; a.Save(); Cycle(ea); Cycle(eb); check(b.Data.Notes.Single().Body=="Sửa tự động","Editing note syncs to another PC");
   rb.Offline=true; b.Data.Notes.Single().Body="Sửa khi mất mạng"; b.Save(); Cycle(eb); var reload=new Store(b.Root); reload.Load(); check(reload.Data.Notes.Single().Body=="Sửa khi mất mạng"&&reload.Data.Sync.Records.Any(r=>r.Dirty),"Offline edit survives process restart with durable pending record"); rb.Offline=false; Cycle(eb); Cycle(ea); check(note.Body=="Sửa khi mất mạng","Reconnect uploads offline content");
   note.Body="Nội dung A"; a.Save(); b.Data.Notes.Single().Body="Nội dung B"; b.Save(); Cycle(ea); Cycle(eb); Cycle(ea); check(b.Data.Notes.Any(n=>n.Body=="Nội dung A")&&b.Data.Notes.Any(n=>n.Body=="Nội dung B"&&n.IsNote&&n.Title.Contains("xung đột")),"Concurrent edit preserves both contents as a conflict note");
   int count=b.Data.Notes.Count; Cycle(eb); Cycle(ea); check(b.Data.Notes.Count==count&&a.Data.Notes.Count==count,"Repeated sync is idempotent");
   var originalB=b.Data.Notes.Single(n=>n.Id==note.Id); b.Data.Notes.Remove(originalB); b.Save(); Cycle(eb); Cycle(ea); check(!a.Data.Notes.Any(n=>n.Id==note.Id),"Deletion syncs without resurrecting original");
   var extra=TextRules.Create("task: Việc cần làm",p,now); a.Data.Notes.Add(extra); a.Save(); ra.BeforeWrite=()=>{ extra.Title="Sửa trong khi đang gửi"; a.Save(); }; Cycle(ea); check(a.Data.Sync.Records.Single(r=>r.Id==extra.Id).Dirty,"Local edit during an in-flight write stays pending"); Cycle(ea); Cycle(eb); check(b.Data.Notes.Single(n=>n.Id==extra.Id).Title==extra.Title,"In-flight edit delivered on following sync");
   string image=Guid.NewGuid().ToString("N")+".png"; using(var bitmap=new Bitmap(12,10)) bitmap.Save(a.ImagePath(image),System.Drawing.Imaging.ImageFormat.Png); extra.Images.Add(image); a.Save(); Cycle(ea); Cycle(eb); check(File.Exists(b.ImagePath(image))&&File.ReadAllBytes(a.ImagePath(image)).SequenceEqual(File.ReadAllBytes(b.ImagePath(image))),"Attachment uploaded and downloaded intact");
   extra.Notified=true; a.Save(); check(!a.Data.Sync.Records.Single(r=>r.Id==extra.Id).Dirty,"Per-device notification does not create a sync write");
   var other=new Store(Path.Combine(temp,"other-account")); using(var e=new SyncEngine(other,()=>true,()=>{},false)) { e.UseRemoteForTests(new Remote { Server=server,User="other" }); Cycle(e); check(other.Data.Notes.Count==0,"Simulated remote isolates different user accounts"); }
   bool blocked=false; try { ea.UseRemoteForTests(new Remote { Server=server,User="other" }); } catch(InvalidOperationException) { blocked=true; } check(blocked&&ea.Enabled,"Data folder refuses accidental account switching");
   var doomed=b.Data.Notes.Single(n=>n.Id==extra.Id); doomed.Body="Không được mất khi máy kia xóa"; b.Save(); a.Data.Notes.Remove(extra); a.Save(); Cycle(ea); Cycle(eb); check(!b.Data.Notes.Any(n=>n.Id==extra.Id)&&b.Data.Notes.Any(n=>n.Body==doomed.Body&&n.IsNote==doomed.IsNote),"3.0: concurrent remote deletion retains unsent local edit with its original type");
  }
  var delayed=new Store(Path.Combine(temp,"many")); using(var engine=new SyncEngine(delayed,()=>true,()=>{},false)) { engine.UseRemoteForTests(new Remote { Server=server }); for(int i=0;i<210;i++) server.Rows["owner:"+SyncCodec.StableId("page"+i)]=new RemoteRow { Id=SyncCodec.StableId("page"+i),Version=++server.Version,Payload=SyncCodec.Pack(new Note { Id=SyncCodec.StableId("page"+i),IsNote=true,Title="Page"+i }) }; Cycle(engine); check(delayed.Data.Notes.Count>=210&&delayed.Data.Sync.Cursor==server.Version,"Incremental pull paginates beyond 200 items"); }
  var sharedTask=TextRules.Parse("T2 mỗi tuần 9h",p,now); var db1=new Database(); var db2=new Database(); db1.Notes.Add(sharedTask); var counterpart=SyncCodec.Unpack(SyncCodec.Pack(sharedTask)); db2.Notes.Add(counterpart); Schedule.Complete(db1,sharedTask,sharedTask.Due); Schedule.Complete(db2,counterpart,counterpart.Due); check(db1.Notes.Single(n=>n.Done).Id==db2.Notes.Single(n=>n.Done).Id,"Same recurring occurrence completed on two PCs uses one history ID");
  var snooze=new Database(); var sn=new Note { Due=now,Anchor=now }; snooze.Notes.Add(sn); Schedule.CollectDue(snooze,now,1); sn.SnoozeUntil=now.AddMinutes(10); check(Schedule.CollectDue(snooze,now.AddMinutes(9),1).Count==0&&Schedule.CollectDue(snooze,now.AddMinutes(10),1).Count==1&&Schedule.CollectDue(snooze,now.AddMinutes(11),1).Count==0,"Snooze timestamp delivers once per device without clearing shared deadline");
  var cred=new SyncCredentials { Url="https://test.supabase.co",Key="sb_publishable_test_for_unit_tests",UserId="user",Email="test@example.invalid",AccessToken="test-token",RefreshToken="test-refresh",Expires=DateTime.UtcNow.AddHours(1) }; cred.Save(a); check(SyncCredentials.Load(a).RefreshToken=="test-refresh"&&!Encoding.UTF8.GetString(File.ReadAllBytes(SyncCredentials.FilePath(a))).Contains("test-refresh"),"Credentials encrypted with Windows DPAPI");
  check(SupabaseRemote.PublicKey("sb_publishable_abcdefghijklmnopqrstuvwxyz")&&!SupabaseRemote.PublicKey("sb_secret_abcdefghijklmnopqrstuvwxyz"),"App rejects Supabase secret keys"); bool unsafeUrl=false; try { SupabaseRemote.ValidUrl("http://example.com"); } catch(FormatException) { unsafeUrl=true; } check(unsafeUrl,"Credentials require HTTPS project origin");
  var wire=new Note { Title="Wire",IsNote=true }; int requests=0; var handler=new Handler { Reply=request=> { requests++; if(request.RequestUri.AbsolutePath=="/rest/v1/notetasker_items") { check(request.Headers.Authorization.Parameter=="test-token"&&request.Headers.Contains("apikey"),"REST request includes user bearer and public key"); return Response(new[]{new { id=wire.Id,version=1,payload=SyncCodec.Pack(wire),deleted=false }}); } if(request.RequestUri.AbsolutePath=="/rest/v1/rpc/notetasker_write") { var body=request.Content.ReadAsStringAsync().Result; check(body.Contains("p_expected")&&body.Contains("p_deleted"),"REST write sends CAS revision and tombstone"); return Response(new { accepted=true,id=wire.Id,version=2,payload=SyncCodec.Pack(wire),deleted=false }); } throw new Exception("Unexpected HTTP path"); } };
  using(var http=new SupabaseRemote(cred,()=>{},handler)) { check(http.Pull(0).GetAwaiter().GetResult().Single().Id==wire.Id,"HTTP adapter reads changes"); check(http.Write(wire.Id,1,SyncCodec.Pack(wire),false).GetAwaiter().GetResult().Accepted,"HTTP adapter reads CAS acknowledgement"); } check(requests==2,"HTTP adapter exercised without external account");
  cred.Expires=DateTime.UtcNow.AddMinutes(-1); int refreshed=0;
  using(var http=new SupabaseRemote(cred,()=>refreshed++,new Handler { Reply=request=> { if(request.RequestUri.AbsolutePath=="/auth/v1/token") { check(request.Headers.Authorization==null&&request.RequestUri.Query.Contains("refresh_token"),"Token refresh uses refresh endpoint without expired bearer"); return Response(new { access_token="renewed-unit-token",refresh_token="renewed-unit-refresh",expires_in=3600,user=new { id="user" } }); } check(request.Headers.Authorization.Parameter=="renewed-unit-token","Refreshed bearer used for data request"); return Response(new object[0]); } })) http.Pull(0).GetAwaiter().GetResult();
  check(refreshed==1&&cred.RefreshToken=="renewed-unit-refresh"&&cred.Expires>DateTime.UtcNow.AddMinutes(50),"Token rotation persists renewed session");
  string sourceDir=Path.Combine(temp,"sticky-source"); Directory.CreateDirectory(sourceDir); Directory.CreateDirectory(Path.Combine(sourceDir,"media")); string source=Path.Combine(sourceDir,"plum.sqlite"); string png=Path.Combine(sourceDir,"media","picture.png"); using(var bitmap=new Bitmap(10,10)) bitmap.Save(png,System.Drawing.Imaging.ImageFormat.Png);
  string asset=Guid.NewGuid().ToString("N")+".png",download=Path.Combine(sourceDir,"download.png");
  using(var http=new SupabaseRemote(cred,()=>{},new Handler { Reply=request=> { if(request.Method==HttpMethod.Post) { check(request.RequestUri.AbsolutePath=="/storage/v1/object/notetasker/user/"+asset&&request.Headers.Contains("x-upsert"),"Image upload uses account folder in private bucket"); return Response(new { }); } check(request.RequestUri.AbsolutePath=="/storage/v1/object/authenticated/notetasker/user/"+asset,"Image download uses authenticated storage path"); return new HttpResponseMessage(HttpStatusCode.OK) { Content=new ByteArrayContent(File.ReadAllBytes(png)) }; } })) { http.Upload(asset,png).GetAwaiter().GetResult(); http.Download(asset,download).GetAwaiter().GetResult(); }
  check(File.ReadAllBytes(download).SequenceEqual(File.ReadAllBytes(png)),"HTTP attachment download remains intact");
  using(var sqlite=new StickySqlite(source,false)) { sqlite.Query("PRAGMA journal_mode=WAL"); sqlite.Query("CREATE TABLE Note(Id TEXT,Text TEXT,IsDeleted INTEGER)"); sqlite.Query("CREATE TABLE Media(NoteId TEXT,LocalFileRelativePath TEXT)"); sqlite.Query("INSERT INTO Note VALUES('one','\\id=abc First line\nSecond line',0)"); sqlite.Query("INSERT INTO Note VALUES('deleted','Should not import',1)"); sqlite.Query("INSERT INTO Media VALUES('one','media/picture.png')"); sqlite.Query("INSERT INTO Media VALUES('one','../outside.png')"); var target=new Store(Path.Combine(temp,"import-target")); var plan=StickyImport.Read(source,target); check(plan.Items.Count==1&&plan.Items[0].Note.Body.Contains("Second line")&&plan.Items[0].Images.Count==1&&plan.MissingImages==1,"Sticky SQLite live-WAL snapshot reads text/images and rejects traversal"); check(File.Exists(Path.Combine(plan.BackupDirectory,"source.sqlite")),"Sticky source backed up with SQLite backup API"); check(StickyImport.Commit(plan,plan.Items,target)==1&&target.Data.Notes.Single().IsNote&&File.Exists(target.ImagePath(target.Data.Notes.Single().Images.Single())),"Imported Sticky note and image persist"); check(StickyImport.Commit(plan,plan.Items,target)==0,"Reimport same source is deduplicated"); check(sqlite.Query("SELECT * FROM Note").Count==2,"Original Sticky Notes database remains intact"); }
  var emptyServer=new Server(); var emptyA=new Store(Path.Combine(temp,"empty-a")); var emptyB=new Store(Path.Combine(temp,"empty-b"));
  using(var ea=new SyncEngine(emptyA,()=>true,()=>{},false)) using(var eb=new SyncEngine(emptyB,()=>true,()=>{},false)) { ea.UseRemoteForTests(new Remote { Server=emptyServer }); eb.UseRemoteForTests(new Remote { Server=emptyServer }); var blankable=new Note { IsNote=true,Title="Clear me",Body="Clear me" }; emptyA.Data.Notes.Add(blankable); emptyA.Save(); Cycle(ea); Cycle(eb); using(var editor=new RichNoteForm(emptyA,blankable,null,()=>{})) { editor.Editor.Clear(); editor.Flush(); } Cycle(ea); Cycle(eb); check(!emptyA.Data.Notes.Any(n=>n.Id==blankable.Id)&&!emptyB.Data.Notes.Any(n=>n.Id==blankable.Id),"Clearing all note text syncs deletion rather than a placeholder note"); }
  string csv=Path.Combine(sourceDir,"notes.csv"); File.WriteAllText(csv,"Subject,Body\r\n\"Tiêu đề, có phẩy\",\"Dòng 1\r\nDòng 2 có \"\"trích dẫn\"\"\"\r\n",Encoding.UTF8); var csvTarget=new Store(Path.Combine(temp,"csv-target")); var csvPlan=StickyImport.Read(csv,csvTarget); check(csvPlan.Items.Single().Note.Title=="Tiêu đề, có phẩy"&&csvPlan.Items.Single().Note.Body.Contains("Dòng 2 có \"trích dẫn\""),"CSV quoted commas, multiline and escaped quotes"); check(StickyImport.Commit(csvPlan,csvPlan.Items,csvTarget)==1,"CSV notes import");
  var rows=StickyImport.Csv(new StringReader("Subject,Body\r\nX,=2+2")).ToList(); check(rows.Last()[1]=="=2+2","Imported text is data, not executed formulas or instructions");
  check(StickyImport.Plain(@"\id=abc Test")=="Test"&&StickyImport.Plain("<p>Hello<br>World</p>").Contains("World"),"Sticky formatting cleanup preserves text");
  bool malformed=false; try { StickyImport.Csv(new StringReader("\"unclosed")).ToList(); } catch(InvalidDataException) { malformed=true; } check(malformed,"Malformed CSV refused instead of silent truncation");
  var undoServer=new Server();var undoRemoteA=new Remote{Server=undoServer};var undoRemoteB=new Remote{Server=undoServer};var undoStoreA=new Store(Path.Combine(temp,"undo-network-a"));var undoStoreB=new Store(Path.Combine(temp,"undo-network-b"));var undoTask=new Note{Title="Undo while delete uploads",Body="Keep complete content",Due=DateTime.Now.AddDays(1),Anchor=DateTime.Now.AddDays(1),Repeat="weekly",ReminderMinutes=15};undoStoreA.Data.Notes.Add(undoTask);
  using(var undoA=new SyncEngine(undoStoreA,()=>true,()=>{},false))using(var undoB=new SyncEngine(undoStoreB,()=>true,()=>{},false)){undoA.UseRemoteForTests(undoRemoteA);undoB.UseRemoteForTests(undoRemoteB);undoStoreA.Save();Cycle(undoA);Cycle(undoB);DeleteJournal.Delete(undoStoreA,new[]{undoTask});undoRemoteA.BeforeWrite=()=>DeleteJournal.Restore(undoStoreA,DateTime.UtcNow);Cycle(undoA);check(undoStoreA.Data.Notes.Any(n=>n.Id==undoTask.Id)&&undoStoreA.Data.Sync.Records.Single(r=>r.Id==undoTask.Id).Dirty,"In-flight deletion acknowledgement cannot erase an undo");Cycle(undoA);Cycle(undoB);check(undoStoreB.Data.Notes.Count==1&&undoStoreB.Data.Notes[0].Id==undoTask.Id&&undoStoreB.Data.Notes[0].Repeat=="weekly"&&undoStoreB.Data.Notes[0].Body==undoTask.Body,"Undo after delete upload restores same item on another device");}
  } finally { SynchronizationContext.SetSynchronizationContext(previousContext); }
 }
}
}
