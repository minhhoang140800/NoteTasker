using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
namespace NoteTasker {
public static class MenuLifetime {
 sealed class Holder { public ContextMenuStrip Menu; }
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control,Holder> owners=new System.Runtime.CompilerServices.ConditionalWeakTable<Control,Holder>();
 public static void Attach(ContextMenuStrip menu,Control owner) {
  var holder=owners.GetValue(owner,key=>{ var value=new Holder(); key.Disposed+=(s,e)=>{ if(value.Menu!=null) value.Menu.Dispose(); }; return value; });
  // Keep one closed menu alive until the next gesture. An item may open a modal
  // dialog and pump messages before ToolStrip finishes dispatching its click.
  if(holder.Menu!=null&&holder.Menu!=menu) holder.Menu.Dispose(); holder.Menu=menu;
 }
}
public static class NotePresentation {
 public static DateTime Edited(Note n) { return (n.Updated==DateTime.MinValue?n.Created:n.Updated).ToUniversalTime(); }
 public static bool SingleLine(string text) { return !string.IsNullOrWhiteSpace(text)&&text.TrimEnd('\r','\n').IndexOfAny(new[]{'\r','\n'})<0; }
 public static string ContentTitle(string text) { string title=text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??""; return title.Trim().Length>160?title.Trim().Substring(0,160):title.Trim(); }
 public static bool Duplicate(Note n) { return n.Title.Trim()==n.Body.Trim(); }
 // 3.0.1: list cards draw plain text, so bulleted paragraphs (RTF \pntext) get a visible "• " prefix there. Display only; Body is unchanged.
 static readonly System.Collections.Generic.Dictionary<string,bool[]> bulletCache=new System.Collections.Generic.Dictionary<string,bool[]>(); static long bulletCacheChars;
 public static bool[] BulletLines(string rtf) {
  if(string.IsNullOrEmpty(rtf)||rtf.IndexOf("\\pntext",StringComparison.Ordinal)<0) return null; bool[] cached; if(bulletCache.TryGetValue(rtf,out cached)) return cached;
  var lines=new System.Collections.Generic.List<bool>(); bool current=false;
  for(int i=0;i<rtf.Length;i++) { if(rtf[i]!='\\') continue; if(i+1<rtf.Length&&!char.IsLetter(rtf[i+1])) { i++; continue; } int start=i+1,j=start; while(j<rtf.Length&&char.IsLetter(rtf[j])) j++; string word=rtf.Substring(start,j-start); if(word=="par"||word=="line") { lines.Add(current); current=false; } else if(word=="pntext") current=true; i=j-1; }
  lines.Add(current); var result=lines.ToArray();
  // Bounded cache: small entry count and total RTF size, so live edits of long notes cannot pile up copies.
  if(rtf.Length>200000) return result; if(bulletCache.Count>=64||bulletCacheChars+rtf.Length>2000000) { bulletCache.Clear(); bulletCacheChars=0; } bulletCache[rtf]=result; bulletCacheChars+=rtf.Length; return result;
 }
 public static string WithBullets(string body,string rtf) { var bullets=BulletLines(rtf); if(bullets==null||string.IsNullOrEmpty(body)) return body; var lines=body.Replace("\r\n","\n").Replace("\r","\n").Split('\n'); for(int i=0;i<lines.Length&&i<bullets.Length;i++) if(bullets[i]) lines[i]="• "+lines[i]; return string.Join("\n",lines); }
}
public class GroupNameForm:Form {
 readonly InputBox input; public string GroupName { get { return input.Text.Trim(); } }
 public GroupNameForm() { Text=DataText.T("Tạo Group","New group"); Font=Theme.Normal; BackColor=Theme.Surface; StartPosition=FormStartPosition.CenterParent; FormBorderStyle=FormBorderStyle.FixedToolWindow; ClientSize=new Size(340,135); input=new InputBox { BorderStyle=BorderStyle.None,BackColor=Theme.Field,Font=Theme.Normal,MaxLength=80,Left=20,Top=25,Width=300,Hint=DataText.T("Tên Group","Group name") }; Controls.Add(input); var save=Theme.Button(DataText.T("Tạo Group","Create group"),()=>{ if(GroupName.Length>0) { DialogResult=DialogResult.OK; Close(); } },true); save.SetBounds(200,78,120,34); Controls.Add(save); AcceptButton=save; }
}
public static class AppSyncProject {
 public const string Url="https://cqyxzvcunzisyseaxisp.supabase.co";
 public const string PublicKey="sb_publishable_G8JFJEywpxFjYtX7TXPMeg_u4cFh0sy";
}
public class WorkspaceTabs:Control {
 public bool NotesSelected; public int ListWidth; public Action<bool> Changed;
 public WorkspaceTabs() { DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true); Height=58; Dock=DockStyle.Top; BackColor=Theme.Surface; Cursor=Cursors.Hand; }
 public Rectangle TabBounds(int index) { /* 3.0.1: tabs always span the whole workspace so Note and Task keep the same size and place when switching. */ int width=Math.Max(0,Width-36); int half=Math.Max(0,(width-8)/2); return new Rectangle(18+(index==0?0:half+8),9,index==0?half:Math.Max(0,width-half-8),36); }
 protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; for(int i=0;i<2;i++) { bool selected=i==0?NotesSelected:!NotesSelected; var r=TabBounds(i); if(r.Width<2) continue; if(selected) Theme.FillRound(g,Theme.Pale,r,10); TextRenderer.DrawText(g,i==0?"Note":"Task",Theme.Bold,r,selected?Theme.Blue:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter); if(selected&&r.Width>40) using(var brush=new LinearGradientBrush(new Point(r.Left+18,r.Bottom-2),new Point(r.Right-18,r.Bottom-2),Theme.Blue,Theme.Gradient)) using(var pen=new Pen(brush,2)) g.DrawLine(pen,r.Left+18,r.Bottom-2,r.Right-18,r.Bottom-2); } }
 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if(e.Button!=MouseButtons.Left) return; for(int i=0;i<2;i++) if(TabBounds(i).Contains(e.Location)) { if(Changed!=null) Changed(i==0); return; } }

}
public static class PinDrawing {
 public static void Draw(Graphics g,Rectangle r,Color color) { var state=g.Save(); g.SmoothingMode=SmoothingMode.AntiAlias; g.TranslateTransform(r.X+r.Width/2f,r.Y+r.Height/2f); g.RotateTransform(35); using(var pen=new Pen(color,1.5f)) { g.DrawLine(pen,-4,-6,4,-6); g.DrawLine(pen,-3,-6,-2,0); g.DrawLine(pen,3,-6,2,0); g.DrawLines(pen,new[]{new PointF(-2,0),new PointF(-5,3),new PointF(5,3),new PointF(2,0)}); g.DrawLine(pen,0,3,0,9); } g.Restore(state); }
}
public class NoteRichText:RichTextBox {

 public Action FormattingChanged;
 public static bool IsHeading(Font font,Font normal) { return font!=null&&font.Bold&&font.Size>=normal.Size+2; }
 protected override void OnKeyDown(KeyEventArgs e) {
  // 3.0.1: Enter at the end of a heading starts a normal-text line instead of carrying the heading on.
  if(e.KeyCode==Keys.Enter&&!e.Control&&!e.Alt&&SelectionLength==0&&IsHeading(SelectionFont,Font)) { int pos=SelectionStart; string text=Text; if(pos>=text.Length||text[pos]=='\n') { SelectedText="\n"; SelectionFont=Font; e.Handled=e.SuppressKeyPress=true; if(FormattingChanged!=null) FormattingChanged(); return; } }
  if(e.KeyCode==Keys.Back&&e.Modifiers==Keys.None&&SelectionLength==0&&SelectionBullet) { int pos=SelectionStart; string text=Text; int start=pos==0?0:text.LastIndexOf('\n',pos-1)+1; if(pos==start) { SelectionBullet=false; SelectionIndent=0; SelectionHangingIndent=0; BulletIndent=0; e.Handled=e.SuppressKeyPress=true; if(FormattingChanged!=null) FormattingChanged(); } } TextGestures.EditKey(this,e); if(!e.Handled) TextGestures.ArrowBoundary(this,e,GetLineFromCharIndex); base.OnKeyDown(e); }
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr ScrollMessage(IntPtr hwnd,int message,IntPtr unused,ref Point point);
 public Action<int> ScrollOutside; public bool PageScroll;
 public Point ReadScrollPosition() { Point p=Point.Empty; if(IsHandleCreated) ScrollMessage(Handle,0x4DD,IntPtr.Zero,ref p); return p; }
 public void RestoreScrollPosition(Point p) { if(IsHandleCreated) ScrollMessage(Handle,0x4DE,IntPtr.Zero,ref p); }
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct ScrollInfo { public uint size,mask; public int min,max; public uint page; public int pos,track; }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetScrollInfo(IntPtr hwnd,int bar,ref ScrollInfo info);
 public bool WheelAtEdge(int delta) { var i=new ScrollInfo { size=(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(ScrollInfo)),mask=7 }; if(!IsHandleCreated||!GetScrollInfo(Handle,1,ref i)) return true; int bottom=Math.Max(i.min,i.max-(int)i.page+1); return delta>0?i.pos<=i.min:i.pos>=bottom; }
 public Action PasteImage;
 public void RevealPasteStart(int start) { if(IsDisposed||!IsHandleCreated) return; int end=SelectionStart,length=SelectionLength; Select(Math.Min(start,TextLength),0); ScrollToCaret(); Point scroll=Point.Empty; ScrollMessage(Handle,0x4DD,IntPtr.Zero,ref scroll); Select(Math.Min(end,TextLength),Math.Min(length,Math.Max(0,TextLength-end))); ScrollMessage(Handle,0x4DE,IntPtr.Zero,ref scroll); }

 protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); TextGestures.Mouse(this,e,SelectAll); }
 protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); AutoWordSelection=true; AutoWordSelection=false; }
 public NoteRichText() { BorderStyle=BorderStyle.None; BackColor=Theme.Surface; Font=Theme.Normal; ForeColor=Theme.Ink; DetectUrls=false; ScrollBars=RichTextBoxScrollBars.Vertical; AcceptsTab=true; EnableAutoDragDrop=false; }
 protected override void WndProc(ref Message m) {
  if(m.Msg==0x20A&&ScrollOutside!=null) { int delta=(short)((m.WParam.ToInt64()>>16)&0xffff); if(PageScroll||WheelAtEdge(delta)) { ScrollOutside(delta); return; } }
  if(m.Msg==0x302) { try { if(Clipboard.ContainsImage()) { if(PasteImage!=null) PasteImage(); return; } if(Clipboard.ContainsText()) { int start=SelectionStart; string pasted=Clipboard.GetText(TextDataFormat.UnicodeText); SelectedText=pasted; if(pasted.IndexOfAny(new[]{'\r','\n'})>=0&&IsHandleCreated) BeginInvoke((Action)(()=>RevealPasteStart(start))); return; } } catch { return; } }
  base.WndProc(ref m); if(m.Msg==0x203) { Point scroll=ReadScrollPosition(); TextGestures.TrimWordSelection(this); RestoreScrollPosition(scroll); }
 }
}
public class RichNoteForm:Form {
 public readonly Note Note; readonly Store store; readonly Action changed; readonly Timer autosave; readonly Timer previewTimer;
 public readonly InputBox TitleInput; public readonly NoteRichText Editor; readonly AttachmentView attachments; readonly Label status,placeholder; readonly Label timestamp; readonly Panel toolbar,content; Panel compactHeader; PinButton pinIcon; Panel pinBar; int noteContentHeight; bool contentTouched; bool inlineMode; string loadedEditorRtf="",loadedEditorText=""; bool draftMode,expanded; Action<bool> draftSize;
 bool dirty,loading,titleEdited; public bool Persisted,SkipSave,AppClosing; public Action PositionChanged,CommitRequested,DeleteCommitted; public Action<Note> PinRequested,FloatRequested; public Action<Note,string,string> PreviewChanged; string loadedRtf="",loadedBody="";
 public RichNoteForm(Store st,Note note,Icon icon,Action onChanged) {
  store=st; Note=note??new Note { IsNote=true,TitleExplicit=true,Title="" }; Persisted=st.Data.Notes.Contains(Note); titleEdited=Note.TitleExplicit||(Persisted&&!NotePresentation.SingleLine(Note.Body)&&Note.Title!=NotePresentation.ContentTitle(Note.Body)); changed=onChanged;
  Text="NoteTasker"; BrandIcons.Apply(this); Font=Theme.Normal; BackColor=Theme.Surface; ShowInTaskbar=true; FormBorderStyle=FormBorderStyle.SizableToolWindow; StartPosition=FormStartPosition.CenterParent; ClientSize=new Size(410,420); MinimumSize=new Size(300,260); Padding=new Padding(16,24,16,10);
  TitleInput=new InputBox { Text=Persisted?Note.Title:"",Hint=DataText.T("Tiêu đề","Title"),BorderStyle=BorderStyle.None,BackColor=Theme.Surface,Font=new Font("Segoe UI",13,FontStyle.Bold),Dock=DockStyle.Top,Height=30 };
  Editor=new NoteRichText { Dock=DockStyle.Fill }; Editor.AllowDrop=true; Editor.DragEnter+=(s,e)=>{ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; }; Editor.DragDrop+=(s,e)=>{ var files=e.Data.GetData(DataFormats.FileDrop) as string[]; if(files==null) return; foreach(string file in files.Where(f=>new[]{".png",".jpg",".jpeg",".bmp",".gif"}.Contains(Path.GetExtension(f).ToLowerInvariant())).Take(10)) { try { using(var image=Image.FromFile(file)) AttachImage(image); } catch { store.Log("note.drop_image_failed"); } } }; Editor.ContentsResized+=(s,e)=>{ noteContentHeight=e.NewRectangle.Height; if(previewTimer!=null) { previewTimer.Stop(); previewTimer.Start(); } }; Editor.FormattingChanged=Queue;
  content=new Panel { Dock=DockStyle.Fill,Padding=new Padding(0,10,0,5) }; content.Controls.Add(Editor);
  placeholder=new Label { Text=DataText.T("Viết ghi chú…","Write a note…"),ForeColor=Theme.Muted,BackColor=Theme.Surface,AutoSize=false,Height=28,Left=0,Top=10,Width=300 }; placeholder.Click+=(s,e)=>{ placeholder.Visible=false; Editor.Focus(); }; content.Controls.Add(placeholder); placeholder.BringToFront();
  attachments=new AttachmentView(store) { Dock=DockStyle.Bottom }; attachments.RemoveImage=index=>{ if(!Flush()) return; string image=Note.Images[index]; Note.Images.RemoveAt(index); dirty=true; if(!Flush()) Note.Images.Insert(index,image); attachments.LoadNote(Note); };
  toolbar=new Panel { Height=36,Dock=DockStyle.Bottom }; int x=0;
  AddTool(toolbar,"H",()=>Heading(1),ref x); AddTool(toolbar,"•",Bullet,ref x); AddTool(toolbar,"☑",Checklist,ref x); AddTool(toolbar,"Ảnh",PickImage,ref x);
  status=new Label { ForeColor=Theme.Muted,Font=Theme.Small,AutoSize=false,Text="",Left=x+8,Top=8,Width=145,Height=24 }; toolbar.Controls.Add(status);
  Controls.Add(content); Controls.Add(attachments); Controls.Add(toolbar); timestamp=new Label { Dock=DockStyle.Top,Height=26,Font=Theme.Small,ForeColor=Theme.Muted,Text=NotePresentation.Edited(Note).ToLocalTime().ToString("dd/MM/yyyy · HH:mm") }; Controls.Add(timestamp); Controls.Add(TitleInput);
  pinBar=new Panel { Dock=DockStyle.Top,Height=32 }; pinIcon=new PinButton { Dock=DockStyle.Right,Pinned=Note.Pinned,UseDoubleGestures=false }; pinIcon.Click+=(s,e)=>{ if(Flush()&&PinRequested!=null) { PinRequested(Note); pinIcon.Pinned=Note.Pinned; pinIcon.Invalidate(); } };
  var floatBtn=Theme.Button("↗",()=>{ if(Flush()&&Persisted&&FloatRequested!=null) FloatRequested(Note); },false); floatBtn.Dock=DockStyle.Right; floatBtn.Width=32; floatBtn.Height=30; floatBtn.BackColor=Theme.Surface; new ToolTip().SetToolTip(floatBtn,DataText.T("Mở cửa sổ nổi (Ctrl+Shift+F)","Open floating window (Ctrl+Shift+F)"));
  pinBar.Controls.Add(pinIcon); pinBar.Controls.Add(floatBtn); Controls.Add(pinBar); content.Resize+=(s,e)=>placeholder.Width=Math.Max(0,content.ClientSize.Width); toolbar.Resize+=(s,e)=>{ status.Left=Math.Max(x+8,toolbar.ClientSize.Width-80); status.Width=Math.Max(0,toolbar.ClientSize.Width-status.Left); };
  Controls.Remove(toolbar); pinBar.Controls.Add(toolbar); toolbar.Dock=DockStyle.Left; toolbar.Width=x+4; toolbar.Height=30; status.Visible=false;
  loading=true; LoadBody(); TitleInput.Visible=true; attachments.LoadNote(Note); loading=false;
  autosave=new Timer { Interval=750 }; autosave.Tick+=(s,e)=>{ typingFlush=true; try { Flush(); } finally { typingFlush=false; } }; previewTimer=new Timer { Interval=80 }; previewTimer.Tick+=(s,e)=>{ previewTimer.Stop(); if(IsDisposed||SkipSave) return; if(draftMode&&draftSize!=null) draftSize(expanded); if(PreviewChanged!=null) LivePreviewRtf=Editor.Rtf; try { PreviewChanged(Note,titleEdited?TitleInput.Text:Note.Title,Editor.Text); } finally { LivePreviewRtf=null; } };
  TitleInput.TextChanged+=(s,e)=>{ if(!loading) { titleEdited=true; if(string.IsNullOrWhiteSpace(TitleInput.Text)&&string.IsNullOrWhiteSpace(Editor.Text)) contentTouched=true; Queue(); } }; Editor.TextChanged+=(s,e)=>{ if(!loading) contentTouched=true; placeholder.Visible=Editor.TextLength==0&&!Editor.Focused; Queue(); }; Editor.PasteImage=PasteImage;
  Editor.Enter+=(s,e)=>{ placeholder.Visible=false; if(draftMode) ExpandDraft(true); }; Editor.Leave+=(s,e)=>{ placeholder.Visible=Editor.TextLength==0; Flush(); }; TitleInput.Leave+=(s,e)=>Flush(); Editor.Leave+=(s,e)=>FinishDraftLater(); toolbar.Leave+=(s,e)=>FinishDraftLater();
  TitleInput.KeyDown+=(s,e)=>TextGestures.Enter(Editor,e,Commit); Editor.KeyDown+=(s,e)=>TextGestures.Body(Editor,e,Commit);
  KeyPreview=true;
  Deactivate+=(s,e)=>Flush(); FormClosing+=(s,e)=>{ if(!SkipSave&&!Flush()) e.Cancel=true; }; Move+=(s,e)=>Remember(); ResizeEnd+=(s,e)=>Remember(); Shown+=(s,e)=>{ if(TopLevel) FocusEnd(); };
 }
 void Commit() { if(Flush()) { if(CommitRequested!=null) CommitRequested(); else if(TopLevel) Close(); } }
 public void FocusEnd() { Editor.Focus(); Editor.Select(Editor.TextLength,0); Editor.ScrollToCaret(); }
 public int CompactHeight { get { int max=Editor.Font.Height*16; int measured=noteContentHeight>0?noteContentHeight:TextRenderer.MeasureText(Editor.Text+" ",Editor.Font,new Size(Math.Max(40,Editor.ClientSize.Width),int.MaxValue),TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl|TextFormatFlags.NoPrefix).Height; int body=Math.Max(Editor.Font.Height*6,measured+8); if(!inlineMode) body=Math.Min(max,body); return (!string.IsNullOrWhiteSpace(TitleInput.Text)?34:0)+Padding.Vertical+content.Padding.Vertical+body+(attachments.Visible?attachments.Height:0); } }
 void UpdateCompactLayout() { if(compactHeader==null) return; bool hasTitle=!string.IsNullOrWhiteSpace(TitleInput.Text); compactHeader.Height=hasTitle?34:0; compactHeader.Visible=hasTitle; content.Padding=new Padding(0,4,hasTitle?0:120,4); toolbar.SetBounds(Math.Max(Padding.Left,ClientSize.Width-Padding.Right-116),Padding.Top,116,30); toolbar.BringToFront(); }
 void CompactLayout() { if(compactHeader!=null) return; timestamp.Visible=false; pinBar.Visible=false; status.Visible=false; Controls.Remove(TitleInput); pinBar.Controls.Remove(pinIcon); pinBar.Controls.Remove(toolbar); Controls.Add(toolbar); toolbar.Controls.Add(pinIcon); pinIcon.Dock=DockStyle.None; pinIcon.SetBounds(84,0,30,30); toolbar.Dock=DockStyle.None; toolbar.Height=30; toolbar.Visible=true; TitleInput.Dock=DockStyle.Fill; TitleInput.Font=Theme.Bold; TitleInput.BackColor=BackColor; TitleInput.Hint=""; loading=true; TitleInput.Text=titleEdited?Note.Title:""; loading=false; TitleInput.Visible=!string.IsNullOrWhiteSpace(TitleInput.Text); compactHeader=new Panel { Dock=DockStyle.Top,Height=34,Padding=new Padding(0,2,120,2),BackColor=BackColor }; compactHeader.Controls.Add(TitleInput); Controls.Add(compactHeader); SizeChanged+=(s,e)=>UpdateCompactLayout(); UpdateCompactLayout(); TitleInput.UpdateHint(); }
 public void ConfigureInline() { inlineMode=true; Editor.PageScroll=true; Editor.ScrollBars=RichTextBoxScrollBars.None; CompactLayout(); }
 public int DesiredDraftHeight { get { return CompactHeight; } }
 public void ConfigureDraft(Action<bool> resize) { draftMode=true; draftSize=resize; Padding=new Padding(6); BackColor=content.BackColor=Editor.BackColor=placeholder.BackColor=toolbar.BackColor=Theme.Entry; CompactLayout(); placeholder.Text=DataText.T("Thêm note…","Add note…"); placeholder.Font=Theme.Normal; Editor.Resize+=(s,e)=>{ if(draftSize!=null) draftSize(expanded); }; TitleInput.Leave+=(s,e)=>FinishDraftLater(); pinIcon.Leave+=(s,e)=>FinishDraftLater(); ExpandDraft(false); }
 public void ExpandDraft(bool value) { if(!draftMode) return; expanded=value; if(draftSize!=null) draftSize(value); }
 void FinishDraftLater() { /* Losing focus saves through Leave; only an app click or submit closes the editor. */ }
 void AddTool(Panel panel,string text,Action action,ref int x) { var button=Theme.Button(text,action,false); button.BackColor=Theme.Surface; button.SetBounds(x,0,text.Length>3?65:38,30); x+=button.Width+3; panel.Controls.Add(button); }
 void Queue() { if(loading||SkipSave) return; dirty=true; previewTimer.Stop(); previewTimer.Start(); autosave.Stop(); autosave.Start(); }
 static string NormalizeRtf(string value) { return value.Replace("\r\n","\n").Replace("\r","\n"); }
 void LoadBody() { loadedBody=Note.Body; loadedRtf=Note.BodyRtf; try { if(!string.IsNullOrWhiteSpace(Note.BodyRtf)) Editor.Rtf=Note.BodyRtf; else Editor.Text=Note.Body; } catch { Editor.Text=Note.Body; } loadedEditorRtf=Editor.Rtf; loadedEditorText=Editor.Text; placeholder.Visible=Editor.TextLength==0; }
 public void Reload() { if(IsDisposed||dirty||!Persisted||Editor.Capture) return; pinIcon.Pinned=Note.Pinned; pinIcon.Invalidate(); timestamp.Text=NotePresentation.Edited(Note).ToLocalTime().ToString("dd/MM/yyyy · HH:mm"); string expectedTitle=(inlineMode||draftMode)&&!Note.TitleExplicit?"":Note.Title; bool bodyChanged=loadedBody!=Note.Body||loadedRtf!=Note.BodyRtf; if(TitleInput.Text==expectedTitle&&!bodyChanged) return; int start=Editor.SelectionStart,length=Editor.SelectionLength; Point scroll=Editor.ReadScrollPosition(); loading=true; try { titleEdited=Note.TitleExplicit||(Persisted&&!NotePresentation.SingleLine(Note.Body)&&Note.Title!=NotePresentation.ContentTitle(Note.Body)); TitleInput.Text=expectedTitle; TitleInput.Visible=!(inlineMode||draftMode)||!string.IsNullOrWhiteSpace(TitleInput.Text); UpdateCompactLayout(); if(bodyChanged) { LoadBody(); Editor.Select(Math.Min(start,Editor.TextLength),Math.Min(length,Math.Max(0,Editor.TextLength-start))); Editor.RestoreScrollPosition(scroll); } attachments.LoadNote(Note); } finally { loading=false; } }

 bool typingFlush; public static bool BackgroundFlush; public static string LivePreviewRtf;
 public bool Flush() {
  autosave.Stop(); previewTimer.Stop(); if(SkipSave||loading) return true;
  // 3.0: an emptied note is removed only when the user leaves it (not by the typing autosave) and only if the title is empty too.
  bool emptied=Persisted&&contentTouched&&string.IsNullOrWhiteSpace(Editor.Text)&&string.IsNullOrWhiteSpace(titleEdited?TitleInput.Text:"")&&Note.Images.Count==0;
  bool quiet=typingFlush||BackgroundFlush; if(!dirty&&!(emptied&&!quiet)) return true;
  if(!Persisted&&string.IsNullOrWhiteSpace(Editor.Text)&&string.IsNullOrWhiteSpace(TitleInput.Text)&&Note.Images.Count==0) { dirty=false; return true; }
  if(emptied&&!quiet) { int index=store.Data.Notes.IndexOf(Note); if(index>=0) { try { DeleteJournal.Delete(store,new[]{Note}); } catch { status.Text=DataText.T("Chưa lưu được","Not saved"); return false; } } dirty=false; SkipSave=true; if(DeleteCommitted!=null) DeleteCommitted(); else if(changed!=null) changed(); return true; }
  var previous=Note.Copy(); string title=titleEdited?TitleInput.Text.Trim():Note.Title; if(title==null) title=""; if(title.Length>160) title=title.Substring(0,160);
  if(Persisted&&title==Note.Title&&Editor.Text==loadedEditorText&&Editor.Rtf==loadedEditorRtf) { dirty=false; return true; }
  Note.Updated=DateTime.UtcNow; Note.ManualOrder=0; Note.TitleExplicit=titleEdited; Note.Title=title; Note.Body=Editor.Text; Note.BodyRtf=NormalizeRtf(Editor.Rtf); Note.IsNote=true;
  bool added=!Persisted; if(added) store.Data.Notes.Add(Note);
  try { store.Save(); Persisted=true; dirty=false; loadedBody=Note.Body; loadedRtf=Note.BodyRtf; loadedEditorRtf=Editor.Rtf; loadedEditorText=Editor.Text; if(PreviewChanged!=null) PreviewChanged(Note,null,null); timestamp.Text=NotePresentation.Edited(Note).ToLocalTime().ToString("dd/MM/yyyy · HH:mm"); TitleInput.Visible=!(inlineMode||draftMode)||!string.IsNullOrWhiteSpace(TitleInput.Text); UpdateCompactLayout(); status.Text=DataText.T("Đã lưu","Saved"); if(!titleEdited) { loading=true; TitleInput.Text=(inlineMode||draftMode)?"":Note.Title; loading=false; } if(changed!=null) changed(); return true; }
  catch { Note.TakeEditable(previous); if(added) store.Data.Notes.Remove(Note); status.Text=DataText.T("Chưa lưu được","Not saved"); store.Log("note.rich_save_failed"); return false; }
 }
 // 3.0.1: H toggles. Applies to every line touched by the selection; pressing H on a heading line turns it back to normal text.
 public void Heading(int level) { int cursor=Editor.SelectionStart,length=Editor.SelectionLength; string text=Editor.Text; int first=cursor==0?0:text.LastIndexOf('\n',Math.Min(cursor,text.Length)-1)+1; int stop=Math.Min(text.Length,cursor+length); if(length>0&&stop>first&&text[stop-1]=='\n') stop--; int end=text.IndexOf('\n',stop); if(end<0) end=text.Length;
  // Heading state is read from each line's text only (paragraph marks excluded), so separately-made headings toggle off together.
  bool any=false,all=true; int s=first; while(s<=end) { int e=text.IndexOf('\n',s); if(e<0||e>end) e=end; if(e>s) { any=true; Editor.Select(s,e-s); if(!NoteRichText.IsHeading(Editor.SelectionFont,Editor.Font)) { all=false; break; } } if(e>=end) break; s=e+1; }
  bool on=any&&all; if(!any) { Editor.Select(first,0); on=NoteRichText.IsHeading(Editor.SelectionFont,Editor.Font); }
  if(end==first) { /* empty line: set the typing font at the caret after focus so the next characters use it */ Editor.Focus(); Editor.Select(first,0); if(on) Editor.SelectionFont=Editor.Font; else using(var font=new Font("Segoe UI",level==1?16:13,FontStyle.Bold)) Editor.SelectionFont=font; Queue(); return; }
  Editor.Select(first,end-first); if(on) Editor.SelectionFont=Editor.Font; else using(var font=new Font("Segoe UI",level==1?16:13,FontStyle.Bold)) Editor.SelectionFont=font;
  Editor.Select(Math.Min(cursor,Editor.TextLength),Math.Min(length,Math.Max(0,Editor.TextLength-cursor))); Editor.Focus(); Queue(); }
 public void Bullet() { Editor.BulletIndent=14; Editor.SelectionBullet=!Editor.SelectionBullet; Editor.Focus(); Queue(); }
 public void Checklist() { int pos=Editor.SelectionStart; string text=Editor.Text; int start=pos==0?0:text.LastIndexOf('\n',Math.Min(pos,text.Length)-1)+1; int end=text.IndexOf('\n',start); if(end<0) end=text.Length; string line=text.Substring(start,end-start); Editor.Select(start,line.Length); if(line.StartsWith("☐ ")) Editor.SelectedText="☑ "+line.Substring(2); else if(line.StartsWith("☑ ")) Editor.SelectedText=line.Substring(2); else if(line.StartsWith("- [ ] ")) Editor.SelectedText="☑ "+line.Substring(6); else Editor.SelectedText="☐ "+line; Editor.Focus(); Queue(); }
 public void PickImage() { using(var dlg=new OpenFileDialog { Filter="Ảnh|*.png;*.jpg;*.jpeg;*.bmp;*.gif",Multiselect=true }) if(dlg.ShowDialog(FindForm())==DialogResult.OK) foreach(string p in dlg.FileNames) { try { using(var im=Image.FromFile(p)) AttachImage(im); } catch { store.Log("note.pick_image_failed"); } } }
 public void AttachImage(Image image) { string name=Guid.NewGuid().ToString("N")+".png"; image.Save(store.ImagePath(name),ImageFormat.Png); Note.Images.Add(name); dirty=true; if(!Flush()) { Note.Images.Remove(name); return; } attachments.LoadNote(Note); }
 public void PasteImage() { try { using(var image=Clipboard.GetImage()) if(image!=null) AttachImage(image); } catch { store.Log("note.rich_paste_failed"); status.Text=DataText.T("Không dán được ảnh","Could not paste image"); } }
 void Remember() { if(PositionChanged!=null&&Visible&&WindowState==FormWindowState.Normal) PositionChanged(); }
 protected override void Dispose(bool disposing) { if(disposing&&autosave!=null) autosave.Dispose(); if(disposing&&previewTimer!=null) previewTimer.Dispose(); base.Dispose(disposing); }
}
}
