export function arrowBoundary(e){
 if(e.ctrlKey||e.metaKey||e.altKey||!['ArrowUp','ArrowDown'].includes(e.key))return;
 const root=e.currentTarget,up=e.key==='ArrowUp';
 if(root.tagName==='TEXTAREA'){
  const start=root.selectionStart,end=root.selectionEnd,pos=up?start:end;
  const mirror=document.createElement('div'),style=getComputedStyle(root);
  for(const key of ['fontFamily','fontSize','fontWeight','fontStyle','lineHeight','letterSpacing','textIndent','paddingTop','paddingRight','paddingBottom','paddingLeft','boxSizing','wordSpacing','tabSize'])mirror.style[key]=style[key];
  Object.assign(mirror.style,{position:'fixed',visibility:'hidden',pointerEvents:'none',left:'-99999px',top:'0',width:root.clientWidth+'px',whiteSpace:'pre-wrap',overflowWrap:'break-word'});
  const mark=()=>{const span=document.createElement('span');span.textContent='\u200b';mirror.append(span);return span;};
  const first=mark();mirror.append(document.createTextNode(root.value.slice(0,pos)));const caret=mark();mirror.append(document.createTextNode(root.value.slice(pos)));const last=mark();document.body.append(mirror);
  const edge=up?caret.offsetTop===first.offsetTop:caret.offsetTop===last.offsetTop;mirror.remove();if(!edge)return;
  e.preventDefault();const target=up?0:root.value.length;root.setSelectionRange(e.shiftKey?Math.min(start,target):target,e.shiftKey?Math.max(end,target):target);return;
 }
 const selection=getSelection();if(!selection?.rangeCount||!root.contains(selection.anchorNode))return;
 const caret=selection.getRangeAt(0).getBoundingClientRect(),all=document.createRange();all.selectNodeContents(root);const bounds=all.getBoundingClientRect();
 if(up?caret.top>bounds.top+2:caret.bottom<bounds.bottom-2)return;
 e.preventDefault();if(e.shiftKey)selection.extend(root,up?0:root.childNodes.length);else{all.collapse(up);selection.removeAllRanges();selection.addRange(all);}
}

export function bulletBackspace(e){
 if(e.defaultPrevented||e.isComposing||e.key!=='Backspace'||e.ctrlKey||e.metaKey||e.altKey||e.shiftKey)return;
 const root=e.currentTarget,selection=getSelection();if(!selection?.isCollapsed||!selection.rangeCount)return;
 const node=selection.anchorNode,element=node?.nodeType===3?node.parentElement:node,li=element?.closest('li');if(!li||!root.contains(li))return;
 const before=document.createRange();before.selectNodeContents(li);before.setEnd(selection.anchorNode,selection.anchorOffset);if(before.toString().replaceAll('\u200b','').length)return;
 e.preventDefault();document.execCommand('insertUnorderedList',false);root.dispatchEvent(new Event('input',{bubbles:true}));
}
