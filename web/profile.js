import {presets} from '../core/skills.mjs'
import {sourceOf} from './scene.js'

export const styles=['自动学习','多举例子','讲清原理','公式推导','核对证据','简明回答','联系实际']
export const levels=['未指定','刚入门','有基础','熟悉']
const skillStyle=new Map([['numbers',3],['derive',3],['reports',4],['paper',4],['evidence',4],['explain',1]])
const cues=[
  [4,/出处|数据来源|证据|文献|引用来源|研究支持|有.{0,8}数据.{0,4}(支持|验证|检验)/u],
  [3,/推导|求导|验算|代入|计算过程|怎么计算|列出公式|怎么算/u],
  [1,/举.{0,5}(例|案例)|打个比方|用.{0,8}(例子|比喻)|类比|算例/u],
  [5,/简短|简明|简单说|简洁|只说结论|一句话|说重点/u],
  [6,/实际应用|实际工作|应用场景|如何应用|怎么用在|实践中/u],
  [2,/为什么|原因是什么|原理是什么|背后的原理|怎么理解|通俗解释/u]
]

export function freshProfile(now=Date.now()){
  return {version:1,mode:'personal',since:now,imported:false,fields:[],terms:[]}
}
export function readProfile(text){
  if(!text)return freshProfile()
  const p=JSON.parse(text)
  if(p.version!==1||!['personal','local','off'].includes(p.mode)||!Array.isArray(p.fields)||!Array.isArray(p.terms)||
     !Number.isFinite(p.since)||p.fields.some(f=>!styles.includes(f.style)||!levels.includes(f.level)||!Array.isArray(f.recent)))
    throw Error('阅读画像格式无法识别，请检查本机资料。')
  return p
}
export function fieldStats(p,field){
  let f=p.fields.find(entry=>entry.field===field)
  if(!f){
    f={field,reads:0,asks:0,lookups:0,last:0,skills:[],recent:[],level:levels[0],style:styles[0],goal:''}
    p.fields.push(f)
  }
  return f
}

// 仅保存意图类别。否定要求和含义不明确的问句不用于推断习惯。
export function intent(question){
  if(/不要|不想|无需|不用|别再|不需要|不必/u.test(question))return 0
  return cues.find(([,pattern])=>pattern.test(question))?.[0]||0
}
export function preference(f){
  if(!f)return null
  if(f.style!==styles[0])return {style:f.style,explicit:true}
  const scores=new Map()
  for(const id of f.recent)if(id)scores.set(id,(scores.get(id)||0)+1)
  const [first,second]=[...scores].sort((a,b)=>b[1]-a[1])
  if(!first||first[1]<2||first[1]===second?.[1])return null
  return {style:styles[first[0]],count:first[1],total:f.recent.length}
}
export function usableWord(word){
  return typeof word==='string'&&word.length<=36&&/\p{L}/u.test(word)&&
    !/[\r\n@:/\\]|\d{7}|[A-Za-z0-9_-]{26}|\b(?:sk|pk)-/iu.test(word)
}
export function termEntry(p,field,word){
  return p.terms.find(v=>v.field===field&&v.word===word)
}
function upsertTerm(p,field,word,time){
  const present=termEntry(p,field,word)
  if(present)return present
  const item={field,word,hits:0,last:time,known:false}
  p.terms.push(item)
  return item
}
export function markTerm(p,field,word,known){
  if(!usableWord(word))throw Error('该内容不适合记录为术语。')
  const entry=upsertTerm(p,field,word,Date.now())
  entry.known=known
  entry.last=Date.now()
  fieldStats(p,field)
}
export function record(p,field,node,priorIntent){
  if(p.mode==='off'||!field||!['source','question','term'].includes(node.type))return false
  if(node.type==='term'&&!usableWord(node.word))return false
  const f=fieldStats(p,field)
  f.last=Math.max(f.last,node.time)
  if(node.type==='term'){
    const item=upsertTerm(p,field,node.word,node.time)
    item.hits++
    item.last=Math.max(item.last,node.time)
    f.lookups++
    return true
  }
  if(node.type==='source')f.reads++
  else f.asks++
  const skill=presets.find(v=>v.name===node.skill)
  if(skill){
    const used=f.skills.find(v=>v.name===skill.name)
    if(used)used.count++
    else f.skills.push({name:skill.name,count:1})
  }
  const signal=node.type==='question'?(priorIntent??intent(node.title)):skillStyle.get(skill?.id)
  if(node.type==='question'||signal){
    f.recent.push(signal||0)
    f.recent=f.recent.slice(-12)
  }
  return true
}

export function trimProfile(p){
  // 已标记掌握的词始终保留，自动记录的词按最近查看时间保留。
  const known=p.terms.filter(v=>v.known)
  const recent=p.terms.filter(v=>!v.known).sort((a,b)=>b.last-a.last)
  p.terms=[...known,...recent.slice(0,300)]
}

// 首次主动纳入旧主题时按事件时间归并，返回旧进度生成的副本共用原事件。
export async function includeHistory(p,active,library,open){
  if(p.imported||p.mode==='off')throw Error('请检查画像开关和历史导入状态。')
  const history=freshProfile(p.since)
  const events=new Map()
  function collect(t){
    for(const n of t.nodes){
      if(n.type==='topic'||!Number.isFinite(n.time)||n.time>=p.since)continue
      const key=n.time+'|'+n.type+'|'+n.id
      if(events.has(key))continue
      const field=sourceOf(t,n).field
      events.set(key,{field,type:n.type,time:n.time,skill:n.skill,word:n.word,
        signal:n.type==='question'?intent(n.title):0})
    }
  }
  collect(active)
  for(const row of library)if(!row.removed)collect(await open(row))
  for(const item of [...events.values()].sort((a,b)=>a.time-b.time)){
    record(history,item.field,item,item.signal)
  }
  for(const old of history.fields){
    const f=fieldStats(p,old.field)
    f.reads+=old.reads;f.asks+=old.asks;f.lookups+=old.lookups
    f.last=Math.max(old.last,f.last)
    f.recent=[...old.recent,...f.recent].slice(-12)
    for(const skill of old.skills){
      const now=f.skills.find(v=>v.name===skill.name)
      if(now)now.count+=skill.count
      else f.skills.push(skill)
    }
  }
  for(const old of history.terms){
    const term=upsertTerm(p,old.field,old.word,old.last)
    term.hits+=old.hits
    term.last=Math.max(term.last,old.last)
  }
  p.imported=true
  trimProfile(p)
  return events.size
}

export function personalHints(p,job){
  if(p.mode!=='personal')return
  const f=p.fields.find(v=>v.field===job.field)
  if(!f)return
  const hints={}
  const preferred=preference(f)
  const demand=job.question&&intent(job.question)
  const overrides=job.question&&(/不要|不想|无需|不用|别再|不需要|不必/u.test(job.question)||demand&&styles[demand]!==preferred?.style)
  if(preferred&&!overrides)hints.style=preferred.style
  if(f.level!==levels[0])hints.level=f.level
  if(f.goal.trim())hints.goal=f.goal.trim().slice(0,160)
  const text=[job.source,job.question||'']
  const matches=p.terms.filter(v=>v.field===job.field&&(v.known||v.hits>=2)&&text.some(s=>containsTerm(s,v.word)))
    .sort((a,b)=>b.last-a.last).slice(0,6)
  const known=matches.filter(v=>v.known).map(v=>v.word)
  const revisit=matches.filter(v=>!v.known).map(v=>v.word)
  if(known.length)hints.known=known
  if(revisit.length)hints.revisit=revisit
  if(Object.keys(hints).length)return hints
}

function containsTerm(text,word){
  const latin=c=>/[a-z0-9_]/i.test(c||'')
  for(let pos=text.indexOf(word);pos!==-1;pos=text.indexOf(word,pos+1)){
    if(latin(word[0])&&latin(text[pos-1]))continue
    if(latin(word.at(-1))&&latin(text[pos+word.length]))continue
    return true
  }
  return false
}
