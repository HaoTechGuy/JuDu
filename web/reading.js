// 输入、当前页面和阅读位置属于同一个主题。只保留最近访问过的位置。
export function openMode(topic){
  if(!topic.active)return 'capture'
  return topic.view?.mode || (topic.input?'capture':'read')
}

export function appendDefinition(existing,selected,limit=2000){
  const question='“'+selected+'”在这里是什么意思？请结合上下文解释。'
  const text=existing+(existing&&!existing.endsWith('\n')?'\n':'')+question
  if(text.length>limit)throw Error('草稿长度已接近上限。请缩短草稿后再追加。')
  return text
}

export function appendQuestion(before,question,limit=2000){
  if(!question||before.trimEnd().endsWith(question))return before
  const text=before+(before&&!before.endsWith('\n')?'\n':'')+question
  if(text.length>limit)throw Error('加上这句会超过草稿上限。已保留你的原问题，请缩短后再试。')
  return text
}

const positions=new WeakMap()

// 只响应用户展开的材料，恢复阅读记录时沿用原有位置。
export function toggleEvidence(summary){
  const details=summary.parentElement
  const pane=details.closest('#answer,.scroll.review')
  const top=pane.scrollTop
  details.open=!details.open
  if(!details.open){
    if(positions.has(details))pane.scrollTop=positions.get(details)
    positions.delete(details)
    return
  }
  positions.set(details,top)
  const bounds=pane.getBoundingClientRect()
  const start=summary.getBoundingClientRect().top-8
  const bottom=details.getBoundingClientRect().bottom+32
  if(start>=bounds.top&&bottom<=bounds.bottom)return
  const text=[...details.querySelectorAll('.source-preview,.source-text,blockquote')]
    .find(node=>node.getClientRects().length).getBoundingClientRect()
  // 小窗口优先显示正文开头，其余空间保留标题和上下文。
  const end=text.top+Math.min(72,text.height,Math.max(0,pane.clientHeight-16))+8
  const shift=Math.min(start-bounds.top,Math.max(0,bottom-bounds.bottom))
  pane.scrollTop+=Math.max(shift,end-bounds.bottom)
}

export class ReadingPosition {
  constructor(source,answer,summary,editor){
    this.source=source
    this.answer=answer
    this.summary=summary
    this.editor=editor
    this.page=null
  }
  changeTerm(n,cursor,anchor){
    this.page={...this.page,id:n.id}
    for(const el of document.querySelectorAll('#answer [data-act=term],#workspace-source [data-act=term]')){
      const marked=el.textContent===n.word
      if(el.classList.contains('word'))el.classList.toggle('marked',marked)
      else el.setAttribute('aria-pressed',String(marked))
    }
    this.editor.setSelectionRange(cursor,cursor)
    if(n.word&&anchor&&this.answer.contains(anchor)){
      const box=this.answer.getBoundingClientRect()
      const rect=anchor.getBoundingClientRect()
      if(rect.bottom>box.bottom)this.answer.scrollTop+=rect.bottom-box.bottom+8
      else if(rect.top<box.top)this.answer.scrollTop+=rect.top-box.top-8
    }
  }
  remember(){
    const page=this.page
    if(!page)return
    const {t,article,mode}=page
    const view=t.view
    if(mode==='capture'){
      view.inputTop=this.source.scrollTop
      view.inputCursor=this.source.selectionStart
      return
    }
    if(this.answer.closest('.reviewing'))return
    const prior=this.answer.querySelector(':scope > .previous-answer')
    const offset=prior?this.answer.querySelector(':scope > .answerhead').getBoundingClientRect().top-prior.getBoundingClientRect().top:0
    const record={id:article,y:Math.max(0,this.answer.scrollTop-offset),
      details:Array.from(this.answer.querySelectorAll('details')).filter(node=>!node.closest('.previous-answer')).map(node=>node.open),
      cursor:this.editor.selectionStart}
    view.spots=[record,...view.spots.filter(v=>v.id!==article)].slice(0,32)
    const box=this.summary.querySelector('.s-text')
    if(box&&!box.hidden)view.summaryTop=box.scrollTop
  }
  restore(t,mode,folded,article=t.active,arrival){
    const view=t.view||={spots:[]}
    view.mode=mode
    view.folded=folded
    const id=t.active
    const page=this.page={t,id,article,mode}
    if(mode==='capture'){
      const cursor=view.inputCursor??t.input.length
      this.source.setSelectionRange(cursor,cursor)
      this.source.scrollTop=view.inputTop||0
      return
    }
    const place=view.spots.find(v=>v.id===article)
    if(place){
      this.answer.querySelectorAll('details').forEach((node,j)=>{
        if(j<place.details.length)node.open=place.details[j]
      })
    }
    const pos=t.drafts[id]?.pos??place?.cursor??0
    this.editor.setSelectionRange(pos,pos)
    const apply=()=>{
      if(this.page!==page)return
      if(arrival)arrival.scroll(this.answer)
      else this.answer.scrollTop=place?.y||0
      const box=this.summary.querySelector('.s-text')
      if(box&&!box.hidden)box.scrollTop=view.summaryTop||0
    }
    apply()
    requestAnimationFrame(apply)
  }
}
