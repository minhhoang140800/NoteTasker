export const UNDO_MS=8000;
export function pruneUndo(state,now=Date.now()){state.deletedUndo=(state.deletedUndo||[]).filter(b=>Number.isFinite(b.at)&&b.at<=now&&now-b.at<UNDO_MS);return state.deletedUndo;}
export function captureDeletes(state,updates,now=Date.now()){pruneUndo(state,now);const notes=updates.filter(u=>u.deleted&&state.records[u.note.Id]&&!state.records[u.note.Id].deleted).map(u=>structuredClone(state.records[u.note.Id].note));if(notes.length)state.deletedUndo.push({at:now,notes});}
export function takeUndo(state,now=Date.now()){pruneUndo(state,now);while(state.deletedUndo.length){const batch=state.deletedUndo.pop(),notes=batch.notes.filter(n=>state.records[n.Id]?.deleted).map(n=>structuredClone(n));if(notes.length)return notes;}return [];}
export function canUndo(state,now=Date.now()){return pruneUndo(state,now).some(b=>b.notes.some(n=>state.records[n.Id]?.deleted));}
