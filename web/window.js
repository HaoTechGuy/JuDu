export function bindWindow(host,bar){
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
