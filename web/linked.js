import {byId,captures,childrenOf,questions,isQuestion,sourceOf,clip} from './scene.js'
import {$,answer,quote,esc,btn,i,icons,nameOf,preview,merged} from './view.js'

function overview(t){
  return `<h2>${esc(t.name)}</h2>
    <small>${captures(t).length} 次拾取 · ${questions(t).length} 次追问</small>
    ${t.summary.length?'<h3>综合答案</h3><p>'+esc(merged(t.summary))+'</p>':''}
    <h3>从原文开始</h3>${captures(t).map(n=>preview(n.id,
      esc(nameOf(t,n))+' · '+esc(clip(n.original,64))+i('arrow-up-right'),'next-btn')).join('')}`
}

function previewBody(t,node,labels){
  if(node.type==='topic')return overview(t)
  const children=childrenOf(t,node.id)
  const onward=children.length?'<div class="next"><small>从这里问过</small>'+
    children.map(n=>preview(n.id,esc(n.title)+i('arrow-up-right'),'next-btn')).join('')+'</div>':''
  const restore=isQuestion(node)&&node!==questions(t).at(-1)?
    btn('restore',i('undo-2')+'回到'+nameOf(t,node)+'时的进度','restore',`data-id="${node.id}"`):''
  return answer(t,node,labels)+onward+restore
}

function footer(t,node){
  if(node.type==='topic')return ''
  const attr='data-id="'+node.id+'"'
  const compare=isQuestion(node)?btn('ref',i('link-2')+'引用','simple',attr+' title="引用到原来正在编辑的问题"')+
    btn('tree-compare','对比提问','simple',attr+' title="引用这条回答，将对比问题加入原来的草稿"'):''
  const follow=t.drafts[node.id]?.text?'继续草稿':'从这里问'
  return `<footer>${compare}<span class="spacer"></span>${btn('tree-ask',i('corner-down-right')+follow,'solid',attr)}</footer>`
}

export function clearLinked(){
  const pane=$('#branch-pane')
  if(pane.hidden)return
  $('#explain-selected').hidden=true
  pane.hidden=true
  pane.replaceChildren()
  delete pane.dataset.node
  $('#reader').classList.remove('reviewing')
}

export function showLinked(t,node,labels){
  const active=byId(t,t.active)
  if(active===node)return clearLinked()
  const pane=$('#branch-pane')
  const root=node.type==='topic'
  const original=root?'':quote(sourceOf(t,node),labels,node.word)
  const back='返回'+nameOf(t,active)+(t.drafts[t.active]?.text?' · 有草稿':'')
  pane.dataset.node=node.id
  pane.innerHTML=`<div class="branch-header line" aria-live="polite">
      <strong>${i('git-fork')} 回看${esc(root?'主题':nameOf(t,node))}</strong>
      ${btn('return-current',i('arrow-left')+'<span>'+esc(back)+'</span>','simple','title="返回正在追问的位置（Esc）"')}
    </div>
    <div class="branch-body">
      ${original?'<aside class="branch-original"><b>这次拾取的原文</b>'+original+'</aside>':''}
      <section class="branch-result">
        <div id="branch-definition" hidden></div>
        <article tabindex="0" class="branch-article scroll review">${previewBody(t,node,labels)}</article>
        ${footer(t,node)}
      </section>
    </div>`
  $('#reader').classList.add('reviewing')
  pane.hidden=false
  icons()
  return pane
}

export function previewTerm(source,index){
  const term=source.terms[index]
  const box=$('#branch-definition')
  const dismiss=!box.hidden&&box.dataset.index===index
  box.hidden=dismiss
  box.dataset.index=index
  for(const el of document.querySelectorAll('#branch-pane [data-act=term]')){
    el.classList.toggle('marked',!dismiss&&el.dataset.index===index)
  }
  if(dismiss)return
  box.innerHTML=`<div class="line"><strong>${esc(term.word)}</strong><span class="spacer"></span>
    ${btn('ask-preview-term','追问这个词','simple',`data-source="${source.id}" data-index="${index}"`)}
    ${btn('hide-preview-term',i('x'),'square','title="收起词义"')}</div>
    <p>${esc(term.definition)}</p>${term.role!==term.definition?'<p>'+esc(term.role)+'</p>':''}`
  icons()
}

export function closePreviewTerm(){
  const box=$('#branch-definition')
  if(!box||box.hidden)return false
  box.hidden=true
  for(const el of document.querySelectorAll('#branch-pane .marked'))el.classList.remove('marked')
  return true
}
