import {topic,fields,byId,captures,num,sourceOf,prepare,commit,draft,visit,openTerm,dismissTerm,articleFor,rewind,clip} from './scene'
import {Library,exportMarkdown,hydrate} from './storage'
import {createDrawer} from './motion'
import {bindWindow} from './window'
import {appendDefinition,appendQuestion,ReadingPosition,openMode,toggleEvidence} from './reading'
import {choose,editSkill,setPickers} from './chooser'
import {shortcutFields,bindSettings} from './shortcuts'
import {showCount,attachDialog} from './materials'
import {customSkill} from '../core/skills.mjs'
import {appendWeb} from '../core/sources.mjs'
import {SearchControl,searchFields,visitSource,webResults} from './search'
import {readProfile,record,personalHints,termEntry,markTerm,usableWord,trimProfile} from './profile'
import {profileDialog} from './profile-view'
import {appendReading,pictureDialog} from './picture'
import {CaptureHistory,chooseCapture,pasteLength} from './capture'
import {questionIdeas} from './inquiry'
import {showLinked,clearLinked,previewTerm,closePreviewTerm} from './linked'
import {InlineAnswer} from './streaming'
import {$,esc,i,icons,btn,summary,answer,meaning,dock,lens,merged,records,quote,nameOf} from './view'
import lucideNotice from '../node_modules/lucide/LICENSE?raw'
import mermaidNotice from '../node_modules/@mermaid-js/mermaid-base/LICENSE?raw'

const host=window.chrome.webview
const scheme=window.matchMedia('(prefers-color-scheme: dark)')
const labBase='https://token.pjlab.org.cn/v1'
const labModels=['deepseek-v4.1-flash','glm-5.3','glm-5.3-flash','qwen4-35b']
const callbacks=new Map()
let serial=0,t,library,config,mode,panel,busy,saveTimer,toastTimer,folded=false,labels=true,pin=true,focus=false
let panelStack=[],selection='',selectionTarget,returnAction,customField=''
let treeView
let prefs,settingsPanel,started=false,changing=false,settingsRevision=0
let customSkills=[]
let acquiring=false
let profile
const storage=new Library(call,()=>({t,library,labels,pin,customField}))
const drawer=createDrawer(host,$('#layout'),$('#lens'),$('#reader'))
bindWindow(host,$('#bar'))
let expanded=false
function displayOriginal(){
  const pane=$('#workspace-source')
  if(!expanded||mode!=='read'||!active()){
    pane.replaceChildren()
    return
  }
  const current=active()
  const original=sourceOf(t,current)
  pane.innerHTML='<div class="line"><strong>阅读原文</strong><span class="spacer"></span><small>'+esc(nameOf(t,original))+'</small></div>'+
    quote(original,labels,current.word)
}
function placeWindow(plan){
  const oldSide=$('#layout').dataset.side
  drawer.place(plan)
  window.dispatchEvent(new Event('reader-placement'))
  const changed=expanded!==plan.expanded
  expanded=plan.expanded
  document.documentElement.dataset.expanded=String(expanded)
  const control=$('#bar [data-act="maximize"]')
  const title=expanded?'还原为悬浮窗':'最大化'
  control.title=title
  control.setAttribute('aria-label',title)
  if(changed||!control.firstElementChild)control.innerHTML=i(expanded?'copy':'square')
  if(changed&&started)displayOriginal()
  if(started&&oldSide!==plan.side){
    if(plan.side==='inside'&&panel?.view==='tree'&&!panel.wide)closeSide()
    else if(oldSide==='inside')restoreTree()
  }
  icons()
}
const active=()=>byId(t,t.active)
const $all=q=>document.querySelectorAll(q)
const modelName=()=>config.model?(config.url===labBase?'PJLab · ':'')+config.model+' · '+(config.env?'本机环境变量':config.hasKey?'已保存密钥':'模型设置'):'配置 PJLab DeepInfer 或其他模型'
const textInput=$('#draft')
const source=$('#source')
const inputHistory=new CaptureHistory()
const roomy=window.matchMedia('(min-height: 650px)')
function placeSuggestions(){
  const suggestions=$('#suggestions')
  const parent=roomy.matches?$('#dock'):$('#more-menu')
  if(suggestions.parentElement!==parent)parent.prepend(suggestions)
}
roomy.addEventListener('change',placeSuggestions)
placeSuggestions()
const position=new ReadingPosition(source,$('#answer'),$('#synthesis'),textInput)
const stream=new InlineAnswer()
const online=new SearchControl()
let filterTimer,elapsedTimer,stopRequested=false
let received=0,stage=''
async function typeset(scope){
  const areas=Array.from(scope.querySelectorAll('[data-formula]')).filter(el=>el.textContent.includes('\\'))
  if(!areas.length)return
  const {default:katex}=await import('katex')
  await import('katex/dist/katex.min.css')
  for(const el of areas)if(el.isConnected){
    katex.render(el.textContent,el,{displayMode:true,throwOnError:false,trust:false,maxSize:10,maxExpand:300,strict:'error'})
  }
}
function filterRecords(){
  const results=$('#results')
  if(!panel||!results)return
  results.innerHTML=records(t,panel)
  icons()
}
function call(op,args={}){
  const id=++serial
  return new Promise((resolve,reject)=>{
    callbacks.set(id,{op,resolve,reject})
    host.postMessage({op,id,...args})
  })
}
function warn(text) {
  const bar=$('#modal').open?$('#dialog-error'):$('#notice')
  const message=bar.id==='notice'?bar.querySelector('span'):bar
  message.textContent=text
  bar.hidden=!text
}
function fail(err){warn(err.message||String(err))}
scheme.addEventListener('change',()=>{
  call('appearance-changed').catch(fail)
  if(panel?.view==='tree')repaintSide().catch(fail)
})
function toast(text){
  clearTimeout(toastTimer)
  $('#status').textContent=text
  $('#status').hidden=false
  toastTimer=setTimeout(()=>$('#status').hidden=true,2300)
}
function displayProfile(){
  const badge=$('#profile-open')
  badge.title='我的阅读画像 · '+({personal:'个性化已开启',local:'仅统计',off:'已暂停'})[profile.mode]
  const button=$('#mark-term'),n=active()
  if(!button||n?.type!=='term')return
  button.hidden=profile.mode==='off'||!usableWord(n.word)
  const known=!!termEntry(profile,sourceOf(t,n).field,n.word)?.known
  button.textContent=known?'已掌握':'我懂了'
  button.title=known?'取消掌握标记':'下次遇到时减少基础解释'
  button.setAttribute('aria-pressed',String(known))
}
async function persistProfile(next){
  trimProfile(next)
  await call('save-profile',{text:JSON.stringify(next)})
  profile=next
  displayProfile()
}
function learn(field,n){
  if(!record(profile,field,n))return
  return persistProfile(profile)
}
function showProfile(){
  const field=mode==='read'&&active()?sourceOf(t,active()).field:t.field
  profileDialog({profile,field:field==='自定义'?'自动识别':field,active:t,library,
    open:row=>storage.open(row),dialog,fail,save:async next=>{
      await persistProfile(next)
      toast(next.mode==='off'?'画像已暂停':'阅读画像已保存')
    }})
}
function store(force=false){
  clearTimeout(saveTimer)
  if(!started)return Promise.resolve()
  position.remember()
  return storage.save(force)
}
function deferStore(){
  clearTimeout(saveTimer)
  saveTimer=setTimeout(()=>store().catch(fail),480)
}
host.addEventListener('message',({data})=>{
  if(data.op==='shortcut-input'){settingsPanel?.accept(data);return}
  if(data.op==='placement'){placeWindow(data.plan);return}
  if(data.op==='progress'){
    if(!busy||stopRequested)return
    received=data.progress.received
    stream.write(data.progress.preview)
    return
  }
  if(data.op==='flush'){action({act:'exit'}).catch(fail);return}
  if(data.op==='prepare-frame'){
    document.fonts.ready.then(()=>requestAnimationFrame(()=>requestAnimationFrame(()=>{
      host.postMessage({op:'frame',epoch:data.epoch,id:++serial})
    })))
    return
  }
  if(data.op==='collapse'){action({act:data.tray?'tray':'mini'}).catch(fail);return}
  if(data.op==='snip-request'){acquireImage('snip').catch(fail);return}
  if(data.op==='snip-error'){warn(data.error);return}
  if(data.op==='picture'){previewImage(data.image);return}
  if(data.op==='capture'){
    if(!t||busy||changing||$('#modal').open||$('#chooser').open){toast('请先完成当前操作，再拾取文字。');return}
    const el=document.activeElement
    const value=data.inside?(el===source||el===textInput?el.value.slice(el.selectionStart,el.selectionEnd):getSelection().toString()):data.text
    if(data.error||!value?.trim()){
      warn((data.error||'请先选中文字。')+(t.input?' 原有输入已保留。':''))
      return
    }
    if(value.length>6000){warn('选区超过 6000 字，请选择较短的内容。');return}
    offerCapture(value)
    return
  }
  const c=callbacks.get(data.id)
  if(!c)return
  callbacks.delete(data.id)
  if((c.op==='ask'||c.op==='web-search')&&stopRequested&&data.canceled)c.resolve(null)
  else if(data.error)c.reject(Error(data.error+(c.op==='web-search'&&busy?' 本次输入已保留，尚未发送给模型。':'')))
  else c.resolve(data.value)
})
function setField(){
  const builtIn=fields.includes(t.field)
  if(t.skillId?.startsWith('user-')&&!customSkills.some(item=>item.id===t.skillId)){
    t.skillId='read'
    toast('原 Skill 已移除，本主题使用通俗解读。')
  }
  setPickers(t,customSkills)
  $('#custom').value=builtIn?customField:t.field
}
function openPicker(field){
  const anchor=field?$('#field'):mode==='capture'?$('#skill'):$('#ask-skill')
  choose({field,anchor,current:field?anchor.value:t.skillId||'read',custom:customSkills,
    onPick(option){
      if(field){
        anchor.value=option.id
        anchor.dispatchEvent(new Event('input',{bubbles:true}))
        if(option.id==='自定义')$('#custom').focus()
      }else{
        t.skillId=option.id
        setField();icons();deferStore()
      }
    },
    onEdit(base){
      editSkill(base,customSkills,dialog,async(items,id)=>{
        await call('save-skills',{text:JSON.stringify(items)})
        customSkills=items
        t.skillId=id
        setField();icons()
        await store()
      },fail)
    }
  })
}
function inputChanged(){
  online.show(t,mode,busy)
  $('#length').textContent=source.value.length+' / 6000'
  $('[data-act="explain"]').disabled=busy||!source.value.trim()
  $('[data-act="clear"]').disabled=busy||!source.value
  $('#undo-input').hidden=busy||!inputHistory.available(t)
  $('#undo-input').textContent=t.input?'撤销更改':'撤销清空'
}
function sync(){
  if(!active())return
  online.show(t,mode,busy)
  const d=draft(t)
  $('#send').disabled=busy||!d.text.trim()
  $('#suggestions').hidden=!!d.text||busy
  textInput.style.height='auto'
  textInput.style.height=Math.min(100,textInput.scrollHeight)+'px'
}
function resume(){
  if(!active()||mode==='capture'||$('#reader').hidden||busy)return
  textInput.focus({preventScroll:true})
  textInput.setSelectionRange(draft(t).pos,draft(t).pos)
}
function layout(){
  for(const tab of ['history','tree','topics']){
    const shown=panel?.view===tab || (tab==='history'&&panel?.view==='path')
    $('#bar [data-act="'+tab+'"]').setAttribute('aria-expanded',String(shown))
  }
  $('#bar [data-act="pin"]').setAttribute('aria-pressed',String(pin))
  $('#bar [data-act="pin"]').title=pin?'取消置顶':'置顶'
}
function treeSize(wide){
  const lens=$('#lens')
  const button=lens.querySelector('[data-act=tree-wide]')
  lens.classList.toggle('tree-wide',wide)
  if(!button)return
  button.setAttribute('aria-pressed',String(wide))
  button.title=wide?'返回并排阅读（Esc）':'在当前窗口放大追问树'
  button.innerHTML=wide?i('minimize-2')+'并排阅读':i('maximize-2')+'大图'
  icons()
}
function releaseTree(){
  treeView?.disconnect()
  treeView=null
  clearLinked()
}
function linkReading(node){
  if(!node||node.id===t.active||mode!=='read'||busy||$('#layout').dataset.side==='inside')return clearLinked()
  if($('#branch-pane').hidden)position.remember()
  more(false)
  $('#explain-selected').hidden=true
  typeset(showLinked(t,node,labels)).catch(fail)
}
function returnCurrent(){
  treeView.select(t.active)
  if(draft(t).text)resume()
}
function restoreTree(){
  if(mode!=='read'||!active()||$('#layout').dataset.side==='inside')return
  if(!panel&&t.view?.treeOpen!==false)openSide('tree')
  else if(panel?.view==='tree'){
    panel.chosen=t.active
    if(treeView?.canReuse())treeView.select(t.active)
    else {panel.reveal=true;repaintSide().catch(fail)}
  }
}
async function repaintSide(){
  layout()
  if(!panel)return
  releaseTree()
  const current=panel
  const view=panel.view
  $('#lens').innerHTML=lens(t,library,panel,!!panelStack.length,labels,focus)
  treeSize(view==='tree'&&!!panel.wide)
  typeset($('#lens')).catch(fail)
  icons()
  if(view==='tree'){
    const parent=$('#graph')
    const {paintMap}=await import('./map')
    if(!parent.isConnected||current!==panel)return
    const map=await paintMap(t,parent,focus,deferStore,current,id=>{
      if(panel!==current)return
      focus=false
      current.chosen=id
      current.reveal=true
      repaintSide().catch(fail)
    },node=>{if(current===panel)linkReading(node)})
    if(current===panel&&parent.isConnected)treeView=map
    else map?.disconnect()
  }else if(panel.scroll!=null&&$('#lens .scroll'))$('#lens .scroll').scrollTop=panel.scroll
  else if($('.entry.selected'))$('.entry.selected').scrollIntoView({block:'nearest'})
}
function openSide(view,id,remember=false){
  if(remember&&panel)panelStack.push({...panel,scroll:$('#lens .scroll')?.scrollTop||0})
  else panelStack=[]
  panel={view,id}
  if(view==='tree'&&id){panel.chosen=id;panel.reveal='center'}
  drawer.move(true)
  repaintSide().catch(fail)
}
function closeSide(explicit=false){
  if(explicit&&panel?.view==='tree'){
    t.view.treeOpen=false
    focus=false
    deferStore()
  }
  releaseTree()
  $('#lens').classList.remove('tree-wide')
  panel=null;panelStack=[]
  drawer.move(false)
  layout()
}
function renderFocus(n,article){
  const showTerm=mode==='read'&&n.type==='term'
  $('#meaning').hidden=!showTerm
  $('#meaning').innerHTML=showTerm?meaning(n,article,!!t.drafts[article.id]?.text):''
  displayProfile()
  showCount(t,mode)
  if(mode==='capture')return
  $('#suggestions').innerHTML=(n.suggestions||[]).slice(0,2).map((s,j)=>btn('suggest','<span>'+esc(s)+'</span>'+i('pen-line'),'suggest',`data-index="${j}" title="填入草稿 · ${esc(s)}"`)).join('')
  $('#replying').innerHTML=dock(t,draft(t))
  textInput.placeholder=showTerm?'追问「'+clip(n.word,18)+'」…':'继续追问…'
  textInput.value=draft(t).text
  sync()
}
function renderTerm(anchor){
  const n=active(),article=articleFor(t,n)
  const page=position.page
  if((panel&&panel.view!=='tree')||page?.mode!=='read'||page.t!==t||page.article!==article.id)return read(n,{push:false})
  more(false)
  $('#explain-selected').hidden=true
  renderFocus(n,article)
  icons()
  position.changeTerm(n,draft(t).pos,anchor)
  if(panel?.view==='tree')restoreTree()
  deferStore()
}
function render(arrival){
  position.remember()
  clearLinked()
  $('#latest-answer').hidden=true
  more(false)
  $('#explain-selected').hidden=true
  displayOriginal()
  const capture=mode==='capture'
  call('compact',{flag:capture}).catch(fail)
  const n=active()
  const article=n&&articleFor(t,n)
  $('#bar [data-act="tree"]').hidden=!n
  $('#subject span').textContent=t.name||'句读'
  $('#capture').hidden=!capture
  $('#reading-page').hidden=$('#answer').hidden=$('#dock').hidden=capture
  $('#synthesis').hidden=capture||!t.summary.length
  $('#model-label').innerHTML=i('settings-2')+esc(modelName())+i('chevron-right')
  setField()
  if(capture){
    $('#pick-label').textContent=captures(t).length?'第 '+(captures(t).length+1)+' 次拾取':'读懂一段话'
    $('[data-act="cancel-pick"]').hidden=!n
    $('#capture-profile').hidden=!!n
    source.value=t.input
    inputChanged()
  }else{
    $('#synthesis').innerHTML=summary(t,folded)
    $('#answer').innerHTML=answer(t,article,labels,n.type==='term'?n.word:'')
    typeset($('#answer')).catch(fail)
    if(arrival?.previous)$('#answer').prepend(arrival.previous)
    $('#answer').scrollTop=0
  }
  renderFocus(n,article)
  layout()
  icons()
  position.restore(t,mode,folded,article?.id,arrival)
}
function more(open){
  $('#more-menu').hidden=!open
  $('#more').setAttribute('aria-expanded',String(open))
  if(open){
    $('#more-menu').scrollTop=0
    $('#more-menu button[data-act="refs"]').focus({preventScroll:true})
  }
}
function showCapture(text){
  closeSide()
  const replace=t.input!==text
  if(replace&&t.input)online.clear(t)
  mode='capture'
  t.input=text
  warn('')
  render()
  source.focus()
  if(replace){
    source.setSelectionRange(text.length,text.length)
    source.scrollTop=0
  }
  deferStore()
}
function replaceInput(text){
  const appending=text.startsWith(t.input)
  inputHistory.save(t,text,source.selectionStart,source.scrollTop)
  showCapture(text)
  if(appending)source.scrollTop=source.scrollHeight
}
function offerCapture(text){
  if(t.input.trim()&&text&&t.input!==text){
    return chooseCapture(t.input,text,source.maxLength,dialog,value=>{
      replaceInput(value)
      $('#modal').addEventListener('close',()=>source.focus(),{once:true})
    })
  }
  if(text&&text!==t.input)inputHistory.clear()
  showCapture(text||t.input)
}
function read(n,{push=true,editing=false,arrival}={}){
  if(push&&n.id!==t.active)visit(t,n.id)
  if(panel?.view!=='tree'||$('#layout').dataset.side==='inside')closeSide()
  else if(panel.wide){panel.wide=false;treeSize(false)}
  mode='read'
  render(arrival)
  restoreTree()
  if(editing)resume()
  deferStore()
}
function askFromTree(d){
  const chosen=byId(t,d.id)
  const compare=d.act==='tree-compare'
  const target=compare?active():chosen
  const prior=t.drafts[target.id]
  const question=compare?
    '请对比'+nameOf(t,target)+'和第 '+num(t,chosen)+' 问的结论。它们各自依赖哪些前提，差异来自哪里？':
    d.index!==undefined?questionIdeas(t,chosen)[Number(d.index)].text:''
  const text=appendQuestion(prior?.text||'',question,textInput.maxLength)
  function apply(){
    if(compare||question){
      const next=t.drafts[target.id]||={ref:null}
      next.text=text
      next.pos=text.length
      if(compare)next.ref=chosen.id
    }
    read(target,{editing:true})
  }
  if(compare&&prior?.ref&&prior.ref!==chosen.id){
    return dialog('更换草稿引用？','<p>草稿已经引用了'+esc(nameOf(t,byId(t,prior.ref)))+'。更换为'+esc(nameOf(t,chosen))+'后，原问题仍会保留。</p>','更换并填入',()=>{
      apply()
      $('#modal').addEventListener('close',resume,{once:true})
    })
  }
  apply()
}
function working(flag,message,job){
  busy=flag
  stopRequested=false
  received=0
  clearInterval(elapsedTimer)
  stage=message||''
  $('#progress').textContent=stage
  if(flag){
    more(false)
    $('#explain-selected').hidden=true
    if(mode==='read')textInput.value=''
    stream.start(job.kind,job.question)
    const start=performance.now()
    elapsedTimer=setInterval(()=>{
      $('#progress').textContent=(received?'正在生成回答':stage)+' · '+Math.floor((performance.now()-start)/1000)+' 秒'
    },1000)
  }else{
    $('#reader').classList.remove('generating')
    $('#reader').classList.remove('searching')
    $('#activity').hidden=true
    $('#dock').hidden=mode==='capture'
    $('#partial').textContent=''
    $('#sent-question').textContent=''
  }
  source.readOnly=textInput.readOnly=flag
  $('#field').disabled=$('#custom').disabled=flag
  for(const el of $all('#skill,#ask-skill,[data-act="sources"]'))el.disabled=flag
  if(mode==='capture')inputChanged()
  else sync()
}
async function request(kind,value){
  if(busy||!value.trim())return
  if(kind==='capture'&&(!t.field.trim()||t.field==='自定义'))throw Error('请填写自定义领域。')
  if(!config.url||(!config.hasKey&&!config.env&&!['localhost','127.0.0.1','[::1]'].includes(new URL(config.url).hostname)))return settings()
  const search=online.request()
  if(panel?.view!=='tree')closeSide()
  warn('')
  const ref=kind==='ask'?draft(t).ref:null
  const job=prepare(t,kind,kind==='capture'?value:value.trim(),ref,customSkills)
  job.reader=personalHints(profile,job)
  position.remember()
  const prior=position.page
  const parent=active()
  const article=parent&&articleFor(t,parent)
  position.page=null
  let answered=false
  $('#reader').classList.toggle('searching',!!search)
  working(true,search?'正在搜索网页':kind==='ask'?'正在整理上下文':'正在解读原文',job)
  try{
    await store()
    if(stopRequested)return
    if(search){
      const results=await call('web-search',{text:search.query})
      if(stopRequested)return
      appendWeb(job,webResults(results),search.query)
      $('#reader').classList.remove('searching')
      stage='已添加 '+job.webSearch.count+' 份网页资料'
      $('#progress').textContent=stage
    }
    const result=await call('ask',{job})
    if(stopRequested)return
    const n=commit(t,job,result,ref)
    search?.complete()
    const arrival=stream.complete(t,parent,article)
    if(kind==='capture')inputHistory.clear()
    answered=true
    $('#progress').textContent='正在保存回答'
    clearInterval(elapsedTimer)
    $('[data-act=stop]').disabled=true
    folded=false
    if(t.view)t.view.summaryTop=0
    if(panel&&panel.view!=='tree'){
      mode='read'
      panel.scroll=$('#lens .scroll')?.scrollTop||0
      render(arrival)
      repaintSide().catch(fail)
    }else read(n,{push:false,arrival})
    await store()
    await learn(job.field,n)
    if(kind==='ask'){
      const excerpt=$('.fresh')
      if(excerpt)excerpt.scrollIntoView({block:'nearest'})
    }
  }finally{
    const stopped=stopRequested
    $('[data-act=stop]').disabled=false
    working(false)
    if(!answered){
      stream.cancel()
      position.page=prior
      if(kind==='ask'){
        textInput.value=draft(t).text
        sync()
      }
      if(kind==='ask'&&(!panel||panel.view==='tree'))resume()
      if(kind==='capture'&&!panel)source.focus({preventScroll:true})
      if(stopped)toast(kind==='ask'?'已停止，问题已放回草稿。':'已停止，原文已保留。')
    }
    if(panel?.view==='tree'&&panel.chosen!==t.active)linkReading(byId(t,panel.chosen))
    if(!changing&&!$('#modal').open){
      await store()
      host.postMessage({op:'settled',id:++serial})
    }
  }
}
function dialog(title,html,confirm,task){
  const el=$('#modal')
  el.innerHTML=`<form id="task"><div class="line"><h2>${title}</h2><span class="spacer"></span>${btn('dismiss',i('x'),'square','title="关闭"')}</div>
    ${html}<p id="dialog-error" role="alert" hidden></p>
    <footer>${btn('dismiss','取消')}${confirm?'<button class="solid" type="submit">'+confirm+'</button>':''}</footer></form>`
  returnAction=task
  icons()
  el.showModal()
}
function readSettings(){
  return {provider:$('#provider').value,url:$('#url').value.trim(),model:$('#model').value.trim(),vision:$('#vision-id').value.trim(),token:$('#key').value.trim(),env:$('#env').checked,
    erase:$('#erase').checked,json:$('#format').value==='json',schema:$('#format').value==='schema'}
}
function syncSettings(){
  settingsRevision++
  const base=$('#url').value.trim().replace(/\/+$/,'').replace(/\/chat\/completions$/,'')
  const official=['https://api.deepseek.com','https://api.deepseek.com/v1'].includes(base)
  const lab=base===labBase
  const same=base===config.url&&config.hasKey&&$('#provider').value===config.provider
  $('#env-name').textContent='使用本机 '+(lab?'DEEPINFER_API_KEY':'DEEPSEEK_API_KEY')
  $('#env').closest('label').hidden=!official&&!lab
  $('#env').disabled=lab?!config.hasLab:!config.hasEnv||!official
  if($('#env').disabled)$('#env').checked=false
  if(!same||$('#env').checked)$('#erase').checked=false
  const clear=$('#erase').checked
  $('#key').disabled=$('#env').checked||clear
  if(clear)$('#key').value=''
  $('#key').placeholder=clear?'保存后清除本机密钥':$('#env').checked?'使用本机环境变量':same?'留空保留已保存的密钥':lab?'在这里粘贴 PJLab DeepInfer 的 API Key':'填入 API Key，本机可留空'
  $('[data-act=test]').disabled=clear
  $('[data-act=models]').disabled=clear
  $('[data-act="models"]').hidden=lab
  if(lab){
    const box=$('#models')
    box.replaceChildren(...labModels.map(id=>new Option(id,id)),new Option('手动输入模型名称',''))
    box.value=labModels.includes($('#model').value)?$('#model').value:''
    box.hidden=false
  }
  $('#model').hidden=lab&&!!$('#models').value
  $('#erase-row').hidden=!same||$('#env').checked
  $('#format').disabled=official
  if(official)$('#format').value='json'
}
function selectProvider(){
  const provider=$('#provider').value
  const presets={
    deepinfer:[labBase,labModels[0],'json'],
    deepseek:['https://api.deepseek.com','deepseek-flash','json'],
    custom:['','','text']
  }
  const same=provider===config.provider
  $('[data-act="keys"]').hidden=provider!=='deepinfer'
  $('#models').hidden=true
  const [url,model,format]=presets[provider]
  $('#url').value=same?config.url:url
  $('#model').value=same?config.model:model
  $('#vision-id').value=same?config.vision||'':''
  $('#key').value=''
  $('#env').checked=same?config.env:provider==='deepseek'?config.hasEnv:provider==='deepinfer'&&config.hasLab
  $('#erase').checked=false
  $('#format').value=same?(config.schema?'schema':config.json?'json':'text'):format
  $('#test-result').textContent=''
  syncSettings()
}
function settings(initial='models'){
  call('compact',{flag:false}).catch(fail)
  dialog('设置',`<div id="settings-tabs" role="group" aria-label="设置分类">
      <button type="button" data-page="models">${i('settings-2')}模型与外观</button>
      <button type="button" data-page="search">${i('globe')}网页搜索</button>
      <button type="button" data-page="keys">${i('keyboard')}快捷键</button>
    </div>
    <section id="model-page" class="settings-page" aria-label="模型与外观">
    <fieldset id="model-settings">
    <div class="appearance">
      <span>外观<small>自动保存</small></span>
      <div role="group" aria-label="外观，选择后自动保存">
        ${[['system','跟随系统','monitor'],['light','浅色','sun'],['dark','深色','moon']].map(([id,name,icon])=>
          btn('theme',i(icon)+name,'',`data-mode="${id}" aria-pressed="${prefs.theme===id}"`)).join('')}
      </div>
    </div>
    <small>Pi · OpenAI Chat Completions 兼容接口</small>
    <label for="provider">模型服务</label>
    <select id="provider"><option value="deepinfer">PJLab · DeepInfer 推理平台</option>
    <option value="deepseek">DeepSeek · 官方 API</option><option value="custom">其他兼容接口或本机模型</option></select>
    ${btn('keys','打开密钥管理'+i('arrow-up-right'),'simple')}
    <label for="url">接口地址（Base URL）</label><input id="url" type="url" required value="${esc(config.url)}" placeholder="填写接入说明里的接口地址">
    <label for="key">API Key</label><input id="key" type="password" autocomplete="off">
    <label class="inline"><input id="env" type="checkbox" ${config.env?'checked':''}><span id="env-name"></span></label>
    <label id="erase-row" class="inline"><input id="erase" type="checkbox">清除已保存的密钥</label>
    <div class="line model-head"><label for="model">模型名称</label><span class="spacer"></span>${btn('models','获取模型列表','simple')}</div>
    <select id="models" aria-label="可用模型" hidden></select>
    <input id="model" required placeholder="也可以直接填写模型 ID" value="${esc(config.model)}">
    <details id="picture-setting"><summary>图片模型（可选）</summary>
      <label for="vision-id">支持读图的模型 ID</label><input id="vision-id" maxlength="160" placeholder="留空使用上面的模型">
      <small>共用当前接口地址和密钥。只有在预览中点击「发送图片读图」才发送图片。本机取字无需配置。</small></details>
    <label for="format">输出格式</label>
    <select id="format"><option value="json">JSON 对象</option><option value="schema">JSON Schema（支持结构化输出的模型）</option><option value="text">依照提示词返回 JSON</option></select>
    <p>密钥与历史由当前 Windows 账户加密保存。测试连接只发送公开例句。</p>
    ${btn('test','测试连接','outline')}<span id="test-result"></span>
    <details><summary>关于句读</summary><p>Windows 桌面阅读器 1.9.0 · Pi AI 1.10.0<br>本机资料目录 %LOCALAPPDATA%\\JuDuReader\\data</p>
    <pre id="licenses"></pre></details></fieldset></section>${searchFields()}${shortcutFields()}`,'保存模型设置',()=>settingsPanel.submit(async()=>{
      config=await call('settings',{config:readSettings()})
      render()
      toast('模型设置已保存。')
    }))
  const configureSearch=online.bindSettings(call)
  settingsPanel=bindSettings({prefs,call,initial,fail,saveSearch:async()=>{
    await configureSearch()
    toast('网页搜索设置已保存。')
  },onSaved(result){
    prefs=result.prefs
    showKeys(result.pickup,result.toggle,result.snip)
    toast('快捷键设置已保存。')
  }})
  $('#licenses').textContent=lucideNotice+'\n'+mermaidNotice
  $('#provider').value=config.provider
  selectProvider()
}
async function switchTopic(next,index=-1){
  if(changing)return
  changing=true
  $('#layout').inert=true
  const old=t,prior=library
  try{
    await store()
    const rows=library.filter((_,j)=>j!==index)
    if(t.active||t.input||t.name)rows.unshift(await storage.archive(t))
    const target=index<0?next:await storage.open(library[index])
    t=target;library=rows
    await store(true)
    inputHistory.clear()
    mode=openMode(t)
    closeSide()
    folded=!!t.view?.folded;focus=false
    render()
    restoreTree()
  }catch(error){
    t=old;library=prior
    throw error
  }finally{changing=false;$('#layout').inert=false}
}
function newTopic(){
  dialog('新建主题','<label for="newname">主题名称</label><input id="newname" maxlength="60" placeholder="留空时根据第一段原文命名"><p>每个主题独立保存。在拾取时选择领域。</p>','开始阅读',async()=>{
    const next=topic(t.field,$('#newname').value.trim())
    await switchTopic(next)
  })
}
function showKeys(pickup,toggle,snip){
  const format=key=>key.replaceAll('+',' + ')
  const missing=[]
  const enabled=[]
  for(const [key,active,name] of [[prefs.pickup,pickup,'拾取选中文字'],[prefs.toggle,toggle,'唤出或收起'],[prefs.snip,snip,'截图']]){
    if(active)enabled.push('<span>'+name+'</span><kbd>'+esc(format(key))+'</kbd>')
    else if(key)missing.push(name)
  }
  const warning=missing.length?missing.join('、')+'快捷键未生效，请在设置中检查。':''
  $('#keys').innerHTML=(warning?'<strong>'+esc(warning)+'</strong>':'')+enabled.join('')+
    (enabled.length?'':'<span>可直接粘贴文字或图片。</span>')
  $('#take-snip').title=snip?'截图 · '+format(prefs.snip):'截图，拖动选择区域'
  const settingsButton=$('#bar [data-act=settings]')
  settingsButton.classList.toggle('key-warning',!!warning)
  settingsButton.title=warning||'设置'
  settingsButton.setAttribute('aria-label',warning?'设置，'+warning:'设置')
}
function previewImage(image){
  if(!image)return
  if(!started||changing||busy||$('#modal').open||$('#chooser').open){
    call('drop-image',{name:image.id}).catch(fail)
    toast('请先完成当前操作，再截图。')
    return
  }
  closeSide()
  const ready=config.hasKey||config.env||['localhost','127.0.0.1','[::1]'].includes(new URL(config.url).hostname)
  pictureDialog({picture:image,asQuestion:mode==='read',model:config.vision||config.model,ready,call,dialog,fail,
    apply:(text,intoQuestion)=>{
      if(intoQuestion){
        const d=draft(t)
        d.text=appendReading(d.text,text,textInput.maxLength)
        d.pos=d.text.length
        textInput.value=d.text
        sync();deferStore()
        $('#modal').addEventListener('close',resume,{once:true})
      }else{
        showCapture(appendReading(t.input,text,source.maxLength))
        $('#modal').addEventListener('close',()=>source.focus(),{once:true})
      }
    }})
}
async function acquireImage(op){
  if(!started||acquiring||busy||changing||$('#modal').open||$('#chooser').open)return
  more(false)
  warn('')
  acquiring=true
  try{
    const value=op==='snip'?await call('snip'):await call('paste',{flag:op==='paste-image'})
    if(typeof value==='string'){
      if(!value.trim())throw Error('剪贴板中没有文字。')
      if(value.length>6000)throw Error('文字超过 6000 字，请缩短选区。')
      return offerCapture(value)
    }
    previewImage(value)
  }finally{acquiring=false}
}
async function action(d,trigger){
  const act=d.act
  if(act!=='more')more(false)
  if(act==='dismiss-notice')return warn('')
  if(act==='dismiss'){$('#modal').close();return}
  if(act==='maximize'){drawer.settle();return call('maximize')}
  if(act==='stop'){
    stopRequested=true
    $('[data-act=stop]').disabled=true
    clearInterval(elapsedTimer)
    $('#progress').textContent='正在停止…'
    return call('cancel')
  }
  if(act==='mini'||act==='tray'){
    if($('#chooser').open)$('#chooser').close()
    drawer.settle()
    await store()
    return call(act,{flag:!busy&&!changing&&!$('#modal').open})
  }
  if(act==='exit'){await store();host.postMessage({op:'exit',id:++serial});return}
  if(changing||!started)return
  if(act==='pin'){pin=!pin;await call('pin',{flag:pin});layout();return deferStore()}
  if(busy&&!d.preview&&!['history','path','tree','tree-wide','find-in-tree','preview','compare','copy','copy-all','fold','list-next','list-prev','focus','lens-back','close','web-evidence'].includes(act)){
    toast('正在生成回答。可以回顾历史，或点击「停止」。');return
  }
  warn('')
  if(d.preview)return openSide(d.preview==='root'?'path':'preview',d.preview,true)
  switch(act){
    case 'profile':return showProfile()
    case 'mark-term':{
      const n=active()
      if(n?.type!=='term'||profile.mode==='off')return
      const field=sourceOf(t,n).field
      const known=!!termEntry(profile,field,n.word)?.known
      markTerm(profile,field,n.word,!known)
      await persistProfile(profile)
      return
    }
    case 'theme':{
      prefs.theme=await call('theme',{name:d.mode})
      for(const item of $all('.appearance [data-mode]'))item.setAttribute('aria-pressed',String(item.dataset.mode===prefs.theme))
      if(panel?.view==='tree')await repaintSide()
      return
    }
    case 'more':return more($('#more-menu').hidden)
    case 'size-default':return call('size-default')
    case 'read-original':
      if(trigger?.closest('#branch-pane')&&treeView)return treeView.select(d.id)
      return read(byId(t,d.id))
    case 'dismiss-term':{
      dismissTerm(t)
      renderTerm()
      if(draft(t).text)resume()
      return
    }
    case 'field-menu':case 'skill-menu':return openPicker(act==='field-menu')
    case 'web-toggle':return online.toggle(t,mode)
    case 'web-reset':return online.reset(t,mode)
    case 'web-evidence':{
      const article=trigger.closest('.previous-answer,#answer,.scroll.review')
      const section=article.querySelector(':scope > .evidence')
      if(!section.open)toggleEvidence(section.querySelector('summary'))
      else section.scrollIntoView({block:'start'})
      return
    }
    case 'sources':return attachDialog(t,mode,dialog,call,store,fail,online.provider)
    case 'open-source':{
      return visitSource(byId(t,d.id)?.materials?.[Number(d.index)],call)
    }
    case 'keys':return call('keys')
    case 'models':{
      const control=$('[data-act="models"]')
      control.disabled=true
      control.textContent='正在获取…'
      const box=$('#models')
      const before=readSettings()
      const version=settingsRevision
      try{
        const ids=await call('models',{config:before})
        if(!box.isConnected||settingsRevision!==version)return
        box.replaceChildren(new Option('请选择模型（'+ids.length+' 个）',''),...ids.map(id=>new Option(id,id)))
        box.hidden=false
        if(ids.length===1){box.value=ids[0];$('#model').value=ids[0]}
        else box.focus()
      }finally{if(control.isConnected)control.disabled=$('#erase').checked;control.textContent='获取模型列表'}
      break
    }
    case 'test': {
      const out=$('#test-result')
      const control=$('[data-act="test"]')
      const version=settingsRevision
      control.disabled=true
      out.textContent='正在连接…'
      try{
        const r=await call('test',{config:readSettings()})
        if(version===settingsRevision&&out.isConnected)out.textContent='已连接 · '+clip(r.meaning,38)
      } finally{if(control.isConnected)control.disabled=$('#erase').checked;if(out.textContent==='正在连接…')out.textContent=''}
      break
    }
    case 'settings':return settings()
    case 'shortcuts':return settings('keys')
    case 'export':{
      if(!active())throw Error('当前主题还没有阅读记录。')
      const saved=await call('export',{name:t.name,text:exportMarkdown(t)})
      if(saved)toast('主题已导出为 Markdown 文件。')
      return
    }
    case 'pickup':return showCapture(t.input)
    case 'cancel-pick':return read(active())
    case 'paste':case 'snip':return acquireImage(act)
    case 'clear':return replaceInput('')
    case 'undo-input':{
      const {before,cursor,scroll}=inputHistory.restore(t)
      showCapture(before)
      source.setSelectionRange(cursor,cursor)
      source.scrollTop=scroll
      return
    }
    case 'explain':return request('capture',t.input)
    case 'suggest': {
      const value=active().suggestions[Number(d.index)]
      if(draft(t).text)return resume()
      if(value.length>textInput.maxLength)throw Error('这个建议问题过长，请直接输入你的问题。')
      textInput.value=value
      draft(t).text=value
      draft(t).pos=value.length
      sync();resume();deferStore()
      return
    }
    case 'term':{
      const src=byId(t,d.source)
      if(trigger?.closest('#branch-pane'))return previewTerm(src,d.index)
      const n=src.terms[Number(d.index)]
      const prior=trigger?.closest('.previous-answer')
      const owner=prior?byId(t,prior.dataset.article):trigger?.closest('#lens')?byId(t,panel.id):active()
      const article=articleFor(t,owner)
      if(active()?.type==='term'&&active().parent===article.id&&active().word===n.word)return action({act:'dismiss-term'})
      const count=t.nodes.length
      openTerm(t,src,n,article)
      renderTerm(trigger)
      if(t.nodes.length!==count)await learn(src.field,active())
      return
    }
    case 'hide-preview-term':return closePreviewTerm()
    case 'ask-preview-term':{
      const src=byId(t,d.source)
      const count=t.nodes.length
      const owner=byId(t,panel.chosen)
      openTerm(t,src,src.terms[Number(d.index)],owner)
      read(active(),{push:false,editing:true})
      if(t.nodes.length!==count)await learn(src.field,active())
      return
    }
    case 'selection':{
      const target=byId(t,selectionTarget)
      const message=appendDefinition(t.drafts[target.id]?.text||'',selection,textInput.maxLength)
      const entry=t.drafts[target.id]||={ref:null}
      entry.text=message
      entry.pos=message.length
      $('#explain-selected').hidden=true
      if(target.id!==t.active)return read(target,{editing:true})
      textInput.value=message
      sync();resume();deferStore()
      break
    }
    case 'labels':labels=!labels;render();repaintSide().catch(fail);return deferStore()
    case 'fold':
      position.remember()
      t.view.folded=folded=!folded
      $('#synthesis').innerHTML=summary(t,folded)
      if(!folded)$('#synthesis .s-text').scrollTop=t.view.summaryTop||0
      icons();deferStore();break
    case 'copy-all':await call('copy',{text:merged(t.summary)});return toast('已复制综合答案。')
    case 'copy':{
      const n=byId(t,d.id)
      await call('copy',{text:[n.title,n.text,n.example?'举个例子\n'+n.example:'',n.formula,n.key,...(n.background||[]).map(b=>b.title+'\n'+b.text)].filter(Boolean).join('\n\n')})
      return toast('已复制回答。')
    }
    case 'topics':case 'history':case 'path':case 'tree':case 'refs':case 'compare':
      if(panel?.view===act&&d.tab)return
      if(panel?.view===act)return closeSide(true)
      if(!active()&&['path','tree'].includes(act))return openSide('topics')
      if(act==='history'&&!active())return openSide('topics')
      if(act==='tree'){focus=false;t.view.treeOpen=true;deferStore()}
      return openSide(act)
    case 'find-in-tree':
      focus=false
      t.view.treeOpen=true
      deferStore()
      if(panelStack.at(-1)?.view==='tree'){
        panel=panelStack.pop()
        panel.chosen=d.id
        panel.reveal='center'
        return repaintSide()
      }
      return openSide('tree',d.id,true)
    case 'tree-wide':
      drawer.settle()
      panel.wide=!panel.wide
      treeSize(panel.wide)
      return
    case 'tree-ask':case 'tree-compare':return askFromTree(d)
    case 'focus':focus=!focus;return repaintSide()
    case 'list-next':case 'list-prev':
      panel.index=Math.max(0,(panel.index||0)+(act==='list-next'?1:-1))
      filterRecords()
      return
    case 'return-current':return returnCurrent()
    case 'preview':
      if(treeView&&!busy&&trigger?.closest('#reader')&&!trigger.closest('.evidence')){
        treeView.select(d.id)
        return
      }
      if(panel?.view==='tree'&&panel.wide&&$('#layout').dataset.side!=='inside'&&mode==='read'&&!busy){
        panel.wide=false
        treeSize(false)
        treeView.select(d.id)
        return
      }
      return openSide('preview',d.id,true)
    case 'lens-back':{
      const previous=panelStack.pop()
      if(!previous)return closeSide()
      panel=previous
      await repaintSide()
      if(panel===previous&&panel.query)$('#find')?.focus({preventScroll:true})
      return
    }
    case 'close':closeSide(true);if(active()&&draft(t).text)resume();return
    case 'continue':return read(byId(t,panel.id),{editing:true})
    case 'back':visit(t,t.trail.pop(),false);return read(active(),{push:false,editing:true})
    case 'ref':case 'unref':
      if(act==='ref'&&draft(t).ref&&draft(t).ref!==d.id){
        const previous=byId(t,draft(t).ref)
        return dialog('更换草稿引用？','<p>把'+esc(nameOf(t,previous))+'换成'+esc(nameOf(t,byId(t,d.id)))+'，保留已写好的问题。</p>','更换引用',()=>{
          draft(t).ref=d.id
          read(active(),{push:false})
          $('#modal').addEventListener('close',resume,{once:true})
        })
      }
      draft(t).ref=act==='ref'?d.id:null
      if(panel?.view==='tree')return read(active(),{push:false,editing:true})
      closeSide()
      mode='read';render();resume();return deferStore()
    case 'new':return newTopic()
    case 'resume':return switchTopic(null,Number(d.index))
    case 'rename':return dialog('重命名主题','<label for="newname">主题名称</label><input id="newname" maxlength="60" required value="'+esc(t.name)+'">','保存',async()=>{
      const name=$('#newname').value.trim()
      if(!name)throw Error('请填写主题名称。')
      t.name=t.nodes[0].title=t.nodes[0].label=name
      await store(true);render();await repaintSide()
    })
    case 'star':{
      const target=d.index===undefined?t:library[Number(d.index)]
      target.star=!target.star
      await store(true)
      return repaintSide()
    }
    case 'archive':
      return dialog('结束主题？','<p>原文、草稿、提问和回答都会保存在本机，可以从主题菜单重新打开。</p>','结束并保存',async()=>{
        await switchTopic(topic(t.field));openSide('topics')
      })
    case 'delete':
      return dialog('移入回收站？','<p>可以在主题菜单的回收站里恢复「'+esc(library[d.index].name)+'」。</p>','移入回收站',async()=>{
        library[d.index].removed=true;await store(true);await repaintSide()
      })
    case 'undelete':library[d.index].removed=false;await store(true);return repaintSide()
    case 'purge':
      return dialog('永久删除主题？','<p>将从新版资料库中删除「'+esc(library[d.index].name)+'」。已导出的文件和旧版资料不受影响。</p>','永久删除',async()=>{
        library.splice(Number(d.index),1);await store(true);await store(true);await repaintSide()
      })
    case 'restore':{
      const target=d.id||panel.id
      return dialog('回到第 '+num(t,byId(t,target))+' 问？','<p>后续解读只参考这一步之前的内容和这次回答。完整进度保留在主题菜单。</p>','回到这里',async()=>{
        const branch=rewind(t,target)
        await switchTopic(branch)
      })
    }
  }
}

document.addEventListener('pointerdown',e=>{
  if(e.target.closest('#explain-selected'))e.preventDefault()
  if(!$('#more-menu').hidden&&!e.target.closest('#more,#more-menu'))more(false)
})
document.addEventListener('paste',e=>{
  if($('#modal').open||$('#chooser').open||!e.clipboardData)return
  if([...e.clipboardData.items].some(item=>item.kind==='file'&&item.type.startsWith('image/'))){
    e.preventDefault()
    acquireImage('paste-image').catch(fail)
    return
  }
  if(e.target===source||e.target===textInput){
    const {value,selectionStart,selectionEnd}=e.target
    const size=pasteLength(value,selectionStart,selectionEnd,e.clipboardData.getData('text/plain'))
    if(size>e.target.maxLength){
      e.preventDefault()
      warn('粘贴后超出 '+(size-e.target.maxLength)+' 个字符。已保留当前输入，请缩短文字或分次拾取。')
    }
  }
})
document.addEventListener('focusin',e=>{
  if(!$('#more-menu').hidden&&!e.target.closest('#more,#more-menu'))more(false)
})
document.addEventListener('click',e=>{
  const heading=e.target.closest('.evidence summary')
  if(heading){
    e.preventDefault()
    toggleEvidence(heading)
    return
  }
  const el=e.target.closest('[data-act],[data-preview]')
  if(el)action({...el.dataset,tab:!!el.closest('.modes')},el).catch(fail)
})
$('#composer').addEventListener('submit',e=>{e.preventDefault();request('ask',textInput.value).catch(fail)})
$('#modal').addEventListener('submit',async e=>{
  e.preventDefault()
  const submit=e.submitter
  if(submit)submit.disabled=true
  try{if(await returnAction()!==false)$('#modal').close()}catch(error){fail(error)}
  finally{if(submit&&(!settingsPanel||$('#key-settings')?.hidden))submit.disabled=false}
})
$('#modal').addEventListener('close',()=>{
  if($('#modal').open)return
  settingsPanel?.stop()
  settingsPanel=null
  $('#modal').replaceChildren()
  call('compact',{flag:mode==='capture'}).catch(fail)
})
document.addEventListener('input',e=>{
  const input=e.target
  if(input===textInput){
    draft(t).text=input.value;draft(t).pos=input.selectionStart;sync();deferStore()
  }else if(input===source){inputHistory.clear();t.input=input.value;inputChanged();deferStore()}
  else if(input.id==='field'||input.id==='custom'){
    const custom=$('#field').value==='自定义'
    $('#custom').hidden=!custom
    customField=$('#custom').value
    t.field=custom?(customField.trim()||'自定义'):$('#field').value
    if(input.id==='field'){setField();icons()}
    deferStore()
  }else if(input.id==='provider'){
    selectProvider()
  }else if(input.id==='models'){
    settingsRevision++
    $('#model').value=input.value
    $('#model').hidden=$('#url').value.trim()===labBase&&!!input.value
    if(!input.value)$('#model').focus()
    $('#test-result').textContent=''
  }else if(['url','model','key','env','format','erase'].includes(input.id)){
    if(input.id==='url'){$('#key').value='';$('#vision-id').value=''}
    if(['url','key','env'].includes(input.id))$('#models').hidden=true
    $('#test-result').textContent=''
    syncSettings()
  }else if(input.id==='topic-search'){
    const query=input.value.trim().toLocaleLowerCase()
    $all('[data-archived]').forEach(row=>{
      const a=library[row.dataset.archived]
      row.hidden=![a.name,a.field].join(' ').toLocaleLowerCase().includes(query)
    })
    $('#no-topics').hidden=!!$('[data-archived]:not([hidden])')
  }else if(input.id==='find'){
    panel.query=input.value;panel.index=0
    clearTimeout(filterTimer)
    filterTimer=setTimeout(filterRecords,130)
  }
})
textInput.addEventListener('blur',()=>{if(active())draft(t).pos=textInput.selectionStart})
document.addEventListener('keydown',e=>{
  if(e.isComposing||e.keyCode===229||$('#modal').open||$('#chooser').open)return
  if(e.target===source&&e.ctrlKey&&!e.shiftKey&&!e.altKey&&e.key.toLowerCase()==='z'&&inputHistory.available(t)){
    e.preventDefault()
    action({act:'undo-input'}).catch(fail)
    return
  }
  if(e.key==='ArrowDown'&&e.target.matches('#field,#skill,#ask-skill')){
    e.preventDefault();e.target.click();return
  }
  if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='f'&&started&&!changing){
    e.preventDefault()
    const view=active()?'history':'topics'
    if(panel?.view!==view)openSide(view)
    const search=$('#find')||$('#topic-search')
    if(search){search.focus({preventScroll:true});search.select()}
    return
  }
  if(e.key==='Escape'){
    e.preventDefault()
    if(panel?.view==='tree'&&panel.wide){action({act:'tree-wide'}).catch(fail);return}
    if(closePreviewTerm())return
    if(!$('#branch-pane').hidden&&!panelStack.length){returnCurrent();return}
    if(!$('#more-menu').hidden){more(false);$('#more').focus();return}
    if(!$('#explain-selected').hidden){$('#explain-selected').hidden=true;return}
    if((e.target.id==='find'||e.target.id==='topic-search')&&e.target.value){
      e.target.value=''
      e.target.dispatchEvent(new Event('input',{bubbles:true}))
      return
    }
    if(panelStack.length){action({act:'lens-back'}).catch(fail);return}
    const back=mode==='capture'&&active()?'cancel-pick':!busy&&active()?.type==='term'?'dismiss-term':'mini'
    if(panel?.view==='tree'&&back==='dismiss-term'&&!e.target.closest('#lens')){
      action({act:back}).catch(fail);return
    }
    action({act:panel?'close':back}).catch(fail)
  }
  if(e.target.id==='find'&&(e.key==='Enter'||e.key==='ArrowDown')){
    e.preventDefault()
    clearTimeout(filterTimer)
    filterRecords()
    const row=$('#results .item')||$('#results .clusterhead')
    if(e.key==='Enter')row?.click()
    else row?.focus()
    return
  }
  if(e.key==='Enter'){
    if(e.target===source&&e.ctrlKey){e.preventDefault();action({act:'explain'}).catch(fail)}
    if(e.target===textInput&&!e.shiftKey){e.preventDefault();request('ask',textInput.value).catch(fail)}
    if(e.target.matches('[data-preview]'))action(e.target.dataset).catch(fail)
  }
})
document.addEventListener('scroll',()=>{$('#explain-selected').hidden=true},true)
document.addEventListener('selectionchange',()=>{
  if(getSelection().isCollapsed)$('#explain-selected').hidden=true
})
document.addEventListener('pointerup',e=>{
  const popup=$('#explain-selected')
  if(e.target.closest('#explain-selected'))return
  popup.hidden=true
  if(!e.target.closest('#answer,#workspace-source,#branch-pane')||busy)return
  selectionTarget=e.target.closest('#branch-pane')?panel.chosen:e.target.closest('.previous-answer')?.dataset.article||t.active
  if(selectionTarget==='root')return
  const text=getSelection().toString().trim()
  if(!text||text.length>250)return
  selection=text
  popup.textContent=selectionTarget!==t.active?'从这里追问选中文字':draft(t).text?'追加到草稿':'解释选中文字'
  popup.hidden=false
  const bounds=$('#reader').getBoundingClientRect()
  popup.style.left=Math.min(bounds.right-popup.offsetWidth-8,Math.max(bounds.left+8,e.clientX))+'px'
  popup.style.top=Math.max(8,e.clientY-50)+'px'
})
async function start(){
  const initial=await call('load')
  placeWindow(initial.plan)
  config=initial.config
  prefs=initial.prefs
  online.configure(initial.search)
  profile=readProfile(initial.readerProfile)
  const state=await storage.load(initial)
  ;({t,library,labels,pin,customField}=state)
  mode=openMode(t)
  folded=!!t.view?.folded
  customSkills=JSON.parse(initial.skills||'[]').map(v=>customSkill(v.id,v.name,v.instruction))
  showKeys(initial.pickup,initial.toggle,initial.snip)
  await call('pin',{flag:pin})
  if(!initial.workspace&&initial.state)await storage.save(true)
  render()
  if(mode==='capture')source.focus()
  started=true
  await call('ready')
  restoreTree()
}
start().catch(async error=>{
  fail(error)
  await call('startup-error')
  if(!started&&storage.loadingInput){
    dialog('最近的输入记录无法读取','<p>已确认阅读记录可以打开。继续后会单独保留受损的加密文件，并打开最近一次完整保存的主题。最后编辑的草稿可能无法恢复。</p>','打开已保存的主题',async()=>{
      await call('preserve-input')
      location.reload()
    })
    return
  }
  if(!started&&await call('hasPrevious')){
    dialog('无法打开阅读记录','<p>上一次成功保存的副本仍在。恢复后会回到上次保存的进度。</p>','恢复副本',async()=>{
      const original=JSON.parse(await call('previous'))
      hydrate(original,null)
      await call('recover')
      location.reload()
    })
  }
})
