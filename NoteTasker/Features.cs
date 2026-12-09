using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml.Serialization;
namespace NoteTasker {
public static class L {
 public static string Language="vi";
 static readonly Dictionary<string,string> words=new Dictionary<string,string> {
 {"Lịch","Calendar"},{"Đã hoàn thành","Completed"},{"Cài đặt","Settings"},{"Ghi chú","Notes"},{"Note","Note"},
 {"KHÔNG GIAN CỦA BẠN","YOUR SPACE"},{"Offline · Nhẹ · Riêng tư","Offline · Light · Private"},{"Hôm nay","Today"},{"Ngày mai","Tomorrow"},{"Ngày kia","In two days"},{"Hôm qua","Yesterday"},{"Hôm kia","Two days ago"},{"Đã ghim","Pinned"},
 {"Tìm kiếm","Search"},{"Gần đây","Recent"},{"Xóa","Delete"},{"Tên Group","Group name"},{"Tạo Group","Create group"},{"Chưa phân nhóm","Ungrouped"},{"Chuyển Group…","Move to group…"},{"Thêm note…","Add note…"},{"Tiêu đề","Title"},{"Viết ghi chú…","Write a note…"},{"Ảnh","Image"},{"Đã lưu","Saved"},{"Chưa lưu được","Not saved"},{"Thêm task…","Add task…"},{"Thêm note hoặc task…","Add note or task…"},{"Tìm task…","Search tasks…"},{"Tìm note…","Search notes…"},{"Tất cả","All"},
 {"Mọi thứ đã gọn gàng.","All clear."},{"Thêm task ở trên để bắt đầu.","Add a note or task above."},
 {"Nội dung task","Content"},{"Xóa task","Delete"},{"Xóa note","Delete note"},{"Nội dung note","Note content"},{"Xóa task này?","Delete this item?"},{"Ghim","Pin"},{"Bỏ ghim","Unpin"},{"Chuyển thành Task","Convert to Task"},{"Chuyển thành Note","Convert to Note"},
 {"Không lặp","Does not repeat"},{"Mỗi ngày","Every day"},{"Mỗi tuần","Every week"},{"Mỗi tháng","Every month"},{"Mỗi năm","Every year"},{"Mỗi năm âm","Every lunar year"},{"Mỗi tháng âm","Every lunar month"},{"Thứ đầu tiên mỗi tháng","First weekday each month"},
 {"Ghi nhanh","Quick entry"},{"Mở NoteTasker","Open NoteTasker"},{"Thoát","Exit"},{"NoteTasker · Ghi nhanh","NoteTasker · Quick entry"},{"Cài đặt · NoteTasker","Settings · NoteTasker"},
 {"Theo cách của bạn","Your preferences"},{"Phím tắt toàn hệ thống","Global shortcut"},{"Bấm vào ô rồi nhấn tổ hợp mới, ví dụ Ctrl+Alt+N.","Click here and press a shortcut, e.g. Ctrl+Alt+N."},
 {"Giờ thông báo khi note không ghi giờ","Default task reminder time"},{"Hiện tùy chọn đặt lịch âm","Show lunar scheduling options"},{"Khởi động cùng Windows","Start with Windows"},{"Thử thông báo","Test reminder"},{"Mở log","Open log"},{"Lưu cài đặt","Save settings"},{"Ngôn ngữ","Language"},
 {"Lịch tháng luôn có ngày âm. Lịch âm dùng UTC+7.\nLặp tháng âm mặc định bao gồm cả tháng nhuận.","Calendar includes Vietnamese lunar dates (UTC+7).\nLunar repeats include leap months by default."},
 {"Phím tắt đang được ứng dụng khác sử dụng. Hãy chọn tổ hợp khác.","This shortcut is in use. Please choose another."},{"Không đổi được tùy chọn khởi động cùng Windows.","Could not change the Windows startup setting."},{"Phím tắt đang bị trùng. Bạn có thể đổi trong Cài đặt.","Shortcut is in use. Change it in Settings."},
 {"Ngày và giờ","Date and time"},{"+7 ngày","+7 days"},{"Lịch âm","Lunar date"},{"Ngày âm","Lunar day"},{"Tháng (0 = mỗi tháng)","Month (0 = every month)"},{"Nhắc trước (ngày)","Days before"},{"Bao gồm tháng nhuận","Include leap months"},{"Ngày 1–30, tháng 0–12, nhắc trước 0–29.","Day 1–30, month 0–12, days before 0–29."},
 {"Áp dụng","Apply"},{"Hủy","Cancel"},{"Đặt theo lịch âm","Schedule by lunar date"},{"Nhắc  ·  ","Remind  ·  "},{"Lặp lại  ·  ","Repeat  ·  "},{"Đúng giờ","On time"},{"Trước 1 ngày","1 day before"},{"Trước ","Before "},{" phút"," minutes"},{" ngày"," days"},{"Theo lịch âm…","Lunar schedule…"},
 {"Ngày chưa hợp lệ. Ví dụ: 19/10/2026.","Invalid date. Example: 19/10/2026."},{"Giờ chưa hợp lệ. Ví dụ: 16:30 hoặc 8pm.","Invalid time. Example: 16:30 or 8pm."},
 {"Hoàn thành","Complete"},{"Nhắc sau 10p","Snooze 10 min"},{"Đến giờ · NoteTasker","Reminder · NoteTasker"},{"Thông báo thử","Test reminder"},{"Thông báo thử đã sẵn sàng.","Your reminder is ready."},
 {"Kết quả tìm kiếm","Search results"},{" kết quả · tất cả task"," results · all items"},{" việc đã hoàn thành"," completed"},{" task"," tasks"},{" note"," notes"},{"Tháng ","Month "},{"Hoàn thành: ","Completed: "},
 {"THỨ HAI","MON"},{"THỨ BA","TUE"},{"THỨ TƯ","WED"},{"THỨ NĂM","THU"},{"THỨ SÁU","FRI"},{"THỨ BẢY","SAT"},{"CHỦ NHẬT","SUN"},
 {"Mở ảnh","Open image"},{"Bỏ ảnh","Remove image"},{" ảnh"," images"},{"Chưa lưu được. Kiểm tra dung lượng và quyền ghi.","Not saved. Check disk space and permissions."},
 {"Không đọc được ảnh trong clipboard.","Could not read the clipboard image."},{"Không đọc được ảnh đã chọn.","Could not read the selected image."},{"Chưa lưu được note. Nội dung vẫn ở đây; hãy kiểm tra quyền ghi hoặc dung lượng ổ đĩa.","Could not save. Your text is still here; check disk space and write access."},
 {"Giờ không hợp lệ. Ví dụ: 20h30 hoặc 8pm.","Invalid time. Example: 20h30 or 8pm."},{"Ngày không hợp lệ.","Invalid date."}
 };
 public static string T(string s) { if(s==null) return ""; if(Language=="en") { string en; return words.TryGetValue(s,out en)?en:s; } foreach(var pair in words) if(pair.Value==s) return pair.Key; return s; }
 public static void Apply(Control c) { if(!(c is TextBoxBase)&&!(c is ComboBox)) { string translated=T(c.Text); if(translated!=c.Text) c.Text=translated; } var input=c as InputBox; if(input!=null) input.UpdateHint(); foreach(Control child in c.Controls) Apply(child); c.Invalidate(); }
 public static string Month(DateTime d) { return d.ToString("MM/yyyy"); }
}
public class Placement { public string Id; public int X,Y,Width=320,Height=280; }
public class DesktopState {
 public List<Placement> Windows=new List<Placement>(); public double ListRatio=.66;
 public static DesktopState Load(Store store) { try { using(var f=File.OpenRead(Path.Combine(store.Root,"windows.xml"))) return (DesktopState)new XmlSerializer(typeof(DesktopState)).Deserialize(f); } catch { return new DesktopState(); } }
 public void Save(Store store) { try { string p=Path.Combine(store.Root,"windows.xml"); using(var f=File.Create(p+".tmp")) new XmlSerializer(typeof(DesktopState)).Serialize(f,this); if(File.Exists(p)) File.Replace(p+".tmp",p,null); else File.Move(p+".tmp",p); } catch { store.Log("desktop.save_failed"); } }
}
public class FloatingNote:Form {
 readonly Store store; readonly Note note; readonly Placement placement; readonly Action changed,positionChanged;
 InputBox title,body; AttachmentView images; bool dirty,loading; Timer saveTimer;
 public bool AppClosing;
 public FloatingNote(Store st,Note n,Placement pos,Icon icon,Action change,Action moved) {
  store=st; note=n; placement=pos; changed=change; positionChanged=moved;
  Text="NoteTasker"; Icon=icon; BackColor=Theme.Field; Font=Theme.Normal; TopMost=true; ShowInTaskbar=false; MinimumSize=new Size(240,190); StartPosition=FormStartPosition.Manual;
  var area=Screen.FromPoint(new Point(pos.X,pos.Y)).WorkingArea; Size=new Size(Math.Min(area.Width,Math.Max(240,pos.Width)),Math.Min(area.Height,Math.Max(190,pos.Height))); Location=new Point(Math.Max(area.Left,Math.Min(pos.X,area.Right-Width)),Math.Max(area.Top,Math.Min(pos.Y,area.Bottom-Height))); Padding=new Padding(14);
  title=new InputBox { Text=n.Title,Font=Theme.Bold,BorderStyle=BorderStyle.None,Dock=DockStyle.Top,BackColor=Theme.Field };
  body=new InputBox { Text=n.Body,Font=Theme.Normal,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill,Multiline=true,AcceptsReturn=true,BackColor=Theme.Field,ScrollBars=ScrollBars.None };
  images=new AttachmentView(st) { Dock=DockStyle.Bottom }; images.LoadNote(n); Controls.Add(body); Controls.Add(images); Controls.Add(new Panel { Height=12,Dock=DockStyle.Top }); Controls.Add(title);
  saveTimer=new Timer { Interval=500 }; saveTimer.Tick+=(s,e)=>Flush();
  title.TextChanged+=(s,e)=>Queue(); body.TextChanged+=(s,e)=>Queue(); title.Leave+=(s,e)=>Flush(); body.Leave+=(s,e)=>Flush();
  title.KeyDown+=(s,e)=>{ if(e.KeyCode==Keys.Enter) { e.SuppressKeyPress=true; Flush(); body.Focus(); } };
  body.PasteImage=()=>{ Flush(); try { using(var image=Clipboard.GetImage()) { if(image==null) return; string name=Guid.NewGuid().ToString("N")+".png"; image.Save(st.ImagePath(name),System.Drawing.Imaging.ImageFormat.Png); n.Images.Add(name); try { st.Save(); } catch { n.Images.Remove(name); throw; } images.LoadNote(n); change(); } } catch { st.Log("image.float_paste_failed"); } };
  Deactivate+=(s,e)=>Flush(); FormClosing+=(s,e)=>{ if(!Flush()) e.Cancel=true; }; FormClosed+=(s,e)=>saveTimer.Dispose(); Move+=(s,e)=>Remember(); ResizeEnd+=(s,e)=>Remember();
 }
 public void Reload() { if(IsDisposed||dirty) return; loading=true; title.Text=note.Title; body.Text=note.Body; images.LoadNote(note); loading=false; }
 void Queue() { if(loading) return; dirty=true; saveTimer.Stop(); saveTimer.Start(); }
 public bool Flush() { saveTimer.Stop(); if(!dirty) return true; string oldTitle=note.Title,oldBody=note.Body; note.Title=title.Text; note.Body=body.Text; if(oldBody!=note.Body) note.BodyRtf=""; try { store.Save(); dirty=false; store.Log("note.float_saved"); changed(); return true; } catch { note.Title=oldTitle; note.Body=oldBody; store.Log("storage.float_failed"); Text=L.T("Chưa lưu được. Kiểm tra dung lượng và quyền ghi."); return false; } }
 void Remember() { if(WindowState!=FormWindowState.Normal||!Visible) return; placement.X=Left; placement.Y=Top; placement.Width=Width; placement.Height=Height; positionChanged(); }
}
}
