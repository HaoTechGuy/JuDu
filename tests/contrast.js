// 由桌面测试在 WebView2 中读取计算样式，使用浏览器的颜色转换得到相对亮度。
(()=>{
  const {document,getComputedStyle}=globalThis
  const ctx=document.createElement('canvas').getContext('2d',{willReadFrequently:true})
  const cache=new Map()
  function brightness(color){
    if(!cache.has(color)){
      ctx.clearRect(0,0,1,1)
      ctx.fillStyle=color
      ctx.fillRect(0,0,1,1)
      const [r,g,b]=Array.from(ctx.getImageData(0,0,1,1).data,v=>v/255)
        .map(v=>v<=.04045?v/12.92:((v+.055)/1.055)**2.4)
      cache.set(color,.2126*r+.7152*g+.0722*b)
    }
    return cache.get(color)
  }
  function surface(el){
    for(let node=el;node;node=node.parentElement){
      const color=getComputedStyle(node).backgroundColor
      if(color!=='rgba(0, 0, 0, 0)')return color
    }
    throw Error('控件没有背景')
  }
  const checks=[],failed=[]
  function measure(el,fg,bg,minimum){
    const a=brightness(fg),b=brightness(bg)
    const ratio=(Math.max(a,b)+.05)/(Math.min(a,b)+.05)
    const record={name:el.id||el.getAttribute('class')||el.localName,fg,bg,minimum,ratio:ratio.toFixed(2)}
    checks.push(record)
    if(ratio<minimum)failed.push(record)
  }
  const region=document.querySelector('dialog[open]')||document.querySelector('#layout')
  for(const el of region.querySelectorAll('*')){
    if(!el.getClientRects().length||el.closest('svg')||getComputedStyle(el).visibility!=='visible')continue
    const text=Array.from(el.childNodes).some(n=>n.nodeType===3&&n.textContent.trim())
    if(text||el.matches('input,textarea,select'))measure(el,getComputedStyle(el).color,surface(el),4.5)
    if(el.matches('input[placeholder],textarea[placeholder]'))measure(el,getComputedStyle(el,'::placeholder').color,surface(el),4.5)
  }
  for(const icon of region.querySelectorAll('svg.lucide')){
    if(icon.getClientRects().length)measure(icon,getComputedStyle(icon).color,surface(icon),3)
  }
  for(const label of region.querySelectorAll('#graph text,#graph tspan')){
    const rect=label.closest('.node,.edgeLabel')?.querySelector('rect')
    measure(label,getComputedStyle(label).fill,rect?getComputedStyle(rect).fill:surface(label),4.5)
  }
  if(failed.length||!checks.length)return JSON.stringify(failed)
  checks.sort((a,b)=>Number(a.ratio)-Number(b.ratio))
  return '通过 '+getComputedStyle(document.documentElement).colorScheme+' '+checks.length+' 项，文字最低 '+checks.find(x=>x.minimum===4.5).ratio+'，图标最低 '+checks.find(x=>x.minimum===3).ratio
})()
