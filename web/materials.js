import {$,i,esc,icons} from './view.js'
import {allowedURL} from '../core/sources.mjs'
import {draft,byId,sourceOf} from './scene.js'

export function attachedTo(t,mode){
  if(mode==='capture')return t.attachments||[]
  const parent=byId(t,t.active)
  return draft(t).attachments??parent.attachments??sourceOf(t,parent).attachments??[]
}
export function showCount(t,mode){
  const count=attachedTo(t,mode).length
  const badge=$(mode==='capture'?'#capture-sources':'#ask-sources')
  badge.innerHTML=i('library')+(mode==='capture'&&!count?'查资料':'资料')+(count?' '+count:'')
  badge.classList.toggle('linked',!!count)
  badge.title='为本次解读或追问添加事实来源'
  $('#attached-count').hidden=!count
  $('#attached-count').textContent=count||''
  $('#more').title=count?'已附加 '+count+' 份资料，点击管理':'引用、资料和导出'
}

function plain(html){
  const box=document.createElement('template')
  box.innerHTML=html
  return box.content.textContent.replace(/\s+/g,' ').trim()
}
export function sourceResults(provider,result){
  if(provider==='paper')return result.message.items.filter(v=>v.DOI&&v.title?.[0]).map(v=>{
    const title=plain(v.title[0]).slice(0,190)
    const excerpt=v.abstract?plain(v.abstract).slice(0,1300):''
    const date=v.published?.['date-parts']?.[0]?.join('-')||''
    return {title,text:excerpt||title,kind:excerpt?'Crossref · 摘要':'Crossref · 仅题名',date,
      url:'https://doi.org/'+v.DOI.split('/').map(encodeURIComponent).join('/')}
  })
  return result.pages.map(v=>({title:v.title,text:plain(v.excerpt).slice(0,1200),
    kind:'维基百科 · 检索片段',url:'https://'+provider+'.wikipedia.org/wiki/'+encodeURIComponent(v.key)})).filter(v=>v.text)
}

export function attachDialog(t,mode,dialog,call,save,fail){
  const list=[...attachedTo(t,mode)]
  let results=[],provider='zh',version=0
  dialog('事实来源',
    '<div id="chosen"></div><div class="providers">'+
    [['zh','中文百科'],['en','英文百科'],['paper','论文'],['note','摘录']].map(([id,name])=>`<button type="button" data-provider="${id}">${name}</button>`).join('')+
    '</div><div id="lookup"><div class="line"><input id="query" maxlength="100" aria-label="搜索关键词" placeholder="输入关键词，例：市盈率">'+
    '<button type="button" class="solid" id="search-source">搜索</button></div><small id="privacy"></small></div>'+
    '<div id="manual"><label for="doc-name">出处</label><input id="doc-name" maxlength="120" placeholder="文献、公告名称与页码">'+
    '<label for="doc-text">资料原文</label><textarea id="doc-text" rows="4" maxlength="1600"></textarea>'+
    '<button type="button" class="simple" id="append-note">添加摘录</button></div>'+
    '<div id="source-status" role="status"></div><div id="matches"></div>'+
    '<p>应用后，资料会随下一次请求发送给模型，后续追问可继续使用。每次最多 3 份，可随时移除。百科片段和论文题名仅作查找线索。</p>',
    '应用资料',async()=>{
      if(provider==='note'&&($('#doc-name').value.trim()||$('#doc-text').value.trim()))addNote()
      if(mode==='capture')t.attachments=list
      else draft(t).attachments=list
      showCount(t,mode);icons()
      await save()
    })
  const form=$('#task')
  function paint(){
    $('#chosen').innerHTML=list.map((v,j)=>`<div class="line"><span>${esc(v.title)}</span><button type="button" class="square" data-remove="${j}" aria-label="移除${esc(v.title)}">${i('x')}</button></div>`).join('')
    $('#matches').innerHTML=results.map((v,j)=>`<article><small>${esc(v.kind)} ${esc(v.date)}</small>
      <strong>${esc(v.title)}</strong><p>${esc(v.text.slice(0,165))}${v.text.length>165?'…':''}</p>
      <div class="line"><button type="button" class="simple" data-visit="${j}">打开出处 ${i('external-link')}</button><span class="spacer"></span>
      <button type="button" class="outline" data-add="${j}" ${list.some(a=>a.url===v.url)?'disabled>已添加':'>添加'}</button></div></article>`).join('')
    icons()
  }
  function tab(id){
    provider=id
    version++
    results=[]
    $('#lookup').hidden=id==='note'
    $('#manual').hidden=id!=='note'
    $('#privacy').textContent='仅将输入的关键词发送给'+(id==='paper'?' Crossref。':'维基百科。')
    $('#source-status').textContent=''
    $('#search-source').disabled=false
    $('#dialog-error').hidden=true
    for(const node of form.querySelectorAll('[data-provider]'))node.setAttribute('aria-pressed',String(node.dataset.provider===id))
    paint()
    $(id==='note'?'#doc-name':'#query').focus()
  }
  function add(item){
    if(list.length>=3)throw Error('请先移除一份资料。')
    list.push(item)
    paint()
  }
  function addNote(){
    const title=$('#doc-name').value.trim(),text=$('#doc-text').value.trim()
    if(!title||!text)throw Error('请填写资料出处和原文。')
    add({kind:'手动摘录',title,text})
    $('#doc-name').value=$('#doc-text').value=''
  }
  async function handle(e){
    const data=e.target.closest('button')?.dataset
    if(!data)return
    $('#dialog-error').hidden=true
    if(data.provider)return tab(data.provider)
    if(data.remove!==undefined){list.splice(Number(data.remove),1);return paint()}
    if(data.add!==undefined)return add(results[Number(data.add)])
    if(data.visit!==undefined){
      const url=results[Number(data.visit)].url
      if(!allowedURL(url))throw Error('暂不支持这个来源地址。')
      return call('open-source',{text:url})
    }
    if(e.target.id==='append-note')return addNote()
    if(e.target.id!=='search-source')return
    const text=$('#query').value.trim()
    if(!text)throw Error('请输入需要查询的关键词。')
    const ticket=++version,button=$('#search-source')
    results=[];paint()
    button.disabled=true
    $('#source-status').textContent='正在检索…'
    try{
      const raw=await call('lookup',{name:provider,text})
      if(!form.isConnected||version!==ticket)return
      results=sourceResults(provider,JSON.parse(raw))
      $('#source-status').textContent=results.length?'找到 '+results.length+' 条，选择后加入本次阅读。':'没有匹配的资料，请更换关键词。'
      paint()
    }catch(err){
      if(form.isConnected&&version===ticket){$('#source-status').textContent='';throw err}
    }finally{if(version===ticket)button.disabled=false}
  }
  form.addEventListener('click',e=>handle(e).catch(fail))
  $('#query').onkeydown=e=>{
    if(e.key==='Enter'&&!e.isComposing){e.preventDefault();$('#search-source').click()}
  }
  tab('zh')
}
