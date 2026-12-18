// 固定资料仅提供概念背景。金额、日期与公司事件需要用户提供的原始披露。
const library=[
  [/市盈率|每股收益|\bP\s*\/\s*E\b|\bEPS\b/i,'Investor.gov · 市盈率','市盈率是股价与每股收益的比值。','https://www.investor.gov/introduction-investing/investing-basics/glossary/price-earnings-pe-ratio'],
  [/现金流|资产负债表|利润表|营业收入|营收|净利润|财报|cash flow|net income|revenue/i,'SEC · 财务报表入门','利润表反映一段期间内的收入和费用。现金流量表分别列示经营、投资与筹资活动的现金流。','https://www.sec.gov/about/reports-publications/beginners-guide-financial-statements'],
  [/复利|compound interest/i,'Investor.gov · 复利','复利计算中，已经产生的利息也会参与后续计息。','https://www.investor.gov/additional-resources/information/youth/teachers-classroom-resources/what-compound-interest'],
  [/梯度下降|学习率|优化器|gradient descent|learning rate/i,'Google · 梯度下降','在线性回归中，梯度下降通过反复更新权重和截距来减小损失。','https://developers.google.com/machine-learning/crash-course/linear-regression/gradient-descent'],
  [/幂等|idempotent/i,'MDN · HTTP 幂等性','对幂等 HTTP 方法，重复发送相同请求与发送一次请求预期对服务器产生相同效果。','https://developer.mozilla.org/en-US/docs/Glossary/Idempotent'],
  [/热方程|热传导方程|heat equation|heat conduction equation/i,'MathWorld · 热传导方程','热传导方程描述温度分布随时间的扩散过程。','https://mathworld.wolfram.com/HeatConductionEquation.html'],
  [/磁通量|法拉第电磁感应|感应电动势|magnetic flux/i,'OpenStax · 法拉第定律','闭合回路中的感应电动势与穿过回路的磁通量的变化率有关。','https://openstax.org/books/university-physics-volume-2/pages/13-1-faradays-law'],
  [/电磁波|波长|电磁频谱|wavelength/i,'NASA · 电磁波','连续两个波峰之间的距离是波长。频率表示单位时间内的振动次数。','https://science.nasa.gov/ems/02_anatomy/'],
  [/有限元|单元阶次|形函数|element order/i,'COMSOL · 单元阶次','在单元数量相同时，改变离散化阶次会影响计算所需的资源和求解精度。','https://www.comsol.com/support/learning-center/article/understanding-and-changing-the-element-order-47301']
]
export function materials(source,question,attached=[]){
  if(!Array.isArray(attached)||attached.length>3)throw Error('一次最多附加三份资料。')
  const result=attached.map(row=>{
    if(!row.title?.trim()||!row.text?.trim()||row.text.length>1600)throw Error('资料缺少标题、正文或超过字数限制。')
    return {...row}
  })
  for(const [match,title,text,url] of library){
    if(match.test(source+' '+question)&&!result.some(r=>r.url===url)){
      result.push({title,text,url,kind:'内置资料摘要'})
      if(result.length>=attached.length+2)break
    }
  }
  return result.map((row,j)=>({...row,id:'R'+(j+1)}))
}

export function checkEvidence(job,answer){
  const inputs=new Map([['O',job.source],...(job.materials||[]).filter(r=>r.kind!=='Crossref · 仅题名').map(r=>[r.id,r.text])])
  const accepted=[]
  const rows=answer.evidence||[]
  for(const {id,quote,claim} of rows){
    const source=inputs.get(id)
    if(!source||!quote?.trim()||!claim?.trim()||quote.length>240||!source.includes(quote)||!answer.text.includes(claim))continue
    if(!accepted.some(r=>r.id===id&&r.quote===quote&&r.claim===claim))accepted.push({id,quote,claim})
  }
  return {evidence:accepted,rejected:rows.length-accepted.length}
}

export const sourceHosts=['doi.org','zh.wikipedia.org','en.wikipedia.org','www.sec.gov','www.investor.gov','developers.google.com','developer.mozilla.org',
  'mathworld.wolfram.com','openstax.org','science.nasa.gov','www.comsol.com']
export function allowedURL(value){
  if(!value||value.includes('\\')||!URL.canParse(value))return false
  const url=new URL(value)
  return url.protocol==='https:'&&sourceHosts.includes(url.hostname)&&!url.username&&!url.password&&!url.port&&!url.search&&!url.hash
}

export function webAddress(value){
  if(typeof value!=='string'||value.length>2048||/[\\\s\p{Cc}]/u.test(value)||!URL.canParse(value))return null
  const url=new URL(value)
  const host=url.hostname
  if(url.protocol!=='https:'||url.username||url.password||url.port||!host.includes('.')||
    host.includes(':')||host.endsWith('.')||/^[\d.]+$/.test(host)||
    /\.(?:local|localhost|lan|home|internal|invalid|test|example|onion|arpa)$/i.test(host))return null
  url.hash=''
  return url
}

export function appendWeb(job,rows,query){
  const urls=new Set(job.materials.map(m=>m.url))
  const sites=new Set()
  const selected=[],extra=[]
  for(const row of rows){
    const url=webAddress(row.url)
    if(!url||urls.has(url.href)||!row.title?.trim()||!row.text?.trim()||row.text.length>1600)continue
    urls.add(url.href)
    const site=url.hostname.replace(/^www\./,'')
    if(sites.has(site)){extra.push(row);continue}
    selected.push(row)
    sites.add(site)
    if(sites.size===3)break
  }
  const additions=[...selected,...extra].slice(0,3)
  if(!additions.length)throw Error('搜索结果与已选材料重复，请修改搜索词或关闭联网。')
  const count=job.attachments.length
  job.materials=[...job.materials.slice(0,count),...additions,...job.materials.slice(count)]
    .map((row,index)=>({...row,id:'R'+(index+1)}))
  job.webSearch={query,count:additions.length}
}
