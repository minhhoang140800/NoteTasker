using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace NoteTasker {
public static class DataText { public static string T(string vi,string en) { return L.Language=="en"?en:vi; } }
public class SyncForm:Form {
 InputBox email,password; Label status; readonly SyncEngine engine; Button connect,now,disconnect; bool connecting;
 public bool Busy { get { return connecting; } }
 public SyncForm(SyncEngine sync) {
  engine=sync; Text=DataText.T("Đồng bộ NoteTasker","NoteTasker sync"); BrandIcons.Apply(this); Font=Theme.Normal; BackColor=Theme.Surface; StartPosition=FormStartPosition.CenterParent; ClientSize=new Size(530,470); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; Padding=new Padding(22);
  var flow=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true };
  flow.Controls.Add(Theme.Label(DataText.T("Đồng bộ giữa các PC","Sync between PCs"),17,true));
  flow.Controls.Add(new Label { Width=482,Height=47,Text=DataText.T("Dự án đã được cấu hình sẵn.\nĐăng nhập để tự đồng bộ giữa các PC.","Your project is already configured.\nSign in to sync automatically between PCs."),Font=Theme.Small,ForeColor=Theme.Muted });
  email=Field(flow,"Email",false); password=Field(flow,DataText.T("Mật khẩu tài khoản NoteTasker","NoteTasker account password"),true);
  status=new Label { Width=482,Height=52,ForeColor=Theme.Muted,Text=StatusText(),Margin=new Padding(0,13,0,0) }; flow.Controls.Add(status);
  var row=new FlowLayoutPanel { Width=490,Height=45 };
  connect=Theme.Button(DataText.T("Đăng nhập","Sign in"),async()=>await Connect(),true); now=Theme.Button(DataText.T("Đồng bộ ngay","Sync now"),async()=>await engine.Run(),false); disconnect=Theme.Button(DataText.T("Ngắt kết nối","Disconnect"),()=>engine.Disconnect(),false); connect.Width=135; now.Width=150; disconnect.Width=160; row.Controls.AddRange(new Control[]{connect,now,disconnect}); flow.Controls.Add(row);
  var helpRow=new FlowLayoutPanel { Width=490,Height=38 };
  var signup=new LinkLabel { Text=DataText.T("Tạo tài khoản","Create account"),AutoSize=true,LinkColor=Theme.Blue,Margin=new Padding(3,7,22,0) }; signup.LinkClicked+=async(s,e)=>await Register(); helpRow.Controls.Add(signup);
  var guide=new LinkLabel { Text=DataText.T("Trợ giúp","Help"),AutoSize=true,LinkColor=Theme.Muted,Margin=new Padding(3,7,0,0) }; guide.LinkClicked+=(s,e)=>{ try { System.Diagnostics.Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"HUONG-DAN.txt")); } catch { } }; helpRow.Controls.Add(guide); flow.Controls.Add(helpRow);
  try { var c=SyncCredentials.Load(engine.StoreForUi); if(c!=null) email.Text=c.Email; } catch { }
  Controls.Add(flow); Action resize=()=>{ int width=Math.Max(220,flow.ClientSize.Width-24); foreach(Control c in flow.Controls) { c.Width=width; var rowPanel=c as FlowLayoutPanel; if(rowPanel!=null) { rowPanel.WrapContents=true; rowPanel.Height=width<450?88:45; } } }; flow.Resize+=(s,e)=>resize(); resize(); engine.StatusChanged+=UpdateStatus; FormClosed+=(s,e)=>engine.StatusChanged-=UpdateStatus; FormClosing+=(s,e)=>{ if(connecting) e.Cancel=true; }; UpdateStatus();
 }
 protected override void Dispose(bool disposing) { if(disposing) engine.StatusChanged-=UpdateStatus; base.Dispose(disposing); }
 InputBox Field(FlowLayoutPanel flow,string label,bool masked) { flow.Controls.Add(Theme.Label(label,9,false)); var shell=new SoftPanel { Width=482,Height=35,BackColor=Theme.Field,Padding=new Padding(10,8,10,6) }; var input=new InputBox { BorderStyle=BorderStyle.None,BackColor=Theme.Field,Dock=DockStyle.Fill,UseSystemPasswordChar=masked }; shell.Controls.Add(input); flow.Controls.Add(shell); return input; }
 // 3.0: list items that could not be sent, with a plain reason, under the sync status.
 string StatusText() { string text=engine.Status; if(engine.Stuck.Count>0) text+=Environment.NewLine+string.Join(Environment.NewLine,engine.Stuck.Take(3).Select(x=>"- "+x))+(engine.Stuck.Count>3?Environment.NewLine+"...":""); return text; }
 void UpdateStatus() { if(!IsDisposed) { status.Text=StatusText(); status.Height=engine.Stuck.Count>0?52+18*Math.Min(4,engine.Stuck.Count):52; now.Enabled=disconnect.Enabled=engine.Enabled&&!connecting; } }
 async Task Connect() { if(connecting||engine.Busy) return; connecting=true; connect.Enabled=now.Enabled=disconnect.Enabled=false; status.Text=DataText.T("Đang đăng nhập…","Signing in…"); try { await engine.Connect(AppSyncProject.Url,AppSyncProject.PublicKey,email.Text,password.Text); } catch(Exception ex) { status.Text=ex is SyncHttpException?DataText.T("Không đăng nhập được. Kiểm tra email, mật khẩu và xác nhận tài khoản.","Sign-in failed. Check credentials and account confirmation."):ex is FormatException||ex is InvalidOperationException?ex.Message:DataText.T("Không kết nối được. Dữ liệu trên máy vẫn giữ nguyên.","Could not connect. Local data is unchanged."); } finally { password.Clear(); connecting=false; connect.Enabled=true; now.Enabled=disconnect.Enabled=engine.Enabled; } } async Task Register() { if(connecting||engine.Busy) return; if(string.IsNullOrWhiteSpace(email.Text)||password.Text.Length<6) { status.Text=DataText.T("Nhập email và mật khẩu tối thiểu 6 ký tự.","Enter an email and password of at least 6 characters."); return; } connecting=true; connect.Enabled=now.Enabled=disconnect.Enabled=false; try { bool confirm=await SupabaseRemote.Register(AppSyncProject.Url,AppSyncProject.PublicKey,email.Text,password.Text); if(confirm) status.Text=DataText.T("Mở email xác nhận tài khoản, sau đó đăng nhập.","Confirm your account by email, then sign in."); else await engine.Connect(AppSyncProject.Url,AppSyncProject.PublicKey,email.Text,password.Text); } catch { status.Text=DataText.T("Chưa tạo được tài khoản. Kiểm tra mạng hoặc dùng tài khoản đã có.","Could not create an account. Check your connection or use an existing account."); } finally { password.Clear(); connecting=false; connect.Enabled=true; now.Enabled=disconnect.Enabled=engine.Enabled; } }

}
public class StickyImportForm:Form {
 readonly Store store; readonly Action imported; ImportPlan plan; CheckedListBox preview; Label status; Button read,commit; bool busy;
 public bool Busy { get { return busy; } }
 public StickyImportForm(Store st,Action after) {
  store=st; imported=after; Text=DataText.T("Nhập từ Sticky Notes","Import Sticky Notes"); BrandIcons.Apply(this); Font=Theme.Normal; BackColor=Theme.Surface; StartPosition=FormStartPosition.CenterParent; ClientSize=new Size(680,510); MinimumSize=new Size(720,560); Padding=new Padding(20);
  var top=new Panel { Dock=DockStyle.Top,Height=105 }; var help=new Label { Left=0,Top=0,Width=630,Height=54,Text=DataText.T("Chọn plum.sqlite của Sticky Notes cũ, CSV (Body/Text) hoặc TXT.\nCó bản sao trước khi nhập; không sửa/xóa dữ liệu Microsoft.\nCache OneNote/PST chưa được đọc trực tiếp.","Choose legacy plum.sqlite, CSV (Body/Text), or TXT.\nA backup is kept; Microsoft data is never modified or deleted.\nOneNote caches/PST files are not read directly."),Font=Theme.Small,ForeColor=Theme.Muted }; top.Controls.Add(help);
  read=Theme.Button(DataText.T("Chọn file…","Choose file…"),async()=>await Read(),false); read.SetBounds(0,65,160,34); top.Controls.Add(read);
  preview=new CheckedListBox { Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,BackColor=Theme.Field,CheckOnClick=true,IntegralHeight=false };
  var bottom=new Panel { Dock=DockStyle.Bottom,Height=95 }; status=new Label { Left=0,Top=8,Width=630,Height=38,Font=Theme.Small,ForeColor=Theme.Muted }; bottom.Controls.Add(status);
  commit=Theme.Button(DataText.T("Nhập note đã chọn","Import selected notes"),Commit,true); commit.SetBounds(0,53,230,34); commit.Enabled=false; bottom.Controls.Add(commit);
  Controls.Add(preview); Controls.Add(top); Controls.Add(bottom); top.Resize+=(s,e)=>{ help.Width=Math.Max(200,top.Width); }; bottom.Resize+=(s,e)=>status.Width=Math.Max(200,bottom.Width); FormClosing+=(s,e)=>{ if(busy) e.Cancel=true; };
 }
 async Task Read() { using(var dialog=new OpenFileDialog { Filter="Sticky Notes / CSV / TXT|*.sqlite;*.db;*.csv;*.txt",Title=DataText.T("Chọn dữ liệu Sticky Notes","Choose Sticky Notes data"),FileName="plum.sqlite" }) {
   string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Packages\Microsoft.MicrosoftStickyNotes_8wekyb3d8bbwe\LocalState"); if(Directory.Exists(folder)) dialog.InitialDirectory=folder;
   if(dialog.ShowDialog(this)!=DialogResult.OK) return; busy=true; read.Enabled=commit.Enabled=false; preview.Items.Clear(); status.Text=DataText.T("Đang tạo bản sao và đọc…","Backing up and reading…");
   try { // SQLite/CSV reads run off the UI thread; RichTextBox conversion stays on STA.
    string path=dialog.FileName; var task=new TaskCompletionSource<ImportPlan>(); var thread=new System.Threading.Thread(()=>{ try { task.SetResult(StickyImport.Read(path,store)); } catch(Exception ex) { task.SetException(ex); } }); thread.IsBackground=true; thread.SetApartmentState(System.Threading.ApartmentState.STA); thread.Start(); plan=await task.Task; foreach(var item in plan.Items) preview.Items.Add(item,true); status.Text=plan.Items.Count+DataText.T(" note · ảnh chưa tìm thấy: "," notes · missing images: ")+plan.MissingImages; commit.Enabled=plan.Items.Count>0;
   } catch(Exception ex) { status.Text=ex is DllNotFoundException?DataText.T("Cần Windows 10/11 có winsqlite3.dll.","Windows 10/11 with winsqlite3.dll is required."):ex.Message; } finally { busy=false; read.Enabled=true; }
  } }
 void Commit() { if(busy||plan==null) return; busy=true; commit.Enabled=read.Enabled=false; try { int count=StickyImport.Commit(plan,preview.CheckedItems.Cast<ImportCandidate>().ToArray(),store); status.Text=DataText.T("Đã nhập ","Imported ")+count+DataText.T(" note. Các note trùng đã bỏ qua."," notes. Existing notes were skipped."); if(imported!=null) imported(); } catch(Exception ex) { status.Text=DataText.T("Chưa nhập: ","Not imported: ")+ex.Message; } finally { busy=false; read.Enabled=commit.Enabled=true; } }
}
}
