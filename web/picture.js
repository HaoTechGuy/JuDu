import {$,esc,i} from './view.js'

export function appendReading(before,value,limit){
  const text=value.trim()
  if(!text)throw Error('请先确认识别结果。')
  const combined=before+((before&&!before.endsWith('\n'))?'\n':'')+text
  if(combined.length>limit)throw Error('合并后超过 '+limit+' 个字符，请精简识别结果或缩小截图范围。')
  return combined
}

export function pictureDialog({picture,asQuestion,model,ready,call,dialog,apply,fail}){
  const {id,width,height}=picture
  const heading=asQuestion?'加入追问':'加入原文'
  let question=asQuestion
  let reading=false
  const content=`<div id="image-tool">
    <button type="button" id="snip-preview" aria-label="放大或还原图片" aria-pressed="false">
      <img id="snip-image" alt="待识别的截图"><small>${width} × ${height} · 点击放大</small>
    </button>
    <div class="line" id="image-actions"><button type="button" id="local-ocr" class="simple" aria-pressed="true">${i('scan-text')}增强取字</button>
      <button type="button" id="system-ocr" class="simple" aria-pressed="false">Windows</button>
      <span class="spacer"></span><button type="button" class="outline" id="vision-read">${i('sparkles')}<span id="vision-label">发送图片读图</span></button></div>
    <small id="image-privacy">${ready?'点击「发送图片读图」会把图片和读图要求发送给 '+esc(model)+'，可能产生费用。':'本机取字无需密钥。使用模型读图前，请在设置里配置支持图片的模型。'}</small>
    <input id="vision-question" aria-label="读图要求" maxlength="400" placeholder="读图要求（可选），例如，解释图中的曲线">
    <div id="image-state" role="status">正在本机识别…</div>
    <div id="review-lines"></div>
    <textarea id="image-text" aria-label="可编辑的识别结果" rows="5" placeholder="识别结果可以在这里修改"></textarea>
    ${asQuestion?'<div class="line image-target"><span>放入</span><button type="button" class="plain" data-target="ask" aria-pressed="true">当前追问</button><button type="button" class="plain" data-target="capture" aria-pressed="false">新原文</button></div>':''}
    <small>确认后只追加文字。原图不保存到主题和画像。</small>
  </div>`
  dialog('截图预览',content,heading,()=>{
    if(reading)throw Error('请等待识别完成。')
    apply($('#image-text').value,question)
  })
  const modal=$('#modal'),panel=$('#image-tool'),preview=$('#snip-preview')
  const input=$('#image-text'),state=$('#image-state'),vision=$('#vision-read'),ocr=$('#local-ocr')
  const request=$('#vision-question'),submit=$('#task [type=submit]')
  const system=$('#system-ocr'),review=$('#review-lines')
  const values=new Map()
  let active='ocr',lastQuestion=null,pending=[]
  const live=()=>panel.isConnected&&modal.open
  const canReview=()=>lastQuestion!==null&&lastQuestion===request.value.trim()
  const refresh=()=>{
    submit.disabled=reading||!input.value.trim()
    submit.textContent=question?'加入追问':'加入原文'
    vision.disabled=!ready||reading||(canReview()&&active==='vision')
    $('#vision-label').textContent=canReview()?'模型结果':'发送图片读图'
    ocr.disabled=reading||(active==='ocr'&&values.has('ocr'))
    system.disabled=reading||(active==='system-ocr'&&values.has('system-ocr'))
    request.disabled=reading||!ready
    input.readOnly=reading
    ocr.setAttribute('aria-pressed',String(active==='ocr'))
    system.setAttribute('aria-pressed',String(active==='system-ocr'))
    vision.setAttribute('aria-pressed',String(active==='vision'))
  }
  $('#snip-image').src='data:image/png;base64,'+picture.data
  modal.addEventListener('close',()=>{
    preview.querySelector('img').removeAttribute('src')
    call('drop-image',{name:id}).catch(fail)
  },{once:true})
  preview.onclick=()=>{
    const open=preview.classList.toggle('enlarged')
    preview.setAttribute('aria-pressed',String(open))
    preview.querySelector('small').textContent=width+' × '+height+(open?'　点击还原':'　点击放大')
  }
  for(const button of panel.querySelectorAll('[data-target]'))button.onclick=()=>{
    question=button.dataset.target==='ask'
    for(const option of panel.querySelectorAll('[data-target]'))option.setAttribute('aria-pressed',String(option===button))
    refresh()
  }
  input.oninput=()=>{
    values.set(active,input.value)
    if(active==='ocr'){pending=[];review.replaceChildren()}
    refresh()
  }
  function display(key){
    active=key
    input.value=values.get(key)
    input.scrollTop=0
    $('#dialog-error').hidden=true
    const name=key==='ocr'?'增强取字':key==='system-ocr'?'Windows 取字':'模型读图'
    state.textContent=input.value?name+' · 已显示本次结果，请核对数字和符号。':'未识别到文字，可切换识别方式或手动输入。'
    review.replaceChildren()
    if(key==='ocr'&&pending.length&&input.value){
      const lines=input.value.split('\n')
      review.append('建议核对')
      for(const row of pending.slice(0,8)){
        const item=document.createElement('button')
        item.type='button'
        item.textContent='第 '+row+' 行'
        item.onclick=()=>{
          const start=lines.slice(0,row-1).reduce((pos,line)=>pos+line.length+1,0)
          input.focus()
          input.setSelectionRange(start,start+lines[row-1].length)
        }
        review.append(item)
      }
    }
    refresh()
  }
  async function recognize(key){
    if(reading)return
    const useModel=key==='vision'
    if(values.has(key)&&(!useModel||canReview()))return display(key)
    reading=true
    refresh()
    review.replaceChildren()
    $('#dialog-error').hidden=true
    state.textContent=useModel?'模型正在读图…':key==='ocr'?'正在本机增强识别，图片不上传…':'Windows 正在本机识别…'
    try{
      const reply=await call(key,useModel?{name:id,text:request.value.trim()}:{name:id})
      if(!live())return
      if(key==='ocr')pending=reply.review
      if(useModel)lastQuestion=request.value.trim()
      values.set(key,key==='system-ocr'?reply:reply.text)
      display(key)
    }catch(error){
      if(live()){
        state.textContent=useModel?'模型读图未完成，原有文字已保留。':'本机取字未完成。'
        fail(error)
      }
    }finally{
      reading=false
      if(live())refresh()
    }
  }
  vision.onclick=()=>recognize('vision')
  ocr.onclick=()=>recognize('ocr')
  system.onclick=()=>recognize('system-ocr')
  request.oninput=refresh
  request.onkeydown=e=>{if(e.key==='Enter')e.preventDefault()}
  recognize('ocr')
}
