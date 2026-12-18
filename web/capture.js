import {$,esc} from './view.js'
import {clip} from './scene.js'

export function joinSelection(before,incoming){
  const separator=before&&!before.endsWith('\n')&&!incoming.startsWith('\n')?'\n':''
  return before+separator+incoming
}

export function pasteLength(value,start,end,text){
  return value.length-(end-start)+text.replace(/\r\n?/g,'\n').length
}

// 撤销只保留当前主题的一次更改，开始编辑或发送原文后即清除。
export class CaptureHistory {
  save(topic,next,cursor,scroll){
    this.last={topic,before:topic.input,after:next,cursor,scroll}
  }
  available(topic){
    return !!this.last&&this.last.topic===topic&&this.last.after===topic.input
  }
  clear(){this.last=null}
  restore(topic){
    if(!this.available(topic))throw Error('当前输入已更改，无法撤销。')
    const value=this.last
    this.clear()
    return value
  }
}

export function chooseCapture(before,incoming,limit,dialog,apply){
  const joined=joinSelection(before,incoming)
  const allowed=joined.length<=limit
  const preview=(name,text)=>`<div class="capture-preview"><small>${name} · ${text.length} 字符</small><p>${esc(clip(text,140))}</p></div>`
  dialog('如何处理新拾取的文字？','<div class="capture-choices">'+preview('当前输入',before)+preview('新拾取',incoming)+
    (allowed?'':'<p>合并后超过 '+limit+' 个字符，可以替换原文或取消。</p>')+'</div>',
  allowed?'追加到末尾':'替换原文',()=>apply(allowed?joined:incoming))
  if(allowed){
    const replace=document.createElement('button')
    replace.type='button'
    replace.className='plain'
    replace.textContent='替换原文'
    replace.onclick=()=>{apply(incoming);$('#modal').close()}
    $('#task [type=submit]').before(replace)
  }
}
