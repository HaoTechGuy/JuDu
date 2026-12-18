import {createIcons,Keyboard,Globe,Scan,Sun,Moon,BookOpenText,Pin,Minus,Square,Settings2,History,X,ChevronDown,ChevronRight,ChevronLeft,Maximize2,Minimize2,LocateFixed,
  Sparkles,Monitor,BrainCircuit,Landmark,Magnet,Boxes,FlaskConical,Sigma,PenLine,Calculator,ListChecks,GraduationCap,ChartNoAxesCombined,Puzzle,Library,ExternalLink,
  GripHorizontal,ArrowRight,ArrowLeft,ArrowUp,ArrowUpRight,ScanText,Link2,ClipboardPaste,TextQuote,
  Copy,Check,Plus,Route,CornerDownRight,GitFork,Search,Archive,Undo2,BookMarked,Lightbulb} from 'lucide'
import {byId,captures,num,questions,sourceOf,isQuestion,related,align,clip,childrenOf} from './scene.js'
export const $=s=>document.querySelector(s)
const iconOptions={icons:{Keyboard,Globe,Scan,Sun,Moon,BookOpenText,Pin,Minus,Square,Settings2,History,X,ChevronDown,ChevronRight,ChevronLeft,Maximize2,Minimize2,LocateFixed,
  Sparkles,Monitor,BrainCircuit,Landmark,Magnet,Boxes,FlaskConical,Sigma,PenLine,Calculator,ListChecks,GraduationCap,ChartNoAxesCombined,Puzzle,Library,ExternalLink,
  GripHorizontal,ArrowRight,ArrowLeft,ArrowUp,ArrowUpRight,ScanText,Link2,ClipboardPaste,TextQuote,
  Copy,Check,Plus,Route,CornerDownRight,GitFork,Search,Archive,Undo2,BookMarked,Lightbulb},attrs:{'aria-hidden':'true','stroke-width':1.8}}
export function icons(){
  if(!$('i[data-lucide]'))return
  createIcons(iconOptions)
  // Lucide 会保留占位属性。移除后只需处理下一次新增的图标。
  for(const icon of document.querySelectorAll('svg[data-lucide]'))icon.removeAttribute('data-lucide')
}
export const esc=value=>String(value??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;').replaceAll("'",'&#39;')
export const i=name=>`<i data-lucide="${name}"></i>`
export const btn=(act,text,cls='plain',attr='')=>`<button type="button" class="${cls}" data-act="${act}" ${attr}>${text}</button>`
export const preview=(id,text,cls='simple',tip='')=>btn('preview',text,cls,`data-id="${id}" title="${esc(tip)}"`)
export const nameOf=(t,n)=>isQuestion(n)?'第 '+num(t,n)+' 问':n.type==='source'?'第 '+(captures(t).indexOf(n)+1)+' 次拾取':n.type==='term'?clip(n.word,10):'主题起点'
export const merged=parts=>parts.map(p=>p.text).join('\n')
export function summary(t,collapsed) {
  const items=questions(t)
  const paragraphs=t.summary.map(p=>{
    const refs=(p.refs.length>4?btn('history','…','cite','title="查看相关问题"'):'')+
      p.refs.slice(-4).map(r=>preview(items[r-1].id,r,'cite',items[r-1].title)).join('')
    const fresh=t.previous.length&&p.refs.includes(items.length)&&!t.previous.some(x=>x.text===p.text)
    return `<p><span class="${fresh?'fresh':''}">${esc(p.text)}</span>${refs}</p>`
  }).join('')
  return `<div class="line top-line">${btn('fold',i('book-open-text')+'综合答案'+i('chevron-down'),'fold','aria-expanded="'+(!collapsed)+'"')}
    <span class="meta">${items.length} 次追问</span><span class="spacer"></span>
    ${t.previous.length?btn('compare','查看变化','compare'):''}
    ${btn('copy-all',i('copy'),'square','aria-label="复制综合答案" title="复制综合答案"')}</div>
    <div class="s-text" ${collapsed?'hidden':''}>${paragraphs}</div>`
}

function terms(text,src,marked) {
  const list=src.terms.map((t,index)=>({...t,index})).sort((a,b)=>b.word.length-a.word.length)
  const out=[]
  let cursor=0
  while(cursor<text.length){
    let next=text.length,match
    for(const entry of list){
      const index=text.indexOf(entry.word,cursor)
      if(index>=cursor && index<next){next=index;match=entry}
    }
    out.push(esc(text.slice(cursor,next)))
    if(!match)break
    out.push(btn('term',esc(match.word),'word'+(marked===match.word?' marked':''),`data-source="${src.id}" data-index="${match.index}" title="${esc(match.definition)}"`))
    cursor=next+match.word.length
  }
  return out.join('')
}
export function quote(src,labels,word='') {
  const spans=align(src.original,src.groups).map(([part,role],j)=>{
    if(!role)return `<span class="separator">${esc(part)}</span>`
    return `<span class="group g${j%5}"><small class="role">${esc(role)}</small><span>${terms(part,src,word)}</span></span>`
  }).join('')
  const chips=src.terms.map((v,j)=>btn('term',esc(v.word),'smallbtn',`data-index="${j}" data-source="${src.id}" aria-pressed="${word===v.word}" title="${esc(v.definition)}"`)).join('')
  return `<div class="quote"><div class="line"><span class="domain">${esc(src.field)}</span><span class="spacer"></span>
    ${btn('labels','句子提示<span class="toggle"></span>','togglewrap'+(labels?' checked':''),'aria-pressed="'+labels+'"')}</div>
    <div class="phrases">${labels?'<div class="sentence annotated">'+spans+'</div>':terms(src.original,src,word)}</div>
    ${chips?'<div class="words">'+chips+'</div>':''}
    ${!chips?'<small class="term-note">可以选中原文里的词语继续追问。</small>':
      src.skippedTerms?'<small class="term-note">'+src.skippedTerms+' 个术语无法在原文中定位。可以选中文字继续追问。</small>':''}</div>`
}
function sources(t,n) {
  const src=sourceOf(t,n)
  const saved=n.type==='term'?byId(t,n.parent):n
  const materials=saved.materials||[]
  const rows=[...materials,{id:'O',kind:'用户原文',title:nameOf(t,src),text:src.original}]
  const matched=n.evidence||[]
  const webCount=materials.filter(row=>row.site).length
  const hint=(webCount?webCount+' 份网页 · ':'')+(materials.length?'共 '+materials.length+' 份材料':'仅有原文')+(matched.length?' · '+matched.length+' 条摘录':'')
  const finance=src.field==='金融'
  return `<details class="evidence" ${finance||saved.openEvidence?'open':''}><summary>${i('library')}事实来源 <small>${hint}</small>${i('chevron-down')}</summary>
    ${saved.webSearch?'<div class="web-record">'+i('globe')+' '+esc(saved.webSearch.query)+'</div>':''}
    ${rows.map((r,j)=>{
      const links=matched.filter(e=>e.id===r.id)
      const original=r.id==='O'
      const action=original?preview(src.id,'对照原文'+i('arrow-up-right'),'source-link'):
        r.url?btn('open-source','打开原网页'+i('external-link'),'source-link',`data-id="${esc(saved.id)}" data-index="${j}" title="${esc(r.url)}"`):''
      const excerpt=clip(r.text,120)
      const expand=links.length||excerpt!==r.text
      return `<div class="source-item">
        <small>${esc(r.id)} · ${esc(r.kind)}${r.date?' · '+esc(r.date):''} · ${links.length?'摘录匹配':'未匹配摘录'}</small>
        ${r.site?'<div class="web-site">'+esc(r.site)+' · 检索于 '+esc(new Date(r.retrieved).toLocaleString('zh-CN'))+'</div>':''}
        <strong>${esc(r.title)}</strong>
        ${links.length?links.map(e=>'<blockquote>'+esc(e.quote)+'</blockquote><p><b>对应回答</b> '+esc(e.claim)+'</p>').join(''):
          '<p class="'+(expand?'source-preview':'source-text')+'">'+esc(excerpt)+'</p>'}
        ${expand?'<details><summary>'+i('chevron-right')+'<span>查看材料</span><span>收起材料</span></summary><p class="source-text">'+esc(r.text)+'</p></details>':''}
        ${action}</div>`
    }).join('')}
    <p class="source-note">${materials.length?'':'这次回答没有记录外部参考材料。'}${matched.length?'摘录只核对了文字，结论仍需结合上下文判断。':'没有匹配到可核对的摘录，结论待核实。'}${n.rejected?' 已排除 '+n.rejected+' 条无法匹配的引用。':''}</p>
    ${finance?'<div class="finance-note">金融数据和推断需查原始披露。概念摘要无法证明公司业绩或未来收益。</div>':''}
    </details>`
}
function response(t,n,marked) {
  const src=sourceOf(t,n)
  const extra=n.background?.length?`<section class="background"><strong>${i('lightbulb')}补充知识</strong>
    ${n.background.map((a,j)=>`<details ${j===0&&n.type==='source'&&!n.compactNotes&&!n.openEvidence?'open':''}><summary>${esc(a.title)}</summary><p>${terms(a.text,src,marked)}</p></details>`).join('')}</section>`:''
  return `<p class="prose">${terms(n.text,src,marked)}</p>
    ${n.example?'<div class="reader-example"><strong>举个例子</strong><p>'+terms(n.example,src,marked)+'</p></div>':''}
    ${n.formula?`<div class="math" data-formula>${esc(n.formula)}</div>`:''}
    ${n.key!==n.text?`<p class="conclusion">${n.type==='term'?'<b>在这句话里</b> ':''}${terms(n.key,src,marked)}</p>`:''}${src.field==='金融'||n.openEvidence?sources(t,n)+extra:extra+sources(t,n)}`
}
export function meaning(n,article,hasDraft){
  const title=hasDraft?'返回草稿':article.type==='source'?'返回原文':'返回回答'
  return `<div class="meaning-head"><h2>${esc(n.word)}</h2>${n.english&&n.english!==n.word?'<small>'+esc(n.english)+'</small>':''}
    <span class="spacer"></span><button type="button" class="simple" id="mark-term" data-act="mark-term" hidden></button>${btn('dismiss-term',i('arrow-left')+title,'simple','title="返回阅读（Esc）"')}</div>
    <div class="meaning-text"><p>${esc(n.text)}</p>${n.key!==n.text?'<p><b>在这句话里</b> '+esc(n.key)+'</p>':''}</div>`
}
export function answer(t,n,labels,marked=''){
  const parent=byId(t,n.parent)
  const ref=byId(t,n.ref)
  const src=sourceOf(t,n)
  const origin=parent&&parent!==src&&parent.type!=='topic'?preview(parent.id,i('corner-down-right')+esc(nameOf(t,parent)),'origin-btn',parent.title):''
  const cross=ref?preview(ref,i('link-2')+'引用'+nameOf(t,ref),'origin-btn amber',ref.title):''
  const head=n.type==='source'?'整段意思':esc(n.title)
  const websites=n.materials?.filter(row=>row.site).length
  return `<div class="line answerhead"><strong>${esc(nameOf(t,n))}</strong>${origin}${cross}<span class="spacer"></span>
    ${websites?btn('web-evidence',i('globe')+'网页 '+websites,'origin-btn','title="查看本次提供给模型的网页片段"'):''}
    ${n.type!=='source'?btn('read-original',i('text-quote')+'返回原文','origin-btn',`data-id="${esc(src.id)}"`):''}
    ${btn('copy',i('copy'),'square',`data-id="${n.id}" aria-label="复制回答" title="复制回答"`)}</div>
    ${n.type==='source'?quote(n,labels,marked):''}
    ${n.skill?'<div class="used-skill">'+i('sparkles')+esc(n.skill)+' · '+esc(src.field)+(n.personalized?btn('profile','已参考画像','profile-link','title="查看阅读画像"'):'')+'</div>':''}
    <h2>${head}${n.english&&n.english!==n.word?`<span class="en">${esc(n.english)}</span>`:''}</h2>
    ${response(t,n,marked)}`
}
export function dock(t,d){
  const prev=byId(t,t.trail.at(-1))
  const n=byId(t,t.active)
  const ref=byId(t,d.ref)
  const previous=prev?'回到'+nameOf(t,prev)+(t.drafts[prev.id]?.text?' · 草稿':''):''
  const back=prev?btn('back',i('arrow-left')+'<span>'+esc(previous)+'</span>','return',`title="${esc(previous)}" aria-label="${esc(previous)}"`):''
  const target=n.type==='term'?'追问「'+clip(n.word,14)+'」':'接着'+nameOf(t,n)
  const context=btn('path',i('route')+'<span>'+esc(target)+'</span>','question-context',`title="查看思路 · ${esc(n.title)}"`)
  const citation=ref?`<span class="refpill">${preview(ref.id,'引用'+nameOf(t,ref),'plain',ref.title)}${btn('unref',i('x'),'square','title="取消引用"')}</span>`:''
  return context+citation+(n.type==='term'?'':back)
}
const searchCache=new WeakMap()
function searchable(n){
  if(!searchCache.has(n)){
    const fields=[n.title,n.original,n.word,n.english,n.text,n.key,n.formula,n.example,
      ...(n.background||[]).flatMap(v=>[v.title,v.text]),
      ...(n.terms||[]).flatMap(v=>[v.word,v.english,v.definition,v.role]),
      ...(n.materials||[]).flatMap(v=>[v.title,v.text])]
    const text=fields.filter(Boolean).join('\n')
    searchCache.set(n,{text,normalized:text.toLocaleLowerCase()})
  }
  return searchCache.get(n)
}
function searchHit(t,n,query,reference){
  const {text,normalized}=searchable(n)
  const start=normalized.indexOf(query)
  const end=start+query.length
  const before=text.slice(0,start),after=text.slice(end)
  const excerpt=(before.length>25?'…':'')+esc(before.slice(-25))+'<mark>'+esc(text.slice(start,end))+'</mark>'+esc(clip(after,54))
  const title=nameOf(t,n)+(n.type==='term'?'':' · '+clip(n.title,32))
  const ref=reference?btn('ref','引用','smallbtn','data-id="'+n.id+'"'):''
  return `<div class="entry search-hit ${t.active===n.id?'selected':''}">${preview(n.id,
    '<span class="stacked"><b>'+esc(title)+'</b><span>'+excerpt+'</span></span>'+i('chevron-right'),'item',n.title)}${ref}</div>`
}
export function records(t,page){
  const reference=page.view==='refs',query=(page.query||'').trim().toLocaleLowerCase()
  const list=[]
  for(let k=t.nodes.length-1;k>0;k--){
    const n=t.nodes[k]
    if(reference&&(!isQuestion(n)||n.id===t.active))continue
    if(!query||searchable(n).normalized.includes(query))list.push(n)
  }
  const size=32
  const last=Math.max(0,Math.ceil(list.length/size)-1)
  const index=Math.min(page.index||0,last)
  const group=new Map()
  const rows=list.slice(index*size,(index+1)*size)
  for(const n of rows){
    const src=sourceOf(t,n)
    if(!group.has(src))group.set(src,[])
    if(n!==src)group.get(src).push(n)
  }
  const body=query?rows.map(n=>searchHit(t,n,query,reference)).join(''):Array.from(group,([src,members])=>{
    return `<section class="cluster"><div class="line">${preview(src.id,nameOf(t,src)+' · '+esc(src.label)+i('arrow-up-right'),'clusterhead')}</div>
      ${members.map(n=>{
        const parent=byId(t,n.parent)
        return `<div class="entry ${t.active===n.id?'selected':''}" data-id="${n.id}">
        <button class="item" data-act="preview" data-id="${n.id}">
          <span class="ord">${isQuestion(n)?num(t,n):i('book-marked')}</span>
          <span class="stacked"><b>${esc(n.title)}</b><span>${esc(n.key)}</span><small>${parent!==src?'接着'+esc(nameOf(t,parent))+' · ':''}${esc(n.relation)}${n.ref?' · 引用'+nameOf(t,byId(t,n.ref)):''}${t.drafts[n.id]?.text?' · 草稿':''}</small></span>
          ${reference?'':i('chevron-right')}</button>${reference?btn('ref','引用','smallbtn','data-id="'+n.id+'"'):''}</div>`
      }).join('')}</section>`
  }).join('')
  const pager=last?`<div class="pager">${btn('list-prev',i('chevron-left')+'上一页','plain',index?'':'disabled')}
    <small>${index+1} / ${last+1} 页 · 共 ${list.length} 条</small>
    ${btn('list-next','下一页'+i('chevron-right'),'plain',index<last?'':'disabled')}</div>`:''
  const hint=query&&list.length?'<small class="match-count" role="status">'+list.length+' 条匹配 · 回车查看第一条</small>':''
  return `${hint}<div class="scroll listings">${body}<div id="empty" ${body?'hidden':''}>${query?'没有匹配的记录':'暂无相关记录'}</div></div>${pager}`
}
function route(t){
  const list=related(t,t.active).filter(n=>n.type!=='topic')
  return `<div class="scroll recap"><small>本次主题</small><h3>${esc(t.name)}</h3>
    ${list.map(n=>`<button class="step ${n.id===t.active?'at':''}" data-act="preview" data-id="${n.id}">
    <span class="ord">${isQuestion(n)?num(t,n):i('book-open-text')}</span><span class="stacked"><small>${esc(n.relation||nameOf(t,n))}${n.ref?' · 引用'+nameOf(t,byId(t,n.ref)):''}</small>
    <b>${esc(n.title)}</b><span>${esc(n.key)}</span></span></button>`).join('')}
    ${btn('tree','查看其他分支'+i('arrow-up-right'),'simple')}</div>`
}
function archive(t,library) {
  const entries=library.map((a,j)=>({a,j})).sort((x,y)=>Number(y.a.star)-Number(x.a.star)||y.a.clock-x.a.clock)
  const row=({a,j})=>{
    const attr='data-index="'+j+'"'
    const text=`<span>${esc(a.name||'未命名主题')}<small>${esc(a.field)} · ${a.count} 问 · ${new Date(a.clock).toLocaleDateString('zh-CN')}</small></span>`
    const controls=a.removed?text+btn('undelete','恢复','simple',attr)+btn('purge','永久删除','plain',attr):
      btn('star',i('book-marked'),'square '+(a.star?'starred':''),attr+' aria-pressed="'+a.star+'" title="收藏主题"')+
      btn('resume',text+i('arrow-up-right'),'saved',attr)+btn('delete',i('x'),'square','title="移入回收站" '+attr)
    return `<div class="line saved-row" data-archived="${j}">${controls}</div>`
  }
  const deleted=entries.filter(v=>v.a.removed)
  return `<div class="scroll review"><small>正在阅读</small>
    <div class="line"><h2>${esc(t.name||'新主题')}</h2>${btn('rename','重命名','simple')}</div>
    <p>${esc(t.field)} · ${captures(t).length} 次拾取 · ${questions(t).length} 次追问</p>
    <div class="actions">${btn('new',i('plus')+'新建主题','solid')}${t.active?btn('archive',i('archive')+'结束主题','outline'):''}</div>
    <div class="actions">${btn('profile','阅读画像','simple')}${btn('shortcuts','快捷键设置','simple')}${t.active?btn('export','导出 Markdown','simple'):''}</div>
    ${library.length?'<div class="divider"></div><small>本机历史</small><div class="search">'+i('search')+'<input id="topic-search" type="search" placeholder="搜索主题名或领域"></div>':''}
    ${entries.filter(v=>!v.a.removed).map(row).join('')}
    <p id="no-topics" hidden>没有匹配的主题</p>
    ${deleted.length?`<details><summary>回收站（${deleted.length}）</summary>${deleted.map(row).join('')}</details>`:''}</div>`
}
function treeBoard(focus){
  const control=(key,text,tip)=>`<button type="button" data-map="${key}" title="${tip}" aria-label="${tip}">${text}</button>`
  return `<div class="tree-board">
    <div class="tree-map">
      <div class="graphbar">${btn('focus',i('route')+(focus?'显示整棵树':'只看这条思路'),'simple','aria-pressed="'+focus+'"')}
        <div class="key"><span>分支</span><span>引用</span></div></div>
      <div id="graph" tabindex="0" role="region" aria-label="追问树。滚轮缩放，拖动平移，选择节点查看问题。">
        <small role="status">正在整理问题关系…</small></div>
      <div class="tree-zoom" role="group" aria-label="追问树大小">
        ${control('out',i('minus'),'缩小')}
        <input type="range" min="1" max="300" value="100" aria-label="缩放比例">
        ${control('in',i('plus'),'放大')}${control('actual','100%','恢复 100%')}
        <span class="spacer"></span>${control('fit',i('scan')+'全图','显示整棵图')}
        ${control('locate',i('locate-fixed')+'当前','定位正在追问的问题')}
      </div>
    </div>
    <div class="tree-split" role="separator" tabindex="0" aria-label="调整追问树大小" aria-controls="graph" title="拖动调整追问树大小，双击恢复"></div>
    <section class="tree-info" aria-label="选中的问题"></section>
  </div>`
}
export function lens(t,library,panel,previous,labels,focus){
  const {view,id}=panel
  const title={history:'追问记录',path:'追问记录',tree:'追问树',refs:'引用到下一问',preview:'回答对照',compare:'综合答案的变化',topics:'阅读主题'}
  const size=view==='tree'?btn('tree-wide',i('maximize-2')+'大图','simple','aria-pressed="false" title="在当前窗口放大追问树"'):
    view==='preview'?btn('find-in-tree',i('git-fork')+'在树中看','simple',`data-id="${id}" title="在追问树里定位这条记录"`):''
  let html=`<header>${previous?btn('lens-back',i('chevron-left'),'square','title="返回"'):''}<h2>${title[view]}</h2>${view==='tree'?'<small>'+questions(t).length+' 次追问</small>':''}<span class="spacer"></span>${size}${btn('close',i('x'),'square','title="关闭侧栏"')}</header>`
  if(['history','path','tree'].includes(view)){
    html+='<div class="modes">'+[['history','history','历史'],['path','route','思路'],['tree','git-fork','追问树']].map(([k,ico,title])=>btn(k,i(ico)+title,view===k?'picked':'')).join('')+'</div>'
  }
  if(view==='history'||view==='refs')html+='<div class="search">'+i('search')+'<input id="find" type="search" value="'+esc(panel.query)+'" placeholder="搜索原文、问题或回答"></div><div id="results">'+records(t,panel)+'</div>'
  if(view==='path')html+=route(t)
  if(view==='tree')html+=treeBoard(focus)
  if(view==='topics')html+=archive(t,library)
  if(view==='compare')html+='<div class="scroll review"><small>追问之前</small><p>'+esc(merged(t.previous))+'</p><div class="divider"></div><small>本次更新</small><p>'+t.summary.map(p=>!t.previous.some(v=>v.text===p.text)?'<mark>'+esc(p.text)+'</mark>':esc(p.text)).join('')+'</p></div><footer>'+preview(t.updated,'对照这次回答'+i('arrow-right'),'solid')+'</footer>'
  if(view==='preview'){
    const n=byId(t,id)
    const same=t.active===id
    const children=childrenOf(t,id)
    html+=`<div class="scroll review">${answer(t,n,labels)}
      ${children.length?`<div class="next"><small>从这里问过</small>${children.map(v=>preview(v.id,esc(v.title)+i('arrow-up-right'),'next-btn')).join('')}</div>`:''}
      ${isQuestion(n)&&n!==questions(t).at(-1)?btn('restore',i('undo-2')+'回到'+nameOf(t,n)+'时的进度','restore'):''}</div>
      <footer>${same?btn('continue','回到阅读','solid'):((isQuestion(n)&&t.active?btn('ref',i('link-2')+'引用这条回答','outline','data-id="'+id+'"'):'')+btn('continue','从这里追问','solid'))}</footer>`
  }
  return html
}
