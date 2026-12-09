using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace NoteTasker {
public sealed class StickySqlite:IDisposable {
 IntPtr db;
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close(IntPtr db);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_busy_timeout(IntPtr db,int ms);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int length,out IntPtr statement,IntPtr tail);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr statement);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr statement);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_column_count(IntPtr statement);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_name(IntPtr statement,int i);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr statement,int i);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_column_bytes(IntPtr statement,int i);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_backup_init(IntPtr dest,byte[] destName,IntPtr source,byte[] sourceName);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_backup_step(IntPtr backup,int pages);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_backup_finish(IntPtr backup);
 static byte[] Utf8(string text) { return Encoding.UTF8.GetBytes(text+"\0"); }
 static string NativeText(IntPtr pointer,int size) { if(pointer==IntPtr.Zero) return ""; var bytes=new byte[size]; Marshal.Copy(pointer,bytes,0,size); return Encoding.UTF8.GetString(bytes); }
 static string Name(IntPtr pointer) { int size=0; while(Marshal.ReadByte(pointer,size)!=0) size++; return NativeText(pointer,size); }
 public StickySqlite(string path,bool readOnly) { if(sqlite3_open_v2(Utf8(Path.GetFullPath(path)),out db,readOnly?1:6,IntPtr.Zero)!=0) { Dispose(); throw new IOException("Cannot open SQLite database. Close Sticky Notes and choose plum.sqlite."); } sqlite3_busy_timeout(db,3000); }
 public List<Dictionary<string,string>> Query(string sql) { IntPtr statement; if(sqlite3_prepare_v2(db,Utf8(sql),-1,out statement,IntPtr.Zero)!=0) throw new InvalidDataException("Unsupported Sticky Notes schema"); var rows=new List<Dictionary<string,string>>(); try { int result; while((result=sqlite3_step(statement))==100) { if(rows.Count>=20000) throw new InvalidDataException("Import limit: 20,000 records"); var row=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); for(int i=0;i<sqlite3_column_count(statement);i++) row[Name(sqlite3_column_name(statement,i))]=NativeText(sqlite3_column_text(statement,i),sqlite3_column_bytes(statement,i)); rows.Add(row); } if(result!=101) throw new IOException("SQLite read failed"); } finally { sqlite3_finalize(statement); } return rows; }
 public void Backup(string path) { using(var dest=new StickySqlite(path,false)) { var backup=sqlite3_backup_init(dest.db,Utf8("main"),db,Utf8("main")); if(backup==IntPtr.Zero) throw new IOException("Cannot back up SQLite"); int result; try { result=sqlite3_backup_step(backup,-1); } finally { sqlite3_backup_finish(backup); } if(result!=101) throw new IOException("Sticky Notes is busy. Close it and try again."); } }
 public void Dispose() { if(db!=IntPtr.Zero) { sqlite3_close(db); db=IntPtr.Zero; } }
}
public class ImportCandidate { public Note Note; public List<string> Images=new List<string>(); public override string ToString() { return Note.Title+(Images.Count>0?" ["+Images.Count+" ảnh]":""); } }
public class ImportPlan { public string BackupDirectory; public List<ImportCandidate> Items=new List<ImportCandidate>(); public int Skipped,MissingImages; }
public static class StickyImport {
 static string Field(Dictionary<string,string> row,params string[] names) { foreach(var name in names) { string value; if(row.TryGetValue(name,out value)&&!string.IsNullOrEmpty(value)) return value; } return ""; }
 static bool Deleted(Dictionary<string,string> row) { string value=Field(row,"IsDeleted","DeletedAt","Deleted"); return value!=""&&value!="0"&&value.ToLowerInvariant()!="false"; }
 public static string Plain(string text) {
  if(text.TrimStart().StartsWith(@"{\rtf")) { using(var rich=new RichTextBox()) { try { rich.Rtf=text; return rich.Text; } catch { return text; } } }
  text=Regex.Replace(text,@"(?m)^\\id=[a-zA-Z0-9\-]+\s?","");
  if(Regex.IsMatch(text,@"^\s*(?:<!DOCTYPE\s+html|<html|<div|<p[ >])",RegexOptions.IgnoreCase)) { text=Regex.Replace(text,@"<(script|style)\b[^>]*>.*?</\1>","",RegexOptions.Singleline|RegexOptions.IgnoreCase); text=Regex.Replace(text,@"<\s*(?:br\s*/?|/p|/div|/li)\s*>","\r\n",RegexOptions.IgnoreCase); text=System.Net.WebUtility.HtmlDecode(Regex.Replace(text,@"<[^>]+>","")); }
  return text.Trim();
 }
 static ImportCandidate Candidate(string id,string body,string title) { body=Plain(body); title=Plain(title); if(title=="") title=body.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??"Note"; if(title.Length>140) title=title.Substring(0,140); return new ImportCandidate { Note=new Note { Id=SyncCodec.StableId("sticky:"+id),Title=title,Body=body,IsNote=true } }; }
 public static ImportPlan Read(string source,Store store) {
  source=Path.GetFullPath(source); if(!File.Exists(source)) throw new FileNotFoundException(); if(new FileInfo(source).Length>256*1024*1024) throw new InvalidDataException("Import source exceeds 256 MB");
  var plan=new ImportPlan { BackupDirectory=Path.Combine(store.Root,"import-backups",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)) }; Directory.CreateDirectory(plan.BackupDirectory);
  string ext=Path.GetExtension(source).ToLowerInvariant(); string backup=Path.Combine(plan.BackupDirectory,"source"+ext);
  if(ext==".sqlite"||ext==".db") {
   using(var original=new StickySqlite(source,true)) original.Backup(backup);
   using(var db=new StickySqlite(backup,true)) {
    var tables=db.Query("SELECT name FROM sqlite_master WHERE type='table'").Select(r=>r["name"]).ToList(); string table=tables.FirstOrDefault(t=>string.Equals(t,"Note",StringComparison.OrdinalIgnoreCase)||string.Equals(t,"Notes",StringComparison.OrdinalIgnoreCase)); if(table==null) throw new InvalidDataException("Không thấy bảng Note. Đây có thể là cache OneNote mới, chưa hỗ trợ đọc trực tiếp.");
    var rows=db.Query("SELECT * FROM \""+table.Replace("\"","\"\"")+"\""); if(rows.Count>0&&!rows[0].Keys.Any(k=>new[]{"text","body","content","html"}.Contains(k.ToLowerInvariant()))) throw new InvalidDataException("Định dạng ghi chú chưa hỗ trợ; không nhập dữ liệu rỗng.");
    var map=new Dictionary<string,ImportCandidate>(StringComparer.OrdinalIgnoreCase);
    foreach(var row in rows) { if(Deleted(row)) { plan.Skipped++; continue; } string text=Field(row,"Text","Body","Content","Html"),id=Field(row,"Id","NoteId"); if(id=="") id=SyncCodec.StableId(text); var candidate=Candidate(id,text,Field(row,"Title","Subject")); if(map.ContainsKey(id)) continue; map[id]=candidate; plan.Items.Add(candidate); }
    string mediaTable=tables.FirstOrDefault(t=>string.Equals(t,"Media",StringComparison.OrdinalIgnoreCase)); if(mediaTable!=null) foreach(var row in db.Query("SELECT * FROM \""+mediaTable+"\"")) {
     if(Deleted(row)) continue; ImportCandidate candidate; string parent=Field(row,"NoteId","ParentId","ParentNoteId"); if(!map.TryGetValue(parent,out candidate)) { plan.MissingImages++; continue; }
     string relative=Field(row,"LocalFileRelativePath","RelativePath","FilePath","Path"); if(relative.StartsWith("ms-appdata:///local/",StringComparison.OrdinalIgnoreCase)) relative=relative.Substring(20); relative=relative.Replace('/',Path.DirectorySeparatorChar);
     try { string root=Path.GetDirectoryName(source)+Path.DirectorySeparatorChar; string image=Path.GetFullPath(Path.Combine(root,relative)); if(relative==""||!image.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!File.Exists(image)) { plan.MissingImages++; continue; } string copied=Path.Combine(plan.BackupDirectory,Guid.NewGuid().ToString("N")+Path.GetExtension(image)); File.Copy(image,copied); candidate.Images.Add(copied); } catch { plan.MissingImages++; }
    }
   }
  } else if(ext==".csv") {
   File.Copy(source,backup); using(var reader=new StreamReader(backup,Encoding.UTF8,true)) { var rows=Csv(reader).GetEnumerator(); if(!rows.MoveNext()) return plan; var headers=rows.Current.Select(h=>TextRules.Fold(h.Trim().Trim('\ufeff'))).ToArray(); int body=Array.FindIndex(headers,h=>new[]{"body","text","content","noi dung"}.Contains(h)); int title=Array.FindIndex(headers,h=>new[]{"subject","title","tieu de"}.Contains(h)); int id=Array.FindIndex(headers,h=>new[]{"id","noteid"}.Contains(h)); if(body<0) throw new InvalidDataException("CSV cần cột Body/Text/Content hoặc Nội dung."); while(rows.MoveNext()) { var row=rows.Current; string text=body<row.Count?row[body]:"",subject=title>=0&&title<row.Count?row[title]:""; string key=id>=0&&id<row.Count&&row[id]!=""?row[id]:SyncCodec.StableId(subject+"\n"+text); plan.Items.Add(Candidate(key,text,subject)); if(plan.Items.Count>10000) throw new InvalidDataException("Import limit: 10,000 notes"); } }
  } else if(ext==".txt") { File.Copy(source,backup); string text=File.ReadAllText(backup,Encoding.UTF8); plan.Items.Add(Candidate(SyncCodec.StableId(text),text,Path.GetFileNameWithoutExtension(source))); }
  else throw new InvalidDataException("Chọn plum.sqlite, CSV hoặc TXT. Không đọc trực tiếp PST/OneNote cache.");
  return plan;
 }
 public static IEnumerable<List<string>> Csv(TextReader reader) { var row=new List<string>(); var field=new StringBuilder(); bool quoted=false,start=true; int c; while((c=reader.Read())>=0) { char ch=(char)c; if(quoted) { if(ch=='"') { if(reader.Peek()=='"') { reader.Read(); field.Append('"'); } else quoted=false; } else field.Append(ch); } else if(ch=='"'&&start) { quoted=true; start=false; } else if(ch==',') { row.Add(field.ToString()); field.Clear(); start=true; } else if(ch=='\r'||ch=='\n') { if(ch=='\r'&&reader.Peek()=='\n') reader.Read(); row.Add(field.ToString()); yield return row; row=new List<string>(); field.Clear(); start=true; } else { field.Append(ch); start=false; } if(field.Length>1100000||row.Count>500) throw new InvalidDataException("CSV field too large"); } if(quoted) throw new InvalidDataException("CSV has an unclosed quoted field"); if(field.Length>0||row.Count>0) { row.Add(field.ToString()); yield return row; } }
 public static int Commit(ImportPlan plan,IEnumerable<ImportCandidate> selected,Store store) {
  string notes=Path.Combine(store.Root,"notes.xml"); if(File.Exists(notes)&&!File.Exists(Path.Combine(plan.BackupDirectory,"notetasker-before.xml"))) File.Copy(notes,Path.Combine(plan.BackupDirectory,"notetasker-before.xml"),false); int oldRecords=store.Data.Sync.Records.Count; var added=new List<Note>();
  try { foreach(var candidate in selected) { if(store.Data.Notes.Any(existing=>existing.Id==candidate.Note.Id)||store.Data.Sync.Records.Any(r=>r.Id==candidate.Note.Id)) continue;
    var n=candidate.Note.Copy(); n.Id=candidate.Note.Id;
    foreach(string path in candidate.Images) { if(new FileInfo(path).Length>25*1024*1024) throw new InvalidDataException("Attachment exceeds 25 MB"); string key; using(var sha=System.Security.Cryptography.SHA256.Create()) using(var stream=File.OpenRead(path)) key=BitConverter.ToString(sha.ComputeHash(stream),0,16).Replace("-","").ToLowerInvariant()+".png"; string target=store.ImagePath(key);
     if(!File.Exists(target)) { byte[] header=new byte[8]; using(var stream=File.OpenRead(path)) stream.Read(header,0,8); if(header.SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})) File.Copy(path,target); else using(var image=Image.FromFile(path)) { if((long)image.Width*image.Height>12000000) throw new InvalidDataException("Image too large for lightweight conversion; original is in the import backup"); image.Save(target,ImageFormat.Png); } } if(!n.Images.Contains(key)) n.Images.Add(key);
    } store.Data.Notes.Add(n); added.Add(n);
   } store.Save(); store.Log("import.ok count="+added.Count); return added.Count;
  } catch { foreach(var note in added) store.Data.Notes.Remove(note); if(store.Data.Sync.Records.Count>oldRecords) store.Data.Sync.Records.RemoveRange(oldRecords,store.Data.Sync.Records.Count-oldRecords); store.Log("import.failed"); throw; }
 }
}
}
