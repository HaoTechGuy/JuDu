const clamp=(value,min,max)=>Math.max(min,Math.min(max,value))

// 使用图里的坐标保存中心点。窗口大小变化时同一个问题仍在原来的视野内。
export function frame(bounds,width,height){
  const fit=Math.min(1.3,(width-24)/bounds.width,(height-24)/bounds.height)
  return {bounds,width,height,fit:Math.max(Number.EPSILON,fit)}
}

export function camera(area,scale=area.fit,center={}){
  const {bounds:b,width,height,fit}=area
  const zoom=clamp(scale,Math.min(.2,fit),3)
  const w=width/zoom,h=height/zoom
  function axis(start,size,screen,point){
    const mid=start+size/2
    if(screen>=size)return mid
    const pad=12/zoom
    return clamp(point??mid,start+screen/2-pad,start+size-screen/2+pad)
  }
  return {zoom,x:axis(b.x,b.width,w,center.x),y:axis(b.y,b.height,h,center.y)}
}

export function anchoredZoom(area,from,scale,px,py){
  const {zoom}=camera(area,scale)
  const change=1/from.zoom-1/zoom
  return camera(area,zoom,{x:from.x+(px-area.width/2)*change,y:from.y+(py-area.height/2)*change})
}

export function attachDivider(board,view,save){
  const grip=board.querySelector('.tree-split')
  const info=board.querySelector('.tree-info')
  let horizontal,key,span,min,max,drag
  function display(ratio){
    info.style.flexBasis=ratio?clamp(span*ratio,min,max)+'px':''
    grip.setAttribute('aria-valuenow',String(Math.round(100*(1-info[key]/span))))
  }
  function resize(){
    horizontal=getComputedStyle(board).flexDirection==='row'
    key=horizontal?'clientWidth':'clientHeight'
    span=board[key]-grip[key]
    if(span<=0)return
    min=horizontal?290:108
    max=span-(horizontal?320:160)
    grip.setAttribute('aria-orientation',horizontal?'vertical':'horizontal')
    grip.setAttribute('aria-valuemin',String(Math.round(100*(1-max/span))))
    grip.setAttribute('aria-valuemax',String(Math.round(100*(1-min/span))))
    display(horizontal?view.treeCardWidth:view.treeCardHeight)
  }
  function remember(reset=false){
    const name=horizontal?'treeCardWidth':'treeCardHeight'
    if(reset){delete view[name];display(0)}
    else view[name]=info[key]/span
    save()
  }
  const position=event=>horizontal?event.clientX:event.clientY
  grip.addEventListener('pointerdown',event=>{
    if(!event.isPrimary||event.button!==0)return
    drag={id:event.pointerId,start:position(event),size:info[key]}
    grip.setPointerCapture(event.pointerId)
  })
  grip.addEventListener('pointermove',event=>{
    if(drag?.id===event.pointerId)display(clamp(drag.size+drag.start-position(event),min,max)/span)
  })
  grip.addEventListener('lostpointercapture',()=>{
    if(drag){drag=null;remember()}
  })
  grip.addEventListener('dblclick',()=>remember(true))
  grip.addEventListener('keydown',event=>{
    if(event.key==='Home'){event.preventDefault();remember(true);return}
    const delta={ArrowLeft:24,ArrowUp:24,ArrowRight:-24,ArrowDown:-24}[event.key]
    if(!delta)return
    event.preventDefault()
    display((info[key]+delta)/span)
    remember()
  })
  const observer=new ResizeObserver(resize)
  observer.observe(board)
  resize()
  return ()=>observer.disconnect()
}

export function attachCamera(pane,svg,saved,save){
  const bar=pane.parentElement.querySelector('.tree-zoom')
  const slider=bar.querySelector('input')
  const percent=bar.querySelector('[data-map=actual]')
  const box=svg.viewBox.baseVal
  const bounds={x:box.x,y:box.y,width:box.width,height:box.height}
  let area,current,automatic=!saved.zoom,drag,blockClick=false
  function draw(next,remember=false){
    current=next
    const {x,y,zoom}=next
    const w=area.width/zoom,h=area.height/zoom
    svg.setAttribute('viewBox',[x-w/2,y-h/2,w,h].join(' '))
    const value=Math.max(1,Math.round(zoom*100))
    percent.textContent=value+'%'
    slider.value=String(value)
    slider.setAttribute('aria-valuetext',value+'%')
    bar.querySelector('[data-map=out]').disabled=zoom<=Math.min(.2,area.fit)+1e-6
    bar.querySelector('[data-map=in]').disabled=zoom>=3
    bar.querySelector('[data-map=fit]').setAttribute('aria-pressed',String(automatic))
    pane.dataset.zoom=String(value)
    if(remember)save(automatic?{}:next)
  }
  function resize(){
    if(!pane.isConnected||pane.clientWidth<=24||pane.clientHeight<=24)return
    area=frame(bounds,pane.clientWidth,pane.clientHeight)
    slider.min=String(Math.max(1,Math.floor(Math.min(.2,area.fit)*100)))
    const last=current||saved
    draw(automatic?camera(area):camera(area,last.zoom,last))
  }
  function fit(){
    automatic=true
    draw(camera(area),true)
  }
  function zoomTo(target,event){
    automatic=false
    const r=pane.getBoundingClientRect()
    draw(anchoredZoom(area,current,target,event?event.clientX-r.left:area.width/2,event?event.clientY-r.top:area.height/2),true)
  }
  function locate(node,readable=true){
    if(!node||!area)return
    const r=node.getBoundingClientRect(),p=pane.getBoundingClientRect()
    if(!readable&&r.left>=p.left&&r.right<=p.right&&r.top>=p.top&&r.bottom<=p.bottom)return
    const point={x:current.x+((r.left+r.right)/2-p.left-p.width/2)/current.zoom,
      y:current.y+((r.top+r.bottom)/2-p.top-p.height/2)/current.zoom}
    automatic=false
    draw(camera(area,readable?Math.max(1,current.zoom):current.zoom,point),true)
  }
  const actions={
    fit,actual:()=>zoomTo(1),in:()=>zoomTo(current.zoom*1.25),out:()=>zoomTo(current.zoom/1.25),
    locate:()=>locate(svg.querySelector('.node.hot'))
  }
  bar.addEventListener('click',event=>{
    const command=event.target.closest('[data-map]')?.dataset.map
    if(command&&area)actions[command]()
  })
  slider.addEventListener('input',()=>zoomTo(Number(slider.value)/100))
  pane.addEventListener('wheel',event=>{
    if(!area||!event.deltaY)return
    event.preventDefault()
    const delta=event.deltaY*(event.deltaMode===1?16:event.deltaMode===2?area.height:1)
    zoomTo(current.zoom*Math.exp(clamp(-delta*.002,-.45,.45)),event)
  },{passive:false})
  pane.addEventListener('pointerdown',event=>{
    if(event.button!==0||!event.isPrimary||!area)return
    blockClick=false
    drag={id:event.pointerId,x:event.clientX,y:event.clientY,start:current}
  })
  pane.addEventListener('pointermove',event=>{
    if(!drag||event.pointerId!==drag.id)return
    const dx=event.clientX-drag.x,dy=event.clientY-drag.y
    if(!blockClick&&Math.hypot(dx,dy)<5)return
    if(!blockClick){
      pane.setPointerCapture(event.pointerId)
      pane.classList.add('panning')
      blockClick=true
    }
    const {start}=drag
    const next=camera(area,start.zoom,{x:start.x-dx/start.zoom,y:start.y-dy/start.zoom})
    if(next.x===current.x&&next.y===current.y)return
    automatic=false
    draw(next)
  })
  function release(event){
    if(!drag||event.pointerId!==drag.id)return
    drag=null
    pane.classList.remove('panning')
    if(blockClick&&!automatic)save(current)
  }
  for(const event of ['pointerup','pointercancel','lostpointercapture'])pane.addEventListener(event,release)
  pane.addEventListener('click',event=>{
    if(blockClick&&event.detail){event.preventDefault();event.stopPropagation()}
    blockClick=false
  },true)
  pane.addEventListener('keydown',event=>{
    const command={'+':'in','=':'in','-':'out','0':'fit',Home:'locate'}[event.key]
    if(command){event.preventDefault();actions[command]()}
    if((event.key===' '||event.key==='Enter')&&event.target.matches('.node')){
      event.preventDefault()
      event.target.dispatchEvent(new MouseEvent('click',{bubbles:true}))
    }
  })
  pane.addEventListener('focusin',event=>{
    if(event.target.matches('.node:focus-visible'))locate(event.target,false)
  })
  const observer=new ResizeObserver(resize)
  observer.observe(pane)
  resize()
  return {locate,disconnect:()=>observer.disconnect()}
}
