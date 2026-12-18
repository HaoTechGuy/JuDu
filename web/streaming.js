import {$,nameOf} from './view.js'

function relativeTop(node,pane){
  return node.getBoundingClientRect().top-pane.getBoundingClientRect().top
}

export class InlineAnswer {
  constructor(){
    this.article=$('#generating')
    this.partial=$('#partial')
    this.jump=$('#follow-answer')
    this.latest=$('#latest-answer')
    const answer=$('#answer')
    this.latest.addEventListener('click',()=>{
      this.latest.hidden=true
      answer.scrollTop+=relativeTop(answer.querySelector(':scope > .answerhead'),answer)-10
    })
    answer.addEventListener('scroll',()=>{
      if(this.latest.hidden||!answer.clientHeight)return
      const title=answer.querySelector(':scope > h2')
      if(title&&relativeTop(title,answer)<answer.clientHeight-30)this.latest.hidden=true
    },{passive:true})
    this.jump.addEventListener('click',()=>{
      if(!this.pane)return
      const end=this.pane.scrollHeight-this.pane.clientHeight
      this.pane.scrollTop=this.following()?Math.min(this.originalTop,end-32):end
      this.updateButton()
    })
    this.updateButton=()=>{
      if(!this.pane)return
      this.jump.hidden=this.pane.scrollHeight<=this.pane.clientHeight+12
      this.jump.textContent=this.following()?'回看上文':'查看新回答'
    }
  }
  following(){
    return this.pane.scrollHeight-this.pane.clientHeight-this.pane.scrollTop<=12
  }
  start(kind,question){
    this.kind=kind
    this.latest.hidden=true
    const pane=this.pane=$(kind==='ask'?'#answer':'#capture')
    this.originalTop=pane.scrollTop
    this.partial.hidden=true
    this.partial.textContent=''
    $('#sent-question').textContent=kind==='ask'?question:'整段意思'
    $('#dock').hidden=false
    $('#activity').hidden=false
    $('#reader').classList.add('generating')
    pane.setAttribute('aria-busy','true')
    pane.append(this.article)
    this.article.hidden=false
    pane.scrollTop=pane.scrollHeight
    pane.addEventListener('scroll',this.updateButton,{passive:true})
    this.observer=new ResizeObserver(this.updateButton)
    this.observer.observe(pane)
    this.updateButton()
  }
  write(text){
    if(!this.pane||!text||this.partial.textContent===text)return
    const follow=this.following()
    this.partial.hidden=false
    this.partial.textContent=text
    if(follow)this.pane.scrollTop=this.pane.scrollHeight
    this.updateButton()
  }
  detach(){
    this.observer.disconnect()
    this.pane.removeEventListener('scroll',this.updateButton)
    this.pane.removeAttribute('aria-busy')
    this.article.hidden=true
    $('#activity').append(this.article)
    this.pane=null
  }
  cancel(){
    const pane=this.pane
    this.detach()
    pane.scrollTop=this.originalTop
  }
  complete(t,parent,article){
    const pane=this.pane
    const bodyTop=this.partial.hidden?0:relativeTop(this.partial,pane)
    const lookingBack=!this.following()&&relativeTop(this.article,pane)>0
    const first=pane.querySelector(':scope > .answerhead')
    const previousTop=first?relativeTop(first,pane):0
    this.detach()
    let previous
    if(this.kind==='ask'){
      // 只保留直接上文，更早的问答仍可从树上查看。
      previous=document.createElement('details')
      previous.className='previous-answer'
      previous.dataset.article=article.id
      previous.open=true
      const heading=document.createElement('summary')
      heading.textContent='上文 · '+nameOf(t,parent)
      previous.append(heading)
      if(parent.type==='term'){
        const note=document.createElement('p')
        note.className='conclusion'
        note.textContent=parent.word+' · '+parent.text
        previous.append(note)
      }
      for(const child of [...pane.children]){
        if(!child.matches('.previous-answer'))previous.append(child)
      }
    }
    const latest=this.latest
    return {
      previous,
      scroll(box){
        const prose=box.querySelector(':scope > .prose')
        const header=box.querySelector(':scope > .answerhead')
        if(lookingBack&&first?.isConnected){
          box.scrollTop+=relativeTop(first,box)-previousTop
          latest.hidden=relativeTop(box.querySelector(':scope > h2'),box)<box.clientHeight-30
        }else if(bodyTop<0&&prose){
          box.scrollTop+=relativeTop(prose,box)-bodyTop
        }else if(previous&&header){
          box.scrollTop+=relativeTop(header,box)-10
        }else box.scrollTop=0
      }
    }
  }
}
