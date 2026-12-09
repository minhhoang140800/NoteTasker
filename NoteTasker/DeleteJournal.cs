using System;using System.Linq;using System.Collections.Generic;
namespace NoteTasker {
public class DeleteBatch {public DateTime At=DateTime.UtcNow;public List<Note> Notes=new List<Note>();}
public static class DeleteJournal {
 static Note Snapshot(Note n){var copy=n.Copy();copy.Id=n.Id;return copy;}
 public static void Prune(Database data,DateTime now){data.DeletedUndo=(data.DeletedUndo??new List<DeleteBatch>()).Where(b=>b.At<=now&&now-b.At<TimeSpan.FromMinutes(5)).ToList();}
 public static bool Available(Store store){Prune(store.Data,DateTime.UtcNow);return store.Data.DeletedUndo.Any(b=>b.Notes.Any(n=>!store.Data.Notes.Any(x=>x.Id==n.Id)));}
 public static void Delete(Store store,IEnumerable<Note> notes){var items=notes.Where(n=>store.Data.Notes.Contains(n)).Distinct().ToList();if(items.Count==0)return;var previous=store.Data.Notes.ToList();var journal=store.Data.DeletedUndo.ToList();store.Data.DeletedUndo.Add(new DeleteBatch{Notes=items.Select(n=>Snapshot(n)).ToList()});foreach(var n in items)store.Data.Notes.Remove(n);try{store.Save();}catch{store.Data.Notes=previous;store.Data.DeletedUndo=journal;throw;}}
 public static List<Note> Restore(Store store,DateTime now){var previous=store.Data.Notes.ToList();var journal=store.Data.DeletedUndo.ToList();Prune(store.Data,now);var restored=new List<Note>();while(store.Data.DeletedUndo.Count>0&&restored.Count==0){int i=store.Data.DeletedUndo.Count-1;var batch=store.Data.DeletedUndo[i];store.Data.DeletedUndo.RemoveAt(i);restored=batch.Notes.Where(n=>!store.Data.Notes.Any(x=>x.Id==n.Id)).Select(n=>Snapshot(n)).ToList();}if(restored.Count==0)return restored;store.Data.Notes.AddRange(restored);try{store.Save();}catch{store.Data.Notes=previous;store.Data.DeletedUndo=journal;throw;}store.Log("note.delete_undone count="+restored.Count);return restored;}
}
}
