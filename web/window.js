export function bindWindow(host,bar){
  bindResize(host)
  let drag=null
  bar.addEventListener('pointerdown',event=>{
    if(!event.isPrimary||event.button!==0||event.target.closest('button')||document.documentElement.dataset.expanded==='true')return
    drag={id:event.pointerId,x:event.screenX,y:event.screenY,dx:0,dy:0}
    bar.setPointerCapture(event.pointerId)
    host.postMessage({op:'drag-start'})
  })
  bar.addEventListener('pointermove',event=>{
    if(!drag||event.pointerId!==drag.id)return
    const dx=Math.round((event.screenX-drag.x)*window.devicePixelRatio)
    const dy=Math.round((event.screenY-drag.y)*window.devicePixelRatio)
    if(!drag.dx&&!drag.dy&&Math.hypot(dx,dy)<4)return
    drag.dx=dx;drag.dy=dy
    host.postMessage({op:'drag',dx,dy})
  })
  function done(event){
    if(!drag||event.pointerId!==drag.id)return
    const {dx,dy}=drag
    drag=null
    host.postMessage({op:'drag-end',dx,dy})
  }
  for(const type of ['pointerup','pointercancel','lostpointercapture'])bar.addEventListener(type,done)
  bar.addEventListener('dblclick',event=>{
    if(!event.target.closest('button'))document.querySelector('[data-act="maximize"]').click()
  })
}

function bindResize(host){
  const group=document.querySelector('#window-edges')
  for(const edge of ['n','s','w','e','ne','nw','se','sw']){
    const grip=document.createElement('div')
    grip.dataset.edge=edge
    grip.style.cursor=edge+'-resize'
    if(edge==='se')grip.title='拖动调整窗口大小，双击恢复默认尺寸'
    group.append(grip)
  }
  let active=null,frame=0
  const update=()=>{
    frame=0
    if(active)host.postMessage({op:'size',dx:active.dx,dy:active.dy})
  }
  group.addEventListener('pointerdown',e=>{
    if(!e.isPrimary||e.button!==0||!e.target.dataset.edge||active)return
    e.preventDefault()
    active={id:e.pointerId,x:e.screenX,y:e.screenY,dx:0,dy:0,scale:devicePixelRatio}
    e.target.setPointerCapture(e.pointerId)
    group.classList.add('sizing')
    host.postMessage({op:'size-start',name:e.target.dataset.edge})
  })
  group.addEventListener('pointermove',e=>{
    if(!active||e.pointerId!==active.id)return
    active.dx=Math.round((e.screenX-active.x)*active.scale)
    active.dy=Math.round((e.screenY-active.y)*active.scale)
    if(!frame)frame=requestAnimationFrame(update)
  })
  const finish=e=>{
    if(!active||e.pointerId!==active.id)return
    if(frame)cancelAnimationFrame(frame)
    frame=0
    const {dx,dy}=active
    active=null
    group.classList.remove('sizing')
    host.postMessage({op:'size-end',dx,dy})
  }
  for(const type of ['pointerup','pointercancel','lostpointercapture'])group.addEventListener(type,finish)
  group.addEventListener('dblclick',e=>{
    if(e.target.dataset.edge==='se')host.postMessage({op:'size-default'})
  })
}
