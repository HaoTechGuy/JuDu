import {$,esc,icons} from './view.js'
import {freshProfile,fieldStats,markTerm,levels,styles,preference,includeHistory,trimProfile} from './profile.js'

const modes=[['personal','个性化'],['local','仅统计'],['off','暂停']]
const descriptions={
  personal:'按领域学习。解读时仅发送本领域的讲解要求、你填写的目标和本次遇到的相关术语。',
  local:'继续在本机积累阅读习惯，不把画像提示发给模型。',
  off:'停止积累和使用画像。已保存的画像仍可管理。'
}
function choice(key,items,selected,label){
  return `<div class="profile-options" role="group" aria-label="${label}">`+items.map(([value,title])=>
    `<button type="button" data-choice="${key}" data-value="${esc(value)}" aria-pressed="${value===selected}">${esc(title)}</button>`
  ).join('')+'</div>'
}
function summary(p){
  const total=key=>p.fields.reduce((sum,v)=>sum+v[key],0)
  return `<div class="profile-counts">${[['解读',total('reads')],['追问',total('asks')],['查词',total('lookups')],['已掌握',p.terms.filter(v=>v.known).length]].map(([label,count])=>
    '<div><strong>'+count.toLocaleString('zh-CN')+'</strong><small>'+label+'</small></div>').join('')}</div>`
}
function insight(f,mode){
  if(mode==='off')return '画像已暂停，当前设置和以往记录仍保留在本机。'
  if(mode==='local')return '仅在本机记录和展示习惯，不会改变模型的回答。'
  const preferred=preference(f)
  const skill=[...f.skills].sort((a,b)=>b.count-a.count)[0]
  const learned=preferred?.explicit?'已指定「'+preferred.style+'」。':preferred?
    '近期 '+preferred.total+' 次记录中，'+preferred.count+' 次侧重「'+preferred.style+'」。后续将优先采用这种讲法。':
    '先按当前问题和 Skill 解读，等阅读习惯更明确后自动调整。'
  return learned+(skill?' 常用 Skill 为「'+skill.name+'」，共 '+skill.count+' 次。':'')
}
function termRows(p,field,filter){
  const words=p.terms.filter(v=>v.field===field&&v.word.toLowerCase().includes(filter.trim().toLowerCase()))
    .sort((a,b)=>b.last-a.last)
  if(!words.length)return '<p>暂时没有匹配的术语。阅读时点击带下划线的词，就能在这里管理。</p>'
  return words.map(v=>`<div class="term-entry">
    <span><b>${esc(v.word)}</b><small>${v.hits} 次查阅${v.hits>=2&&!v.known?' · 下次多讲':''}</small></span>
    <button type="button" class="simple" data-master="${esc(v.word)}" aria-pressed="${v.known}">${v.known?'已掌握':'标记掌握'}</button>
    <button type="button" class="plain" data-forget="${esc(v.word)}" aria-label="忘记${esc(v.word)}">忘记</button></div>`).join('')
}

export function profileDialog({profile,field,active,library,open,dialog,save,fail}){
  const p=structuredClone(profile)
  let selected=field||'自动识别'
  let importing=false
  fieldStats(p,selected)
  dialog('我的阅读画像','<div id="profile"></div>','保存画像',async()=>{
    if(importing)throw Error('历史统计尚未结束。')
    if($('#clear-profile').checked){
      await save({...freshProfile(),mode:'off',imported:true})
      return
    }
    trimProfile(p)
    await save(p)
  })
  const root=$('#profile')
  const main=$('#task')
  function paint(){
    const f=fieldStats(p,selected)
    const ordered=[...p.fields].sort((a,b)=>b.reads-a.reads||b.last-a.last)
    root.innerHTML=summary(p)+
      choice('mode',modes,p.mode,'画像使用方式')+
      '<p id="privacy-hint">'+descriptions[p.mode]+'</p>'+
      '<div class="profile-section">分领域设置 <small>按解读次数排列</small></div>'+
      choice('field',ordered.map(v=>[v.field,v.field+' · '+v.reads]),selected,'阅读领域')+
      '<div id="profile-insight">'+esc(insight(f,p.mode))+'</div>'+
      '<div class="profile-section">我的基础</div>'+choice('level',levels.map(s=>[s,s]),f.level,'我的基础')+
      '<div class="profile-section">讲解方式</div>'+choice('style',styles.map(s=>[s,s]),f.style,'讲解方式')+
      '<label for="reader-goal">在这个领域的背景和目标（可选）</label>'+
      '<textarea id="reader-goal" rows="2" maxlength="160" placeholder="例如，我在做电磁仿真，想多看边界条件和单位检查。"></textarea>'+
      '<small>个性化开启时会发送给所选模型，请勿填写敏感信息。</small>'+
      `<details class="profile-block" id="term-book"><summary>管理术语 · ${p.terms.filter(v=>v.field===selected).length}</summary>
        <input id="term-filter" aria-label="查找术语" placeholder="查找术语" type="search">
        <div id="terms-list"></div></details>
       <details class="profile-block" id="profile-control"><summary>数据与隐私</summary>
       <p>按领域保留本机统计、个人要求和术语。最近 12 条讲解记录里，同一种方式出现至少两次且次数领先，才会自动采用。手动设置优先。</p>
       <p>不保存原始问答到画像。仅记录最近查过的 300 个未掌握术语，已标记掌握的词单独保留。画像与阅读历史分别加密保存，删除主题不会自动删除画像。</p>
       ${p.imported?'':`<button type="button" class="outline" id="learn-history" ${p.mode==='off'?'disabled':''}>纳入已有主题</button>
         <small>仅在本机统计首次启用前的记录。跳过回收站和重复分支，保存后生效。</small>`}
       <label class="inline"><input type="checkbox" id="clear-profile">保存时清空画像并暂停学习</label>
       <small>保留原有主题。清空后仅从重新开启时开始积累。</small></details>
       <div role="status" id="profile-result"></div>`
    $('#reader-goal').value=f.goal
    $('#terms-list').innerHTML=termRows(p,selected,'')
    icons()
  }
  function updateTerms(){
    $('#terms-list').innerHTML=termRows(p,selected,$('#term-filter').value)
    $('#term-book summary').textContent='管理术语 · '+p.terms.filter(v=>v.field===selected).length
    $('.profile-counts').outerHTML=summary(p)
  }
  async function handle(e){
    const button=e.target.closest('button')
    if(!button||importing)return
    const d=button.dataset
    const f=fieldStats(p,selected)
    if(d.choice==='field'){
      selected=d.value
      const clear=$('#clear-profile').checked
      paint()
      $('#clear-profile').checked=clear
      root.querySelector('[data-choice=field][aria-pressed=true]').focus({preventScroll:true})
    }else if(d.choice){
      if(d.choice==='mode'){
        p.mode=d.value
        $('#privacy-hint').textContent=descriptions[p.mode]
        if($('#learn-history'))$('#learn-history').disabled=p.mode==='off'
      }else{
        f[d.choice]=d.value
      }
      $('#profile-insight').textContent=insight(f,p.mode)
      for(const option of button.parentElement.children)option.setAttribute('aria-pressed',String(option===button))
    }else if(d.master){
      markTerm(p,selected,d.master,button.getAttribute('aria-pressed')!=='true')
      updateTerms()
    }else if(d.forget){
      p.terms=p.terms.filter(v=>v.field!==selected||v.word!==d.forget)
      updateTerms()
    }else if(button.id==='learn-history'){
      importing=true
      root.inert=true
      main.querySelector('[type=submit]').disabled=true
      button.textContent='正在本机统计…'
      try{
        const count=await includeHistory(p,active,library,async row=>{
          if(!root.isConnected)throw Error('已取消统计。')
          return open(row)
        })
        if(!root.isConnected)return
        selected=[...p.fields].sort((a,b)=>b.reads-a.reads)[0].field
        paint()
        $('#profile-result').textContent='已统计 '+count+' 条历史记录。点击「保存画像」生效。'
      }finally{
        importing=false
        root.inert=false
        main.querySelector('[type=submit]').disabled=false
        button.textContent='纳入已有主题'
      }
    }
  }
  root.addEventListener('input',e=>{
    if(e.target.id==='reader-goal')fieldStats(p,selected).goal=e.target.value
    if(e.target.id==='term-filter')updateTerms()
  })
  root.addEventListener('click',e=>handle(e).catch(err=>{if(root.isConnected)fail(err)}))
  paint()
}
