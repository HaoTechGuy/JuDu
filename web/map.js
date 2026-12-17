import mermaid from '@mermaid-js/mermaid-base'
import flowchart from '@mermaid-js/diagram-flowchart'
import {byId,path,related,isQuestion,num} from './scene'

mermaid.registerPlugins([flowchart])
mermaid.initialize({startOnLoad:false,securityLevel:'strict',htmlLabels:false,theme:'base',
  fontFamily:'Microsoft YaHei UI, PingFang SC, sans-serif',
  themeVariables:{fontSize:'14px',primaryColor:'#fff',primaryTextColor:'#254c43',
    primaryBorderColor:'#bfd1c9',lineColor:'#afc4ba',edgeLabelBackground:'#fafbf9'},
  flowchart:{curve:'bumpY',diagramPadding:8,useMaxWidth:false,nodeSpacing:18,rankSpacing:39,padding:9,wrappingWidth:145}})

let renderId=0
const safe = text => Array.from(text.replace(/[^\p{L}\p{N}，。？（）.]/gu,'')).slice(0,9).join('')
export async function paintMap(t,pane,focus) {
  const ticket=++renderId
  const direct=path(t,t.active)
  const used=related(t,t.active)
  const rows = focus ? used : t.nodes
  const chart=['flowchart TB'],edges=[],green=[],amber=[]
  for(const n of rows) {
    const text = (isQuestion(n) ? num(t,n)+'　':'')+(safe(n.label)||'问题')
    chart.push(`${n.id}["${text}"]`,`class ${n.id} id${n.id}`)
    if(n.parent){
      const from = byId(t,n.parent)
      const type = n.relation && from.type!=='topic' ? '|'+safe(n.relation)+'|' : ''
      const index = edges.push(n.parent+' ---'+type+' '+n.id)-1
      if(direct.includes(n))green.push(index)
    }
    if(n.ref && n.ref!==n.parent)amber.push(edges.push(n.ref+' -.-|引用| '+n.id)-1)
  }
  chart.push(...edges)
  if(green.length)chart.push('linkStyle '+green.join(',')+' stroke:#11705f,stroke-width:2.5px,color:#17614b')
  if(amber.length)chart.push('linkStyle '+amber.join(',')+' stroke:#c08028,stroke-dasharray:5 4,stroke-width:2px,color:#90500d')
  const {svg}=await mermaid.render('branches'+ticket,chart.join('\n'))
  if(!pane.isConnected || ticket!==renderId)return
  pane.innerHTML=svg
  const graph=pane.querySelector('svg')
  graph.setAttribute('role','group')
  graph.setAttribute('aria-label','追问关系')
  for(const n of rows) {
    const item=graph.querySelector('.node.id'+n.id)
    item.classList.add(n.id===t.active?'hot':direct.includes(n)?'onpath':used.includes(n)?'quoted':'other')
    item.dataset.preview=n.id
    item.setAttribute('aria-label',n.title)
    item.setAttribute('role','button')
    item.setAttribute('tabindex','0')
  }
  const {width,height}=graph.viewBox.baseVal
  const scale=Math.max(.8,Math.min(1.14,(pane.clientWidth-8)/width,(pane.clientHeight-12)/height))
  graph.style.width=width*scale+'px'
  graph.style.height=height*scale+'px'
  const node=graph.querySelector('.node.hot')
  if(node){
    const r=node.getBoundingClientRect(), bounds=pane.getBoundingClientRect()
    pane.scrollTop+= Math.max(0,r.bottom-bounds.bottom+16)
    pane.scrollLeft+= Math.max(0,r.right-bounds.right+18)
  }
  pane.dataset.ready='true'
}
