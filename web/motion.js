// 同一动画进度同时控制侧栏和 Windows 可见区域。切换方向时从当前位置继续。
export const duration={open:380,close:295}
export function ease(t){
  return t*t*(3-2*t)
}
export function createDrawer(host,root,lens,reader) {
  let progress=0,request=0,direction='left',opened=false
  const reduced=matchMedia('(prefers-reduced-motion: reduce)')
  function draw(next){
    progress=next
    const position=Math.round(next*10000)
    const shift=(direction==='left'?1:-1)*(1-next)*100
    lens.style.transform='translate3d('+shift+'%,0,0)'
    lens.style.opacity=String(.55+.45*next)
    root.style.setProperty('--reveal',String(next))
    host.postMessage({op:'slide',position})
  }
  function settle(){
    if(request)cancelAnimationFrame(request)
    request=0
    draw(opened?1:0)
    root.classList.remove('moving')
    root.dataset.state=opened?'open':'shut'
    if(!opened){
      lens.hidden=true
      lens.replaceChildren()
    }
  }
  let pixels
  function sizeSurface(){
    if(!pixels)return
    const ratio=window.devicePixelRatio
    root.style.width=pixels.width/ratio+'px'
    root.style.height=pixels.height/ratio+'px'
  }
  window.addEventListener('resize',sizeSurface)
  function place({side,main,extent,height,rounded}){
    // 直接使用窗口客户区的像素尺寸，保留非整数显示缩放下的小数部分。
    pixels={width:main+extent,height}
    sizeSurface()
    direction=side
    root.dataset.side=side
    document.documentElement.dataset.edge=rounded?'system':'line'
    document.documentElement.dataset.side=side
    document.documentElement.style.setProperty('--main',100*main/(main+extent)+'%')
    reader.inert=opened&&side==='inside'
    draw(progress)
  }
  function move(open){
    if(opened===open)return
    opened=open
    if(request)cancelAnimationFrame(request)
    const from=progress,to=open?1:0
    const distance=Math.abs(to-from)
    lens.hidden=false
    lens.inert=!open
    reader.inert=open&&direction==='inside'
    if(reduced.matches||distance<.002){settle();return}
    const period=(open?duration.open:duration.close)*Math.sqrt(distance)
    root.classList.add('moving')
    root.dataset.state=open?'opening':'closing'
    const start=performance.now()
    function step(now) {
      const elapsed=Math.max(0,now-start)
      if(elapsed>=period){settle();return}
      draw(from+(to-from)*ease(elapsed/period))
      request=requestAnimationFrame(step)
    }
    request=requestAnimationFrame(step)
  }
  reduced.addEventListener('change',()=>{if(request)settle()})
  return {move,place,settle}
}
