import {$,esc,i,icons} from './view.js'
import {fields} from './scene.js'
import {customSkill,getSkill,presets} from '../core/skills.mjs'

const marks=['sparkles','monitor','brain-circuit','landmark','magnet','boxes','flask-conical','sigma','pen-line']
const choices=fields.map((name,j)=>({name,id:name,icon:marks[j]}))
const face=option=>i(option.icon)+'<span>'+esc(option.name)+'</span>'+i('chevron-down')
const panel=()=>$('#chooser')

export function setPickers(t,custom){
  const field=choices.find(row=>row.name===t.field)||choices.at(-1)
  const skill=getSkill(t.skillId,custom)
  $('#field').value=field.id
  $('#field').innerHTML=face(field)
  $('#field').setAttribute('aria-label','阅读领域，'+field.name)
  $('#custom').hidden=field!==choices.at(-1)
  for(const el of [$('#skill'),$('#ask-skill')]){
    el.title=skill.name+' · '+skill.hint
    el.setAttribute('aria-label','阅读 Skill，'+skill.name)
    el.innerHTML=face(skill)
  }
}

export function choose({field,anchor,current,custom,onPick,onEdit}){
  const box=panel()
  const rows=field?choices:[...presets,...custom]
  box.className=field?'domains':'skills'
  const title=field?'阅读领域':'阅读 Skill'
  box.innerHTML=`<header><h2 id="chooser-title">${title}</h2><span class="spacer"></span>
    <button class="square" aria-label="关闭" data-close>${i('x')}</button></header>
    <div class="options" role="group" aria-label="${title}">
    ${rows.map((v,j)=>`<button data-option="${j}" aria-pressed="${current===v.id}" tabindex="${current===v.id?0:-1}">
      <span class="symbol ${v.icon}">${i(v.icon)}</span><span class="option-copy"><b>${esc(v.name)}</b>
      ${field?'':'<small>'+esc(v.hint)+'</small>'}</span>${current===v.id?i('check'):''}</button>`).join('')}</div>
    ${field?'':'<footer><button data-new>'+i('plus')+'新建 Skill</button><span class="spacer"></span>'+
      '<button data-edit>'+i('pen-line')+(current.startsWith('user-')?'编辑所选':'基于所选新建')+'</button></footer>'}`
  icons()
  const buttons=Array.from(box.querySelectorAll('[data-option]'))
  const reveal=()=>{
    if(!box.open)return
    const view=$('#reader').getBoundingClientRect()
    const r=anchor.getBoundingClientRect()
    box.style.width=Math.min(394,view.width-24)+'px'
    box.style.maxHeight=Math.min(490,view.height-24)+'px'
    box.style.left=Math.max(view.left+12,Math.min(view.right-box.offsetWidth-12,r.left+r.width/2-box.offsetWidth/2))+'px'
    const below=r.bottom+8
    const above=r.top-box.offsetHeight-8
    const y=below+box.offsetHeight<=view.bottom-12?below:above>=view.top+12?above:view.top+(view.height-box.offsetHeight)/2
    box.style.top=y+'px'
  }
  const watcher=new ResizeObserver(reveal)
  const detach=()=>{
    watcher.disconnect()
    window.removeEventListener('resize',reveal)
    window.removeEventListener('reader-placement',reveal)
    anchor.setAttribute('aria-expanded','false')
  }
  const close=()=>{
    detach()
    box.close()
    anchor.focus({preventScroll:true})
  }
  box.oncancel=e=>{e.preventDefault();close()}
  box.onclose=()=>{
    if(box.open)return
    detach()
  }
  box.onclick=e=>{
    const option=e.target.closest('[data-option]')
    if(option){
      close()
      onPick(rows[Number(option.dataset.option)])
    }else if(e.target.closest('[data-new],[data-edit]')){
      const base=e.target.closest('[data-edit]')?getSkill(current,custom):null
      close()
      onEdit(base)
    }else if(e.target.closest('[data-close]')||e.target===box&&(e.offsetX<0||e.offsetX>box.clientWidth||e.offsetY<0||e.offsetY>box.clientHeight))close()
  }
  box.onkeydown=e=>{
    const index=buttons.indexOf(document.activeElement)
    if(index<0)return
    const cols=field?2:1
    const next={ArrowRight:index+1,ArrowLeft:index-1,ArrowDown:index+cols,ArrowUp:index-cols,Home:0,End:buttons.length-1}[e.key]
    if(next===undefined)return
    e.preventDefault()
    buttons[index].tabIndex=-1
    const target=buttons[Math.max(0,Math.min(buttons.length-1,next))]
    target.tabIndex=0
    target.focus()
  }
  anchor.setAttribute('aria-expanded','true')
  box.showModal()
  reveal()
  watcher.observe($('#reader'))
  window.addEventListener('reader-placement',reveal)
  window.addEventListener('resize',reveal)
  box.querySelector('[aria-pressed="true"]').focus()
}

export function editSkill(base,custom,dialog,save,fail){
  const editing=base?.id.startsWith('user-')
  dialog(editing?'编辑 Skill':'新建 Skill',
    '<label for="skill-title">名称</label><input id="skill-title" maxlength="20" required placeholder="例如，研报审读">'+
    '<label for="skill-rules">阅读要求</label><textarea id="skill-rules" rows="7" maxlength="4000" required placeholder="说明关注点、分析步骤和需要核对的条件。"></textarea>'+
    '<label for="import-skill">从本机载入文字（可选）</label><input type="file" id="import-skill" accept=".md,.txt">'+
    '<p>支持 4000 字符以内的 SKILL.md 或文本。仅使用文字，不执行脚本。启用时会把要求发给所选模型，请确认其中没有密钥或隐私信息。</p>'+
    (editing?'<label class="inline"><input type="checkbox" id="remove-skill">删除这项 Skill，保留已有回答</label>':''),
    '保存',async()=>{
      const id=editing?base.id:'user-'+crypto.randomUUID()
      const next=custom.filter(v=>v.id!==id)
      if($('#remove-skill')?.checked)return save(next,'read')
      const skill=customSkill(id,$('#skill-title').value,$('#skill-rules').value)
      if(next.length>=30)throw Error('最多保存 30 个自定义 Skill。')
      if([...presets,...next].some(v=>v.name===skill.name))throw Error('名称已经存在，请换一个名称。')
      await save([...next,skill],id)
    })
  $('#skill-title').value=editing?base.name:''
  $('#skill-rules').value=base?.instruction||''
  $('#import-skill').onchange=async e=>{
    const file=e.target.files[0],input=$('#skill-rules')
    if(!file)return
    if(file.size>16000)return fail(Error('文件过长，请选取 4000 个字符以内的文字。'))
    const text=await file.text()
    if(!input.isConnected)return
    if(!text.trim()||text.length>4000||text.includes('\0'))return fail(Error('请选择 1 至 4000 个字符的文本。'))
    input.value=text
    $('#dialog-error').hidden=true
    input.focus()
  }
}
