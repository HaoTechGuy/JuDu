import {$,esc,i} from './view.js'

const keys=['pickup','toggle','snip']
const names=['拾取选中文字','唤出或收起','截图读图']
const defaults=['Ctrl+Alt+J','Ctrl+Alt+K','Ctrl+Alt+S']
let ticket=0

export function shortcutFields(){
  return `<section id="key-settings" class="settings-page" hidden>
    <p>点击右侧按键，直接按下新的组合。按 Esc 取消录入。</p>
    ${keys.map((key,index)=>`<div class="key-row">
      <span id="name-${key}">${names[index]}</span>
      <button type="button" id="pref-${key}" aria-describedby="hint-${key}" class="record-key"></button>
      <button type="button" id="clear-${key}" class="square" title="停用${names[index]}快捷键" aria-label="停用${names[index]}快捷键">${i('x')}</button>
      <small id="hint-${key}" role="status"></small>
    </div>`).join('')}
    <div class="key-tools"><button type="button" class="simple" id="default-keys">${i('undo-2')}恢复默认</button>
      <button type="button" class="simple" id="check-keys">重新检查</button></div>
    <small>可使用 Ctrl 或 Alt 搭配字母、数字，也可加 Shift。支持 F1 至 F11 和 F13 至 F24。全局快捷键会在其他应用中生效。</small>
  </section>`
}

function display(value){
  return value?value.split('+').map(key=>'<kbd>'+esc(key)+'</kbd>').join('<span>+</span>'):'点击设置'
}

export function bindSettings({prefs,call,fail,initial,onSaved,saveSearch}){
  const submit=$('#task [type=submit]')
  const models=$('#model-settings')
  const shortcuts=$('#key-settings')
  const search=$('#search-settings')
  let searchChanged=false
  const buttons=keys.map(key=>$('#pref-'+key))
  const tabs=[...$('#settings-tabs').querySelectorAll('button')]
  let values=keys.map(key=>prefs[key])
  let errors=[],recording=-1,epoch=0,revision=0,checking=false,saving=false
  let preview='',invalid='',modelChanged=false
  const changed=()=>values.some((value,j)=>value!==prefs[keys[j]])
  function draw(){
    if(!shortcuts.isConnected)return
    buttons.forEach((button,j)=>{
      const recordingHere=j===recording
      const key=keys[j],value=values[j]
      const error=recordingHere?invalid:errors[j]
      const hint=$('#hint-'+key)
      const basic=/^(Ctrl|Alt)\+[A-Z0-9]$/.test(value)
      const status=!value?'已停用':checking?'正在检查…':basic?'可能覆盖其他应用中的常用按键。':value!==prefs[key]?'可以使用，保存后生效。':''
      button.innerHTML=recordingHere?(preview?display(preview):'请按下组合键'):display(value)
      button.setAttribute('aria-label',names[j]+'，'+(recordingHere?'正在录入':value||'点击设置'))
      button.setAttribute('aria-pressed',String(recordingHere))
      button.setAttribute('aria-invalid',String(!!error))
      hint.textContent=error||(recordingHere?'按 Esc 取消录入':status)
      hint.hidden=!hint.textContent
      hint.classList.toggle('problem',!!error)
      $('#clear-'+key).disabled=!value||saving
      button.disabled=saving
    })
    if(!shortcuts.hidden)submit.disabled=checking||saving||recording>=0||errors.some(Boolean)
    $('#check-keys').disabled=checking||saving
    $('#default-keys').disabled=saving
  }
  async function check(){
    const id=++revision
    checking=true
    errors=[]
    draw()
    try{
      const result=await call('check-shortcuts',{bindings:values})
      if(id===revision)errors=result
    }finally{
      if(id===revision){checking=false;draw()}
    }
  }
  function stop(){
    if(recording<0)return
    recording=-1
    call('record-shortcut',{flag:false}).catch(fail)
    draw()
  }
  function page(name){
    stop()
    const active=name==='keys'
    shortcuts.hidden=!active
    search.hidden=name!=='search'
    $('#model-page').hidden=models.disabled=name!=='models'
    for(const tab of tabs)tab.setAttribute('aria-pressed',String(tab.dataset.page===name))
    $('#dialog-error').hidden=true
    submit.textContent=active?'保存快捷键':name==='search'?'保存搜索设置':'保存模型设置'
    submit.disabled=false
    if(active)check().catch(fail)
  }
  for(const tab of tabs)tab.onclick=()=>page(tab.dataset.page)
  models.addEventListener('input',()=>{modelChanged=true})
  search.addEventListener('input',()=>{searchChanged=true})
  buttons.forEach((button,j)=>{
    button.onclick=()=>{
      if(saving)return
      recording=j
      preview=invalid=''
      epoch=++ticket
      draw()
      call('record-shortcut',{flag:true,epoch}).catch(error=>{recording=-1;draw();fail(error)})
    }
    $('#clear-'+keys[j]).onclick=()=>{
      stop()
      values[j]=''
      check().catch(fail)
    }
  })
  $('#default-keys').onclick=()=>{stop();values=defaults.slice();check().catch(fail)}
  $('#check-keys').onclick=()=>{stop();check().catch(fail)}
  page(initial)
  return {
    stop,
    accept(data){
      if(data.epoch!==epoch||recording<0)return
      if(data.value){
        values[recording]=data.value
        recording=-1
        check().catch(fail)
        return
      }
      if(data.done)recording=-1
      preview=data.preview||''
      invalid=data.invalid||''
      draw()
    },
    async submit(saveModel){
      if(!search.hidden){
        await saveSearch()
        searchChanged=false
        if(modelChanged){page('models');return false}
        if(changed()){page('keys');return false}
        return true
      }
      if(shortcuts.hidden){
        await saveModel()
        modelChanged=false
        if(searchChanged){page('search');return false}
        if(changed()){page('keys');return false}
        return true
      }
      if(checking||recording>=0||saving)return false
      saving=true
      draw()
      try{
        const result=await call('shortcut',{bindings:values})
        errors=result.errors
        if(errors.some(Boolean))return false
        prefs=result.prefs
        onSaved(result)
        if(searchChanged){page('search');return false}
        if(modelChanged){page('models');return false}
        return true
      }finally{saving=false;draw()}
    }
  }
}
