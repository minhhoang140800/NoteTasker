using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Script.Serialization;
using System.Xml;
using System.Xml.Serialization;
using System.Windows.Forms;
namespace NoteTasker {
public class SyncRecord { public string Id="",BaseHash="",Pending=""; public long Version; public bool Dirty,Deleted,BaseDeleted; [XmlIgnore] public string PendingHash=""; }
public class SyncBook { public string Scope=""; public long Cursor; public List<SyncRecord> Records=new List<SyncRecord>(); }
public static class SyncCodec {
 static readonly XmlSerializer serializer=new XmlSerializer(typeof(Note));
 public static string StableId(string text) { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text)),0,16).Replace("-","").ToLowerInvariant(); }
 public static string Hash(string text) { using(var sha=SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text))); }
 public static string Pack(Note n) { var copy=n.Copy(); copy.Id=n.Id; copy.Notified=false; copy.LastOccurrence=DateTime.MinValue; copy.LastSnooze=DateTime.MinValue; copy.LastReminderAt=DateTime.MinValue; copy.MissedRepeated=false; using(var w=new StringWriter(System.Globalization.CultureInfo.InvariantCulture)) { serializer.Serialize(w,copy); return w.ToString(); } }
 public static string StateHash(Note n) {
  var parts=new List<string>{n.Id,n.Title,n.Body,n.Repeat,n.Due.Ticks.ToString(),n.Anchor.Ticks.ToString(),n.Created.Ticks.ToString(),n.CompletedAt.Ticks.ToString(),n.Done.ToString(),n.IsNote.ToString(),n.Pinned.ToString(),n.MonthWeekday.ToString(),n.MonthOrdinal.ToString(),n.SnoozeUntil.Ticks.ToString(),n.LunarDay.ToString(),n.LunarMonth.ToString(),n.BeforeDays.ToString(),n.ReminderMinutes.ToString(),n.IncludeLeap.ToString(),string.Join(",",n.MonthWeekdays),string.Join(",",n.Images)};
  if(!n.RetryMissed) parts.Add("retry-missed-off-v1"); if(!string.IsNullOrEmpty(n.BodyRtf)) { parts.Add("rtf-v1"); parts.Add(n.BodyRtf); } if(!string.IsNullOrEmpty(n.Group)) { parts.Add("group-v1"); parts.Add(n.Group); } if(n.Updated!=DateTime.MinValue) { parts.Add("updated-v1"); parts.Add(n.Updated.Ticks.ToString()); } if(n.TitleExplicit) parts.Add("explicit-title-v1"); if(n.ManualOrder!=0) { parts.Add("manual-order-v1"); parts.Add(n.ManualOrder.ToString(System.Globalization.CultureInfo.InvariantCulture)); } var b=new StringBuilder(); foreach(string text in parts) b.Append(text.Length).Append(':').Append(text); return Hash(b.ToString());
 }
 public static Note Unpack(string payload) { if(payload==null||payload.Length>1100000) throw new InvalidDataException("Payload too large"); using(var reader=XmlReader.Create(new StringReader(payload),new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=1100000 })) return (Note)serializer.Deserialize(reader); }
 public static bool SafeId(string id) { return System.Text.RegularExpressions.Regex.IsMatch(id??"",@"\A[a-f0-9]{32}\z"); }
 public static bool SafeImage(string file) { return System.Text.RegularExpressions.Regex.IsMatch(file??"",@"\A[a-f0-9]{32}\.png\z"); }
 public static void Validate(RemoteRow row) { if(!SafeId(row.Id)||row.Version<=0) throw new InvalidDataException("Invalid sync item"); if(row.Deleted) return; var n=Unpack(row.Payload); if(n.Id!=row.Id||n.Images.Count>100||n.Images.Any(i=>!SafeImage(i))||n.MonthWeekdays.Any(d=>d<0||d>6)) throw new InvalidDataException("Invalid sync payload"); }
}
public static class SyncTracker {
 public static void Track(Database data) {
  var book=data.Sync; var records=book.Records.ToDictionary(r=>r.Id); var ids=new HashSet<string>();
  foreach(var n in data.Notes) { if(!ids.Add(n.Id)) throw new InvalidDataException("Duplicate item id"); SyncRecord r; if(!records.TryGetValue(n.Id,out r)) { r=new SyncRecord { Id=n.Id }; book.Records.Add(r); records[n.Id]=r; } string hash=SyncCodec.StateHash(n); r.Deleted=false; r.Dirty=r.BaseDeleted||hash!=r.BaseHash; if(r.Dirty) { if(r.PendingHash!=hash||r.Pending=="") r.Pending=SyncCodec.Pack(n); r.PendingHash=hash; } else { r.Pending=""; r.PendingHash=""; } }
  foreach(var r in book.Records) if(!ids.Contains(r.Id)) { r.Deleted=true; r.Dirty=!r.BaseDeleted; r.Pending=""; }
 }
}
public class RemoteRow { public string Id,Payload=""; public long Version; public bool Deleted,Accepted; }
public interface ISyncRemote {
 string Scope { get; }
 Task<List<RemoteRow>> Pull(long after);
 Task<RemoteRow> Write(string id,long expected,string payload,bool deleted);
 Task Upload(string name,string localPath);
 Task Download(string name,string localPath);
}
public class SyncCredentials {
 public string Url="",Key="",UserId="",Email="",AccessToken="",RefreshToken=""; public DateTime Expires;
 public static string FilePath(Store store) { return Path.Combine(store.Root,"sync.credentials"); }
 public void Save(Store store) { using(var stream=new MemoryStream()) { new XmlSerializer(typeof(SyncCredentials)).Serialize(stream,this); var cipher=ProtectedData.Protect(stream.ToArray(),Encoding.UTF8.GetBytes("NoteTasker.Sync.1"),DataProtectionScope.CurrentUser); string path=FilePath(store); File.WriteAllBytes(path+".tmp",cipher); if(File.Exists(path)) File.Replace(path+".tmp",path,null); else File.Move(path+".tmp",path); } }
 public static SyncCredentials Load(Store store) { if(!File.Exists(FilePath(store))) return null; var bytes=ProtectedData.Unprotect(File.ReadAllBytes(FilePath(store)),Encoding.UTF8.GetBytes("NoteTasker.Sync.1"),DataProtectionScope.CurrentUser); using(var stream=new MemoryStream(bytes)) return (SyncCredentials)new XmlSerializer(typeof(SyncCredentials)).Deserialize(stream); }
}
public class SyncHttpException:Exception { public int Code; public SyncHttpException(int code):base("HTTP "+code) { Code=code; } }
public class SupabaseRemote:ISyncRemote,IDisposable {
 readonly HttpClient client; readonly SyncCredentials credentials; readonly Action persist; readonly HashSet<string> uploaded=new HashSet<string>(); int pullLimit=200; bool disposed;
 static readonly JavaScriptSerializer json=new JavaScriptSerializer { MaxJsonLength=5000000 };
 public string Scope { get { return credentials.Url+"|"+credentials.UserId; } }
 public static string ValidUrl(string url) { Uri uri; if(!Uri.TryCreate(url.Trim().TrimEnd('/'),UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.Host.EndsWith(".supabase.co",StringComparison.OrdinalIgnoreCase)||uri.UserInfo!=""||uri.AbsolutePath!="/"||uri.Query!=""||uri.Fragment!=""||!uri.IsDefaultPort) throw new FormatException(L.Language=="en"?"Use your HTTPS Supabase project URL.":"Nhập Project URL dạng https://xxx.supabase.co."); return uri.GetLeftPart(UriPartial.Authority); }
 public static bool PublicKey(string key) { if(key.StartsWith("sb_publishable_")) return key.Length>25; try { var part=key.Split('.')[1].Replace('-','+').Replace('_','/'); part=part.PadRight((part.Length+3)/4*4,'='); var obj=json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(Convert.FromBase64String(part))); return Convert.ToString(obj["role"])=="anon"; } catch { return false; } }
 public SupabaseRemote(SyncCredentials c,Action save,HttpMessageHandler handler=null) { credentials=c; persist=save; ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12; client=new HttpClient(handler??new HttpClientHandler { AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate }); client.Timeout=TimeSpan.FromSeconds(25); client.MaxResponseContentBufferSize=5000000; }
 public static async Task<SyncCredentials> Login(string url,string key,string email,string password) {
  var c=new SyncCredentials { Url=ValidUrl(url),Key=key.Trim(),Email=email.Trim() }; if(!PublicKey(c.Key)) throw new FormatException(L.Language=="en"?"Use a publishable / anon key, never a secret / service_role key.":"Chỉ dùng Publishable / anon key; không dùng secret / service_role key.");
  using(var remote=new SupabaseRemote(c,()=>{})) { var obj=await remote.Request("POST","/auth/v1/token?grant_type=password",new Dictionary<string,object>{{"email",c.Email},{"password",password}},false); remote.Token(obj); } return c;
 }
 public static async Task<bool> Register(string url,string key,string email,string password) { var c=new SyncCredentials { Url=ValidUrl(url),Key=key }; if(!PublicKey(key)) throw new FormatException(); using(var remote=new SupabaseRemote(c,()=>{})) { var result=await remote.Request("POST","/auth/v1/signup",new Dictionary<string,object>{{"email",email.Trim()},{"password",password}},false); return !result.ContainsKey("access_token"); } }
 void Token(Dictionary<string,object> obj) { if(disposed) throw new TaskCanceledException(); credentials.AccessToken=Convert.ToString(obj["access_token"]); credentials.RefreshToken=Convert.ToString(obj["refresh_token"]); credentials.Expires=DateTime.UtcNow.AddSeconds(Convert.ToDouble(obj["expires_in"])); var user=(Dictionary<string,object>)obj["user"]; credentials.UserId=Convert.ToString(user["id"]); if(persist!=null) persist(); }
 readonly System.Threading.SemaphoreSlim tokenGate=new System.Threading.SemaphoreSlim(1,1);
 async Task EnsureToken() { if(credentials.Expires>DateTime.UtcNow.AddSeconds(60)) return; await tokenGate.WaitAsync(); try { if(credentials.Expires>DateTime.UtcNow.AddSeconds(60)) return; var result=await Request("POST","/auth/v1/token?grant_type=refresh_token",new Dictionary<string,object>{{"refresh_token",credentials.RefreshToken}},false); Token(result); } finally { tokenGate.Release(); } }
 HttpRequestMessage Message(string method,string path,bool auth) { var message=new HttpRequestMessage(new HttpMethod(method),credentials.Url+path); message.Headers.Add("apikey",credentials.Key); if(auth) message.Headers.Authorization=new AuthenticationHeaderValue("Bearer",credentials.AccessToken); return message; }
 async Task<string> ReadLimited(HttpResponseMessage response) { using(var stream=await response.Content.ReadAsStreamAsync()) using(var result=new MemoryStream()) { byte[] buffer=new byte[8192]; int count; while((count=await stream.ReadAsync(buffer,0,buffer.Length))>0) { if(result.Length+count>5000000) throw new InvalidDataException("Response too large"); result.Write(buffer,0,count); } return Encoding.UTF8.GetString(result.ToArray()); } }
 async Task<Dictionary<string,object>> Request(string method,string path,object body,bool auth) { if(auth) await EnsureToken(); using(var message=Message(method,path,auth)) { if(body!=null) message.Content=new StringContent(json.Serialize(body),Encoding.UTF8,"application/json"); using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead)) { if(!response.IsSuccessStatusCode) throw new SyncHttpException((int)response.StatusCode); return json.Deserialize<Dictionary<string,object>>(await ReadLimited(response)); } } }
 static RemoteRow Row(Dictionary<string,object> o) { return new RemoteRow { Id=Convert.ToString(o["id"]),Version=Convert.ToInt64(o["version"]),Payload=o["payload"]==null?"":Convert.ToString(o["payload"]),Deleted=Convert.ToBoolean(o["deleted"]),Accepted=o.ContainsKey("accepted")&&Convert.ToBoolean(o["accepted"]) }; }
 public async Task<List<RemoteRow>> Pull(long after) {
  await EnsureToken(); for(;;) { try { using(var message=Message("GET","/rest/v1/notetasker_items?select=id,version,payload,deleted&version=gt."+after+"&order=version.asc&limit="+pullLimit,true)) using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead)) { if(!response.IsSuccessStatusCode) throw new SyncHttpException((int)response.StatusCode); var objects=json.Deserialize<List<Dictionary<string,object>>>(await ReadLimited(response)); return objects.Select(Row).ToList(); } } catch(InvalidDataException) { if(pullLimit<=1) throw; pullLimit=Math.Max(1,pullLimit/2); } }
 }

 public async Task<RemoteRow> Write(string id,long expected,string payload,bool deleted) { if(Encoding.UTF8.GetByteCount(payload)>1000000) throw new InvalidDataException("Item exceeds 1 MB sync limit"); return Row(await Request("POST","/rest/v1/rpc/notetasker_write",new Dictionary<string,object>{{"p_id",id},{"p_expected",expected},{"p_payload",payload},{"p_deleted",deleted}},true)); }
 string Asset(string name,bool download) { if(!SyncCodec.SafeImage(name)) throw new InvalidDataException("Invalid image name"); return "/storage/v1/object/"+(download?"authenticated/":"")+"notetasker/"+credentials.UserId+"/"+name; }
 public async Task Upload(string name,string localPath) { if(uploaded.Contains(name)) return; if(!File.Exists(localPath)) throw new FileNotFoundException("Missing attachment"); if(new FileInfo(localPath).Length>25*1024*1024) throw new InvalidDataException("Attachment exceeds 25 MB"); await EnsureToken(); using(var stream=File.OpenRead(localPath)) using(var message=Message("POST",Asset(name,false),true)) { message.Headers.Add("x-upsert","true"); message.Content=new StreamContent(stream); message.Content.Headers.ContentType=new MediaTypeHeaderValue("image/png"); using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead)) if(!response.IsSuccessStatusCode) throw new SyncHttpException((int)response.StatusCode); } uploaded.Add(name); }
 public async Task<byte[]> ReadRelease(string name) { if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"\A(?:latest\.json|NoteTasker-\d+\.\d+\.\d+\.exe)\z")) throw new InvalidDataException("Invalid release path"); await EnsureToken(); using(var message=Message("GET","/storage/v1/object/authenticated/notetasker-releases/windows/"+name,true)) using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead)) { if(!response.IsSuccessStatusCode) throw new SyncHttpException((int)response.StatusCode); using(var input=await response.Content.ReadAsStreamAsync()) using(var output=new MemoryStream()) { byte[] buffer=new byte[32768]; int count; while((count=await input.ReadAsync(buffer,0,buffer.Length))>0) { if(output.Length+count>10000000) throw new InvalidDataException("Release too large"); output.Write(buffer,0,count); } return output.ToArray(); } } }
 public async Task Download(string name,string localPath) { if(File.Exists(localPath)) return; await EnsureToken(); string temp=localPath+".download"; try { using(var message=Message("GET",Asset(name,true),true)) using(var response=await client.SendAsync(message,HttpCompletionOption.ResponseHeadersRead)) { if(!response.IsSuccessStatusCode) throw new SyncHttpException((int)response.StatusCode); using(var input=await response.Content.ReadAsStreamAsync()) using(var output=File.Create(temp)) { byte[] buffer=new byte[32768]; int count; long total=0; while((count=await input.ReadAsync(buffer,0,buffer.Length))>0) { total+=count; if(total>25*1024*1024) throw new InvalidDataException("Attachment exceeds 25 MB"); await output.WriteAsync(buffer,0,count); } } } using(var image=System.Drawing.Image.FromFile(temp)) { if(image.Width<1||image.Height<1) throw new InvalidDataException("Invalid image"); } if(!File.Exists(localPath)) File.Move(temp,localPath); } finally { if(File.Exists(temp)) File.Delete(temp); } }
 public void Dispose() { disposed=true; client.Dispose(); }
}
public static class ProjectMigration {
 public const string OldUrl="https://nwfsbggwvfunmrsumpsa.supabase.co";
 public static bool Needed(Store store) { return store.Data.Sync.Scope.StartsWith(OldUrl+"|",StringComparison.OrdinalIgnoreCase); }
 public static bool Prepare(Store store,SyncCredentials target) {
  if(!Needed(store)||target.Url!=AppSyncProject.Url) return false;
  var previous=SyncCredentials.Load(store);
  if(previous==null||!string.Equals(previous.Email.Trim(),target.Email.Trim(),StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Đăng nhập cùng email cũ để chuyển dữ liệu sang máy chủ mới.");
  string backup=Path.Combine(store.Root,"server-migration-backups",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(backup);
  foreach(string file in new[]{"notes.xml","notes.xml.bak","sync.credentials"}) { string source=Path.Combine(store.Root,file); if(File.Exists(source)) File.Copy(source,Path.Combine(backup,file)); }
  string images=Path.Combine(store.Root,"images"); if(Directory.Exists(images)) foreach(string file in Directory.GetFiles(images,"*",SearchOption.AllDirectories)) { string dest=Path.Combine(backup,"images",file.Substring(images.Length+1)); Directory.CreateDirectory(Path.GetDirectoryName(dest)); File.Copy(file,dest); }
  var old=store.Data.Sync;
  try { store.Data.Sync=new SyncBook { Scope=target.Url+"|"+target.UserId }; SyncTracker.Track(store.Data); store.Save(); }
  catch { store.Data.Sync=old; throw; }
  store.Log("sync.project_migrated"); return true;
 }
}
public class SyncEngine:IDisposable {
 readonly Store store; readonly Func<bool> flush; readonly Action changed; readonly Timer timer; ISyncRemote remote; bool busy,disposed; DateTime next=DateTime.MaxValue; int generation; public string Status=""; public event Action StatusChanged; public readonly List<string> Stuck=new List<string>(); int applied;
 public Store StoreForUi { get { return store; } }
 public Task<byte[]> ReadRelease(string name) { var connection=remote as SupabaseRemote; if(connection==null)throw new InvalidOperationException("Sign in to check updates");return connection.ReadRelease(name); }
 public bool Enabled { get { return remote!=null; } } public bool Busy { get { return busy; } }
 public SyncEngine(Store st,Func<bool> saveEditors,Action onChanged,bool start) { store=st; flush=saveEditors; changed=onChanged; store.Saved+=Saved; timer=new Timer { Interval=500 }; timer.Tick+=async(s,e)=>{ if(!busy&&DateTime.UtcNow>=next) await Run(); }; try { var credentials=SyncCredentials.Load(store); if(credentials!=null&&!ProjectMigration.Needed(store)) { Bind(new SupabaseRemote(credentials,()=>credentials.Save(store))); Status=Text("Chờ đồng bộ","Waiting to sync"); } else Status=ProjectMigration.Needed(store)?Text("Đăng nhập cùng email để chuyển máy chủ mới; dữ liệu đã giữ nguyên","Sign in with the same email to migrate; local data is retained"):Text("Đồng bộ đang tắt","Sync is off"); } catch { Status=Text("Đăng nhập lại để đồng bộ","Sign in again to sync"); } if(start) timer.Start(); }
 static string Text(string vi,string en) { return L.Language=="en"?en:vi; }
 void SetStatus(string value) { Status=value; if(StatusChanged!=null) StatusChanged(); }
 void Saved() { if(!busy&&Enabled) next=DateTime.UtcNow.AddSeconds(1); }
 void Bind(ISyncRemote value) { if(store.Data.Sync.Scope!=""&&store.Data.Sync.Scope!=value.Scope) throw new InvalidOperationException(Text("Dữ liệu thuộc tài khoản khác. Hãy dùng thư mục app riêng.","This data belongs to another account. Use a separate app folder.")); bool newScope=store.Data.Sync.Scope!=value.Scope; store.Data.Sync.Scope=value.Scope; if(newScope) store.Save(); var old=remote as IDisposable; if(old!=null) old.Dispose(); remote=value; generation++; next=DateTime.UtcNow; }
 public async Task Connect(string url,string key,string email,string password) { var credentials=await SupabaseRemote.Login(url,key,email,password); var instance=new SupabaseRemote(credentials,()=>credentials.Save(store)); try { ProjectMigration.Prepare(store,credentials); Bind(instance); store.Save(); credentials.Save(store); } catch { instance.Dispose(); if(object.ReferenceEquals(remote,instance)) remote=null; throw; } SetStatus(Text("Đã kết nối; đang đồng bộ","Connected; syncing")); await Run(); }
 public void UseRemoteForTests(ISyncRemote value) { Bind(value); }
 public void Disconnect() { generation++; var old=remote as IDisposable; remote=null; if(old!=null) old.Dispose(); next=DateTime.MaxValue; if(File.Exists(SyncCredentials.FilePath(store))) File.Delete(SyncCredentials.FilePath(store)); SetStatus(Text("Đồng bộ đang tắt","Sync is off")); }
 public void Apply(RemoteRow row) {
  SyncCodec.Validate(row); var book=store.Data.Sync; var record=book.Records.FirstOrDefault(r=>r.Id==row.Id); if(record!=null&&row.Version<=record.Version) return;
  Note local=store.Data.Notes.FirstOrDefault(n=>n.Id==row.Id); string localPayload=local==null?"":SyncCodec.Pack(local); string hash=row.Deleted?"":SyncCodec.StateHash(SyncCodec.Unpack(row.Payload));
  bool dirty=record!=null&&record.Dirty; bool same=(local==null&&row.Deleted)||(local!=null&&!row.Deleted&&SyncCodec.StateHash(local)==hash);
  Note incoming=row.Deleted?null:SyncCodec.Unpack(row.Payload);
  bool sameHistory=local!=null&&incoming!=null&&local.Done&&incoming.Done&&local.Due==incoming.Due&&local.Title==incoming.Title&&local.Body==incoming.Body&&local.Images.SequenceEqual(incoming.Images);
  if(dirty&&!same&&!sameHistory) {
   var copy=local!=null?local.Copy():incoming!=null?incoming.Copy():null;
   if(copy!=null) { copy.Id=SyncCodec.StableId("conflict:"+row.Id+":"+row.Version+":"+SyncCodec.Hash(localPayload)); if(!store.Data.Notes.Any(n=>n.Id==copy.Id)) { copy.Title+=Text(" (bản giữ lại khi xung đột)"," (conflict copy)"); copy.Done=false; copy.Notified=!copy.IsNote&&copy.Due<=DateTime.Now; copy.SnoozeUntil=DateTime.MinValue; if(local==null) copy.Body=Text("Máy này đã yêu cầu xóa, nhưng máy khác vừa sửa.\r\n","Deleted here while edited elsewhere.\r\n")+copy.Body; store.Data.Notes.Add(copy); } store.Log("sync.conflict_preserved"); }
  }
  if(row.Deleted) { if(local!=null) store.Data.Notes.Remove(local); }
  else if(local==null) store.Data.Notes.Add(incoming);
  else { bool notified=local.Notified,repeated=local.MissedRepeated; DateTime lastReminder=local.LastReminderAt; DateTime lastSnooze=local.LastSnooze; bool sameOccurrence=local.Due==incoming.Due; local.TakeEditable(incoming); local.Images=new List<string>(incoming.Images); local.Created=incoming.Created; local.Done=incoming.Done; local.CompletedAt=incoming.CompletedAt; local.Notified=sameOccurrence&&notified; local.MissedRepeated=sameOccurrence&&repeated; local.LastReminderAt=sameOccurrence?lastReminder:DateTime.MinValue; local.LastSnooze=sameOccurrence?lastSnooze:DateTime.MinValue; if(!sameOccurrence) local.LastOccurrence=DateTime.MinValue; }
  if(record==null) { record=new SyncRecord { Id=row.Id }; book.Records.Add(record); } record.Version=row.Version; record.BaseHash=hash; record.BaseDeleted=row.Deleted; record.Deleted=row.Deleted; record.Pending=""; record.Dirty=false;
 }
 public async Task Run() {
  if(disposed||busy||remote==null) return; busy=true; var current=remote; int epoch=generation; next=DateTime.UtcNow.AddSeconds(10); bool unsaved=false;
  try {
   if(!flush()) return; SyncTracker.Track(store.Data); if(store.Data.Sync.Records.Any(r=>r.Dirty)) store.Save(); SetStatus(Text("Đang đồng bộ…","Syncing…"));
   for(int page=0;page<10;page++) { var rows=await current.Pull(store.Data.Sync.Cursor); if(epoch!=generation||disposed) return; if(!flush()) return; long last=store.Data.Sync.Cursor;
    foreach(var row in rows) { SyncCodec.Validate(row); if(row.Version<=last) throw new InvalidDataException("Unordered sync response"); if(!row.Deleted) foreach(string image in SyncCodec.Unpack(row.Payload).Images) { await current.Download(image,store.ImagePath(image)); if(epoch!=generation||disposed) return; } if(!flush()) return; SyncTracker.Track(store.Data); Apply(row); store.Data.Sync.Cursor=row.Version; unsaved=true; last=row.Version; }
    if(rows.Count>0) { applied+=rows.Count; store.Save(); unsaved=false; if(changed!=null) changed(); } if(rows.Count<200) break;
   }
   SyncTracker.Track(store.Data);
   var pending=store.Data.Sync.Records.Where(r=>r.Dirty).Take(50).Select(r=>new SyncRecord { Id=r.Id,Version=r.Version,Pending=r.Pending,Deleted=r.Deleted }).ToArray();
   var stuck=new List<string>(); var stuckIds=new HashSet<string>();
   foreach(var item in pending) {
    // 3.0: one invalid item (missing image, >1 MB) no longer blocks every other change.
    try { SyncCodec.Validate(new RemoteRow { Id=item.Id,Version=1,Payload=item.Pending,Deleted=item.Deleted }); if(!item.Deleted) foreach(string image in SyncCodec.Unpack(item.Pending).Images) { await current.Upload(image,store.ImagePath(image)); if(epoch!=generation||disposed) return; } if(!item.Deleted&&Encoding.UTF8.GetByteCount(item.Pending)>1000000) throw new InvalidDataException("Item exceeds 1 MB sync limit"); }
    catch(Exception skip) { if(!(skip is InvalidDataException)&&!(skip is FileNotFoundException)) throw; var owner=store.Data.Notes.FirstOrDefault(n=>n.Id==item.Id); string name=owner==null?item.Id.Substring(0,8):(string.IsNullOrWhiteSpace(owner.Title)?TaskList.Preview(owner):owner.Title); if(name.Length>60) name=name.Substring(0,60)+"…"; stuck.Add(name+" · "+(skip is FileNotFoundException?Text("thiếu file ảnh trên máy này","an image file is missing on this PC"):Text("nội dung quá lớn (trên 1 MB) hoặc không hợp lệ","content too large (over 1 MB) or invalid"))); stuckIds.Add(item.Id); store.Log("sync.item_skipped type="+skip.GetType().Name); continue; }
    var result=await current.Write(item.Id,item.Version,item.Pending,item.Deleted); if(epoch!=generation||disposed) return; if(!flush()) return; SyncTracker.Track(store.Data); SyncCodec.Validate(result);
    if(result.Accepted) { var record=store.Data.Sync.Records.First(r=>r.Id==item.Id); record.Version=result.Version; record.BaseHash=item.Deleted?"":SyncCodec.StateHash(SyncCodec.Unpack(item.Pending)); record.BaseDeleted=item.Deleted; }
    else { if(!result.Deleted) foreach(string image in SyncCodec.Unpack(result.Payload).Images) { await current.Download(image,store.ImagePath(image)); if(epoch!=generation||disposed) return; } if(!flush()) return; SyncTracker.Track(store.Data); Apply(result); }
    unsaved=true; applied++;
   }
   Stuck.Clear(); Stuck.AddRange(stuck);
   if(unsaved) { store.Save(); unsaved=false; if(changed!=null) changed(); }
   bool remaining=store.Data.Sync.Records.Any(r=>r.Dirty&&!stuckIds.Contains(r.Id)); next=DateTime.UtcNow.AddSeconds(remaining?1:Stuck.Count>0?60:10); SetStatus(Text("Đã đồng bộ · ","Synced · ")+DateTime.Now.ToString("HH:mm")+(Stuck.Count>0?Text(" · "+Stuck.Count+" mục chưa gửi được"," · "+Stuck.Count+" item(s) not sent"):remaining?Text(" · còn thay đổi chờ gửi"," · more changes queued"):"")); if(applied>0) store.Log("sync.ok changes="+applied); applied=0;
  } catch(Exception ex) { if(epoch==generation&&!disposed) { if(unsaved) try { store.Save(); if(changed!=null) changed(); } catch { store.Log("sync.progress_save_failed"); } var http=ex as SyncHttpException; string message=ex is InvalidDataException?Text("Dữ liệu/ảnh vượt giới hạn hoặc định dạng không hợp lệ; xem hướng dẫn.","Invalid data or attachment limit exceeded; see the guide."):http!=null&&(http.Code==401||http.Code==403)?Text("Cần đăng nhập lại hoặc kiểm tra quyền","Sign in again or check permissions"):http!=null&&http.Code==404?Text("Chưa có bảng/bucket. Chạy file thiết lập SQL.","Missing table/bucket. Run the setup SQL."):Text("Chưa kết nối; dữ liệu vẫn lưu, sẽ thử lại","Not connected; changes saved, will retry"); SetStatus(message); store.Log("sync.failed type="+ex.GetType().Name+(http==null?"":" code="+http.Code)); next=DateTime.UtcNow.AddSeconds(60); } }
  finally { busy=false; }
 }
 public void Dispose() { disposed=true; generation++; store.Saved-=Saved; timer.Dispose(); var disposable=remote as IDisposable; if(disposable!=null) disposable.Dispose(); }
}
}
