import mermaid from '@mermaid-js/mermaid-base'
import flowchart from '@mermaid-js/diagram-flowchart'
import {byId,path,related,isQuestion,num,clip,captures,childrenOf} from './scene'
import {esc,btn,i,icons} from './view'
import {attachCamera,attachDivider} from './tree-camera'
import {questionIdeas} from './inquiry'

mermaid.registerPlugins([flowchart])
let currentTheme
function configureColors(pane){
  const style=getComputedStyle(pane)
  const color=key=>style.getPropertyValue('--'+key).trim()
  const dark=style.colorScheme==='dark'
  if(currentTheme!==dark){
    mermaid.initialize({startOnLoad:false,securityLevel:'strict',htmlLabels:false,theme:'base',
      fontFamily:'Microsoft YaHei UI, PingFang SC, sans-serif',
      themeVariables:{fontSize:'14px',darkMode:dark,primaryColor:color('surface'),primaryTextColor:color('ink'),
        primaryBorderColor:color('edge'),lineColor:color('edge'),edgeLabelBackground:color('panel')},
      flowchart:{curve:'bumpY',diagramPadding:6,useMaxWidth:false,nodeSpacing:16,rankSpacing:22,padding:6,wrappingWidth:168}})
    currentTheme=dark
  }
  return color
}

let renderId=0
const safe=(text,limit)=>clip(text.replace(/[^\p{L}\p{N}，。？（）.、：+*/=∂∇Δ _-]/gu,'').trim(),limit)
function label(t,n){
  if(n.type==='topic')return '主题'
  if(n.type==='source')return '原文 '+(captures(t).indexOf(n)+1)
  if(n.type==='term')return '术语'
  return '第 '+num(t,n)+' 问'
}
function describe(t,n){
  const name=n.type==='source'?n.label:n.title
  return label(t,n)+' · '+name
}
function details(t,pane,n){
  const info=pane.closest('.tree-board').querySelector('.tree-info')
  const current=t.active===n.id
  const jump=(id,caption,cls='')=>{
    const target=byId(t,id)
    return `<button type="button" data-jump="${id}" class="${cls}" title="${esc(describe(t,target))}">${esc(caption)}</button>`
  }
  const prev=n.parent?jump(n.parent,'接着 '+label(t,byId(t,n.parent))):''
  const ref=n.ref?jump(n.ref,'引用 '+label(t,byId(t,n.ref)),'ref-link'):''
  const next=childrenOf(t,n.id)
  const origin=n.type==='topic'
  const prompts=origin?[]:questionIdeas(t,n)
  const id='data-id="'+n.id+'"'
  const actions=origin?btn('path','查看当前思路','simple'):
    btn('preview','看回答','simple',id)+
    (isQuestion(n)&&!current?btn('tree-compare',i('link-2')+'对比提问','simple',id+' title="在当前草稿中引用这个问题，发送前可以修改"'):'')+
    btn('tree-ask',i('corner-down-right')+(current?'继续追问':'从这里问'),'solid',id)
  info.innerHTML=`<div class="tree-links"><b>${current?'当前 · ':''}${label(t,n)}</b>${prev}${ref}
      ${origin?'':'<button type="button" class="plan-toggle" aria-expanded="false">'+i('lightbulb')+'怎么问</button>'}</div>
    <div class="tree-notes">
      <strong tabindex="0" title="${esc(n.title)}">${esc(n.type==='source'?n.original:n.title)}</strong>
      ${n.key?'<p>'+esc(n.key)+'</p>':''}
      ${next.length?'<div class="tree-next"><small>从这里展开</small>'+next.map(c=>jump(c.id,describe(t,c))).join('')+'</div>':''}
      ${!origin?'<div class="linked-ideas"><small>接下来可以问 · 点击填入草稿</small>'+prompts.map((idea,index)=>idea.label==='接着问'?'':btn('tree-ask',idea.label,'',id+' data-index="'+index+'" title="'+esc(idea.text)+'"')).join('')+'</div>':''}
    </div>
    <div class="tree-prompts" hidden><small>选择一个方向，填入草稿后可以修改</small>
      ${prompts.map((idea,index)=>btn('tree-ask','<b>'+esc(idea.label)+'</b><span>'+esc(idea.text)+'</span>','',id+' data-index="'+index+'"')).join('')}</div>
    <div class="tree-actions">${actions}</div>`
  const toggle=info.querySelector('.plan-toggle')
  if(toggle)toggle.onclick=()=>{
    const ideas=info.querySelector('.tree-prompts')
    const show=ideas.hidden
    ideas.hidden=!show
    info.querySelector('.tree-notes').hidden=show
    toggle.setAttribute('aria-expanded',String(show))
    toggle.innerHTML=show?i('arrow-left')+'看思路':i('lightbulb')+'怎么问'
    icons()
  }
  icons()
}
export async function paintMap(t,pane,focus,save,panel,showAll,onSelect) {
  const ticket=++renderId
  const color=configureColors(pane)
  const used=related(t,panel.chosen||t.active)
  const rows=focus?used:t.nodes
  const chart=['flowchart TB'],edges=[],targets=[],amber=[]
  for(const n of rows) {
    const text=label(t,n)+'<br/>'+(safe(n.label||n.title,16)||'查看内容')
    chart.push(`${n.id}["${text}"]`,`class ${n.id} id${n.id}`)
    if(n.parent){
      const from = byId(t,n.parent)
      const type = n.relation && from.type!=='topic' ? '|'+safe(n.relation,10)+'|' : ''
      edges.push(n.parent+' -->'+type+' '+n.id)
      targets.push(n)
    }
    if(n.ref && n.ref!==n.parent){
      amber.push(edges.push(n.ref+' -.->|引用| '+n.id)-1)
      targets.push(null)
    }
  }
  chart.push(...edges)
  if(amber.length)chart.push('linkStyle '+amber.join(',')+' stroke:'+color('bookmark')+',stroke-dasharray:5 4,stroke-width:2px,color:'+color('gold'))
  const {svg}=await mermaid.render('branches'+ticket,chart.join('\n'))
  if(!pane.isConnected || ticket!==renderId)return
  pane.innerHTML=svg
  const graph=pane.querySelector('svg')
  for(const label of graph.querySelectorAll('.edgeLabel')){
    if(label.textContent.trim()==='引用')label.classList.add('reference')
  }
  graph.setAttribute('role','group')
  graph.setAttribute('aria-label','追问关系')
  graph.removeAttribute('width')
  graph.removeAttribute('height')
  const items=new Map()
  const nodes=new Map([...graph.querySelectorAll('.node[data-id]')].map(item=>[item.dataset.id,item]))
  for(const n of rows) {
    const item=nodes.get(n.id)
    items.set(n,item)
    item.dataset.jump=n.id
    item.setAttribute('aria-label',describe(t,n))
    item.setAttribute('role','button')
    item.setAttribute('tabindex','0')
    const title=document.createElementNS(graph.namespaceURI,'title')
    title.textContent=describe(t,n)
    item.prepend(title)
  }
  const lines=graph.querySelectorAll('.edgePaths > g[data-id]')
  const board=pane.closest('.tree-board')
  const removeDivider=attachDivider(board,t.view,save)
  const view=attachCamera(pane,graph,focus?{}:t.view.treeCamera||{},state=>{
    if(!focus){t.view.treeCamera=state;save()}
  })
  function select(id,reveal=true){
    const selected=byId(t,id)
    if(!items.has(selected))return showAll(id)
    panel.chosen=id
    const direct=new Set(path(t,id)),ancestors=new Set(related(t,id))
    for(const [n,item] of items){
      item.classList.toggle('hot',n.id===t.active)
      item.classList.toggle('inspected',n===selected)
      item.classList.toggle('onpath',direct.has(n)&&n.id!==t.active)
      item.classList.toggle('quoted',ancestors.has(n)&&!direct.has(n)&&n.id!==t.active)
      item.setAttribute('aria-current',String(n.id===t.active))
      item.setAttribute('aria-pressed',String(n===selected))
    }
    lines.forEach((line,index)=>line.classList.toggle('active-edge',direct.has(targets[index])))
    details(t,pane,selected)
    onSelect(selected)
    if(reveal)view.locate(items.get(selected),reveal==='center')
  }
  board.addEventListener('click',event=>{
    const target=event.target.closest('[data-jump]')
    if(target)select(target.dataset.jump)
    if(event.target.closest('[data-map=locate]'))select(t.active,false)
  })
  select(panel.chosen||t.active,panel.reveal||false)
  panel.reveal=false
  const count=t.nodes.length,topic=t.name
  pane.dataset.ready='true'
  return {select,disconnect(){removeDivider();view.disconnect()},canReuse:()=>!focus&&pane.isConnected&&count===t.nodes.length&&topic===t.name}
}
