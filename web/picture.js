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
    <div class="line" id="image-actions"><button type="button" id="local-ocr" class="simple" aria-pressed="true">${i('scan-text')}本机取字</button>
      <span class="spacer"></span><button type="button" class="outline" id="vision-read">${i('sparkles')}<span id="vision-label">发送图片读图</span></button></div>
    <small id="image-privacy">${ready?'点击「发送图片读图」会把图片和读图要求发送给 '+esc(model)+'，可能产生费用。':'本机取字无需密钥。使用模型读图前，请在设置里配置支持图片的模型。'}</small>
    <input id="vision-question" aria-label="读图要求" maxlength="400" placeholder="读图要求（可选），例如，解释图中的曲线">
    <div id="image-state" role="status">Windows 正在本机识别…</div>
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
  let local='',result='',showLocal=true,lastQuestion=null
  const live=()=>panel.isConnected&&modal.open
  const canReview=()=>lastQuestion!==null&&lastQuestion===request.value.trim()
  const refresh=()=>{
    submit.disabled=reading||!input.value.trim()
    submit.textContent=question?'加入追问':'加入原文'
    vision.disabled=!ready||reading||(canReview()&&!showLocal)
    $('#vision-label').textContent=canReview()?'模型结果':'发送图片读图'
    ocr.disabled=reading||showLocal
    request.disabled=reading||!ready
    input.readOnly=reading
    ocr.setAttribute('aria-pressed',String(showLocal))
    vision.setAttribute('aria-pressed',String(!showLocal))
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
    if(showLocal)local=input.value
    else result=input.value
    refresh()
  }
  ocr.onclick=()=>{
    showLocal=true
    input.value=local
    state.textContent=local?'本机文字 · 请核对数字和标点。':'本机没有识别到文字，可以手动填写。'
    $('#dialog-error').hidden=true
    refresh()
  }
  async function recognize(useModel){
    if(reading)return
    reading=true
    refresh()
    $('#dialog-error').hidden=true
    state.textContent=useModel?'模型正在读图…':'Windows 正在本机识别…'
    try{
      const reply=useModel?await call('vision',{name:id,text:request.value.trim()}):await call('ocr',{name:id})
      if(!live())return
      showLocal=!useModel
      if(useModel){result=reply.text;lastQuestion=request.value.trim()}
      else local=reply
      input.value=showLocal?local:result
      state.textContent=useModel?'模型读图 · 请与图片核对。':local?'本机取字完成 · 图片未发送。':'未识别到文字。图表和公式可以使用模型读图。'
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
  vision.onclick=()=>{
    if(!canReview())return recognize(true)
    showLocal=false
    input.value=result
    state.textContent='模型读图 · 已显示本次结果。'
    $('#dialog-error').hidden=true
    refresh()
  }
  request.oninput=refresh
  request.onkeydown=e=>{if(e.key==='Enter')e.preventDefault()}
  recognize(false)
}
