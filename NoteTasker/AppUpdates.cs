using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
namespace NoteTasker {
public class ReleaseInfo { public string version,filename,sha256; }
public class AppUpdates {
 public const string PublicKey="<RSAKeyValue><Modulus>pwRFRy7PAlcF0C8+bwYpUrANRgZKecbfHlCplxb6oPlo9qyQ7HMfqkqCHy/g42wevza+Z6Oixcd+EocKHYW6IMenVgXtUNR6xqNMbElFBkFfZbT0kxDM94md4deGulW8MGsbM/KviYpUmMMbTboxuBgylUSKh40svYfqZOKq3APTPUoPj9zDuChLwmXc8xInwkdgDm8PXtNfhDb70XAkfUWybSnxL89fUQtopNlFCLTKnYGx49nq54h2wOczYrpKi7+pp3dakZnJbD9wzMg6iuVs99ZfSl8HhZ0xuIVN0hIK7HYBFNMBTsfKDHWdtajiyEz1yIRby3i8ORkRAvRM7Q==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
 readonly Store store; readonly SyncEngine sync; bool busy,started; public string Status=""; public string PackagePath=""; public ReleaseInfo Available; public event Action Changed;
 public bool Ready { get { return Available!=null&&File.Exists(PackagePath); } }
 public DateTime NextCheck=DateTime.UtcNow.AddSeconds(30);
 public bool Busy { get { return busy; } }
 public static string Current { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(); } }
 public AppUpdates(Store st,SyncEngine engine) { store=st;sync=engine;Status=DataText.T("Phiên bản Windows ","Windows version ")+Current; }
 void Set(string value) { Status=value;if(Changed!=null)Changed(); }
 public static ReleaseInfo VerifyManifest(byte[] bytes) {
  if(bytes.Length>65536)throw new InvalidDataException("Invalid release manifest");var json=new JavaScriptSerializer();var envelope=json.Deserialize<System.Collections.Generic.Dictionary<string,string>>(Encoding.UTF8.GetString(bytes));
  byte[] payload=Convert.FromBase64String(envelope["payload"]),signature=Convert.FromBase64String(envelope["signature"]);
  using(var rsa=new RSACryptoServiceProvider(new CspParameters(24))) { rsa.PersistKeyInCsp=false;rsa.FromXmlString(PublicKey);if(!rsa.VerifyData(payload,CryptoConfig.MapNameToOID("SHA256"),signature))throw new InvalidDataException("Release signature invalid"); }
  var release=json.Deserialize<ReleaseInfo>(Encoding.UTF8.GetString(payload));Version version;
  if(!Version.TryParse(release.version,out version)||!System.Text.RegularExpressions.Regex.IsMatch(release.filename??"",@"\ANoteTasker-\d+\.\d+\.\d+\.exe\z")||!System.Text.RegularExpressions.Regex.IsMatch(release.sha256??"",@"\A[a-f0-9]{64}\z"))throw new InvalidDataException("Invalid release metadata");return release;
 }
 public static string Hash(byte[] bytes) { using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
 public const string GitHubRepo="minhhoang140800/NoteTasker";
 static readonly HttpClient http=CreateHttp();
 static HttpClient CreateHttp() { ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12; var c=new HttpClient { Timeout=TimeSpan.FromSeconds(30) }; c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent","NoteTasker-Updater"); return c; }
 static string NormalizeVersion(string tag) { string v=(tag??"").Trim().TrimStart('v','V'); string[] parts=v.Split('.'); if(parts.Length==3) v+=".0"; return v; }
 public async Task Check(bool download) {
  if(busy)return;busy=true;NextCheck=DateTime.UtcNow.AddHours(6);Set(DataText.T("Đang kiểm tra bản mới…","Checking for updates…"));
  try {
   string body=await http.GetStringAsync("https://api.github.com/repos/"+GitHubRepo+"/releases/latest");
   var json=new JavaScriptSerializer();
   var rel=json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(body);
   string verStr=NormalizeVersion(rel.ContainsKey("tag_name")?Convert.ToString(rel["tag_name"]):"");
   Version latestVer; if(!Version.TryParse(verStr,out latestVer)) throw new InvalidDataException("Invalid release tag");
   store.Data.Settings.UpdateCheckedAt=DateTime.UtcNow; store.Save();
   if(latestVer<=new Version(Current)) { Set(DataText.T("Đang dùng bản Windows mới nhất · ","Windows is up to date · ")+Current); return; }
   string exeUrl="",exeName="",shaUrl="";
   var assets=rel.ContainsKey("assets")?rel["assets"] as System.Collections.IEnumerable:null;
   if(assets!=null) foreach(var item in assets) {
    var a=item as System.Collections.Generic.Dictionary<string,object>; if(a==null) continue;
    string name=a.ContainsKey("name")?Convert.ToString(a["name"]):"";
    string url=a.ContainsKey("browser_download_url")?Convert.ToString(a["browser_download_url"]):"";
    if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&exeUrl=="") { exeName=name; exeUrl=url; }
    else if(name.EndsWith(".sha256",StringComparison.OrdinalIgnoreCase)&&shaUrl=="") shaUrl=url;
   }
   if(string.IsNullOrEmpty(exeUrl)) throw new InvalidDataException("No exe asset in release");
   var release=new ReleaseInfo { version=verStr, filename=exeName, sha256="" };
   Available=release; Set(DataText.T("Có bản ","Available: ")+release.version);
   if(download) {
    Set(DataText.T("Đang tải bản cập nhật…","Downloading update…"));
    byte[] bytes=await http.GetByteArrayAsync(exeUrl);
    string actualHash=Hash(bytes);
    if(!string.IsNullOrEmpty(shaUrl)) {
     string shaText=await http.GetStringAsync(shaUrl);
     string expected="";
     foreach(string line in shaText.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)) {
      var parts=line.Trim().Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
      if(parts.Length>=2&&parts[1].Equals(exeName,StringComparison.OrdinalIgnoreCase)) { expected=parts[0].ToLowerInvariant(); break; }
     }
     if(!string.IsNullOrEmpty(expected)&&actualHash!=expected) throw new InvalidDataException("Update integrity failed");
    }
    release.sha256=actualHash;
    string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".updates"); Directory.CreateDirectory(root);
    string target=Path.Combine(root,release.filename); File.WriteAllBytes(target+".tmp",bytes);
    Version fileVer; if(!Version.TryParse(FileVersionInfo.GetVersionInfo(target+".tmp").FileVersion,out fileVer)||fileVer!=latestVer) throw new InvalidDataException("Version mismatch");
    if(File.Exists(target)) File.Delete(target); File.Move(target+".tmp",target);
    PackagePath=target;
    Set(DataText.T("Đã tải ","Downloaded ")+release.version+DataText.T(" · sẵn sàng cài khi thoát app"," · ready to install on exit"));
   }
  }catch(Exception ex){Set(ex is InvalidDataException?DataText.T("Bản cập nhật chưa qua xác thực; app hiện tại được giữ nguyên.","Update verification failed; current app is unchanged."):DataText.T("Chưa kiểm tra được cập nhật. Kiểm tra kết nối mạng.","Could not check updates. Check your internet connection."));store.Log("update.check_failed type="+ex.GetType().Name);}
  finally {busy=false;if(Changed!=null)Changed();}
 }
 public bool StartInstall(bool restart) {
  if(started||!Ready)return false;if(Hash(File.ReadAllBytes(PackagePath))!=Available.sha256)throw new InvalidDataException("Update integrity failed");
  string script=Path.Combine(Path.GetDirectoryName(PackagePath),"apply-update.ps1");using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("NoteTasker.UpdateScript"))using(var output=File.Create(script))stream.CopyTo(output);
  string args="-NoProfile -ExecutionPolicy Bypass -File "+Quote(script)+" -AppPid "+Process.GetCurrentProcess().Id+" -Target "+Quote(Application.ExecutablePath)+" -Package "+Quote(PackagePath)+" -ExpectedHash "+Available.sha256+(restart?" -Restart":"");
  Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),@"WindowsPowerShell\v1.0\powershell.exe"),args){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});started=true;return true;
 }
 static string Quote(string value) { return "\""+value+"\""; }
 // 3.0: keep .updates small - the two newest previous exes, the three newest data backups and no stale packages.
 public static int Prune(string root,Version current) {
  int removed=0; if(!Directory.Exists(root)) return 0;
  try {
   foreach(var f in Directory.GetFiles(root,"previous-*.exe").OrderByDescending(f=>Path.GetFileName(f),StringComparer.Ordinal).Skip(2)) { try { File.Delete(f); removed++; } catch { } }
   foreach(var f in Directory.GetFiles(root,"NoteTasker-*.exe")) { Version v; string name=Path.GetFileNameWithoutExtension(f).Substring("NoteTasker-".Length); if(Version.TryParse(name,out v)&&v<=current) { try { File.Delete(f); removed++; } catch { } } }
   foreach(var f in Directory.GetFiles(root,"*.tmp")) { try { File.Delete(f); removed++; } catch { } }
   string backups=Path.Combine(root,"backups"); if(Directory.Exists(backups)) foreach(var d in Directory.GetDirectories(backups).OrderByDescending(d=>Path.GetFileName(d),StringComparer.Ordinal).Skip(3)) { try { Directory.Delete(d,true); removed++; } catch { } }
  } catch { }
  return removed;
 }
 // 3.0: the update script writes result.txt; read it once at startup so a failed update is reported instead of silently ignored.
 public static string TakeResult(string root) { string path=Path.Combine(root,"result.txt"); if(!File.Exists(path)) return null; try { string text=File.ReadAllText(path).Trim(); File.Delete(path); return text; } catch { return null; } }
}
public class UpdatesForm:Form {
 readonly AppUpdates updates;readonly Label status;readonly Button apply,check;public UpdatesForm(AppUpdates value,Action install,Store store){updates=value;BackColor=Theme.Surface;Font=Theme.Normal;
  var flow=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(8)};
  flow.Controls.Add(Theme.Label(DataText.T("Cập nhật NoteTasker","NoteTasker updates"),17,true));flow.Controls.Add(Theme.Label("Windows "+AppUpdates.Current,10,false));
  var automatic=new CheckBox {AutoSize=true,Checked=store.Data.Settings.AutoUpdates,Text=DataText.T("Tự tải và cài bản mới khi thoát app","Download updates and install when exiting")};automatic.CheckedChanged+=(s,e)=>{store.Data.Settings.AutoUpdates=automatic.Checked;store.Save();};flow.Controls.Add(automatic);
  status=new Label {Width=460,Height=76,Text=updates.Status,ForeColor=Theme.Muted};flow.Controls.Add(status);
  check=Theme.Button(DataText.T("Kiểm tra và tải","Check and download"),async()=>await updates.Check(true),true);check.Width=190;flow.Controls.Add(check);
  apply=Theme.Button(DataText.T("Cập nhật và mở lại","Update and restart"),install,false);apply.Width=220;flow.Controls.Add(apply);
  flow.Controls.Add(new Label {Width=460,Height=92,Text=DataText.T("Dữ liệu được sao lưu trước khi thay exe. Bản tải về phải có chữ ký hợp lệ. Windows và iOS dùng chung số phiên bản phát hành.","Data is backed up before replacing the app. Downloads require a valid release signature. Windows and iOS share release version numbers."),ForeColor=Theme.Muted});Controls.Add(flow);flow.Resize+=(s,e)=>{foreach(Control c in flow.Controls) if(c is Label&&!c.AutoSize)c.Width=Math.Max(140,flow.ClientSize.Width-36);};updates.Changed+=RefreshState;RefreshState();Disposed+=(s,e)=>updates.Changed-=RefreshState;
 }
 void RefreshState(){if(!IsDisposed){status.Text=updates.Status;apply.Enabled=updates.Ready&&!updates.Busy;check.Enabled=!updates.Busy;}}
}
}
