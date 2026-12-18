import {getSkill} from '../core/skills.mjs'
import {materials} from '../core/sources.mjs'
export const fields=['自动识别','计算机','人工智能','金融','电磁学','工业软件','科学','PDE','自定义']
export const isQuestion=n=>n?.type==='question'
const cache=new WeakMap()
// 每个主题按写入顺序建立索引，切换主题后旧索引可由运行时自动回收。
function index(t){
  const rows=t.nodes
  let data=cache.get(rows)
  if(!data||data.size>rows.length){
    data={size:0,ids:new Map(),questions:[],numbers:new Map(),captures:[],groups:new Map(),terms:new Map(),children:new Map()}
    cache.set(rows,data)
  }
  for(;data.size<rows.length;data.size++){
    const n=rows[data.size]
    data.ids.set(n.id,n)
    if(isQuestion(n))data.numbers.set(n.id,data.questions.push(n))
    if(n.type==='source'){
      data.captures.push(n)
      data.groups.set(n.id,[])
    }
    if(n.sourceId)data.groups.get(n.sourceId).push(n)
    if(n.type==='term'){
      if(!data.terms.has(n.parent))data.terms.set(n.parent,new Map())
      data.terms.get(n.parent).set(n.word,n)
    }
    if(n.parent){
      if(!data.children.has(n.parent))data.children.set(n.parent,[])
      data.children.get(n.parent).push(n)
    }
  }
  return data
}
export const byId=(t,id)=>index(t).ids.get(id)
export const questions=t=>index(t).questions
export const captures=t=>index(t).captures
export const num=(t,n)=>index(t).numbers.get(n.id)
export const membersOf=(t,id)=>index(t).groups.get(id)
export const childrenOf=(t,id)=>index(t).children.get(id)||[]
export const sourceOf=(t,n)=>n.type==='source'?n:byId(t,n.sourceId)
export const path=(t,id)=>{
  const list=[]
  for(let n=byId(t,id);n;n=byId(t,n.parent))list.unshift(n)
  return list
}
export const related=(t,id)=>{
  const used=new Set(),todo=[id]
  while(todo.length){
    const key=todo.pop()
    if(!key||used.has(key))continue
    const n=byId(t,key)
    if(!n)throw Error('找不到关联的记录。')
    used.add(key)
    todo.push(n.parent,n.ref)
  }
  return t.nodes.filter(n=>used.has(n.id))
}
export const clip=(text,max)=>[...text].length>max?[...text].slice(0,max).join('')+'…':text
export function topic(field='自动识别',name=''){
  return {name,field,id:crypto.randomUUID(),nodes:[{id:'root',label:name||'新主题',title:name||'新主题',type:'topic'}],
    active:null,trail:[],drafts:{},input:'',skillId:'read',attachments:[],archive:false,summary:[],previous:[],updated:null,clock:Date.now()}
}
export function draft(t){return t.drafts[t.active]||={text:'',ref:null,pos:0}}
export function visit(t,id,push=true){
  if(!byId(t,id))throw Error('该条记录不存在。')
  if(push&&t.active&&id!==t.active)t.trail=[...t.trail.slice(-39),t.active]
  t.active=id
  t.clock=Date.now()
}
export function prepare(t,kind,input,ref=null,custom=[]){
  const parent=byId(t,t.active)
  const captured=kind==='ask'?sourceOf(t,parent):null
  const source=captured?captured.original:input
  const field=captured?captured.field:t.field
  const describe=n=>n?{title:n.title,text:n.text,example:n.example,formula:n.formula,key:n.key}:undefined
  const citation=byId(t,ref)
  const memory=questions(t).slice(-90).map(n=>({no:num(t,n),q:clip(n.title,120),answer:clip(n.key,160)}))
  const selected=[]
  for(let n=parent;n&&n.type!=='topic'&&selected.length<5;n=byId(t,n.parent)){
    if(kind!=='ask'||n!==parent)selected.unshift(describe(n))
  }
  const attached=kind==='ask'?(draft(t).attachments??parent.attachments??captured.attachments??[]):(t.attachments||[])
  const skill=getSkill(t.skillId,custom)
  return {kind,field,topic:t.name,source,skill,attachments:attached,
    materials:materials(source,kind==='ask'?input:'',attached),
    previousReadings:captures(t).slice(-12).map(n=>({label:n.label,meaning:n.key})),
    previousSynthesis:t.summary.map(p=>p.text),questions:memory,context:selected,
    ...(kind==='ask'?{question:input,next:questions(t).length+1,parent:describe(parent),citation:describe(citation)}:{})}
}
export function commit(t,job,result,ref){
  const id='n'+t.nodes.length
  const n={...result,id,time:Date.now(),label:clip(result.label,15),skill:job.skill.name,
    materials:job.materials,attachments:job.attachments}
  if(job.webSearch)n.webSearch=job.webSearch
  if(job.reader)n.personalized=true
  if(job.reader?.style==='核对证据')n.openEvidence=true
  if(job.reader?.style==='简明回答')n.compactNotes=true
  if(job.kind==='capture'){
    if(!t.name){
      t.name=n.label
      t.nodes[0].title=t.nodes[0].label=t.name
    }
    Object.assign(n,{type:'source',title:n.label,parent:'root',original:job.source,field:job.field})
    t.input=''
    t.attachments=[]
  }else{
    const parent=byId(t,t.active)
    Object.assign(n,{type:'question',title:job.question,parent:parent.id,sourceId:sourceOf(t,parent).id,ref})
    t.previous=t.summary
    t.summary=result.synthesis
    t.updated=n.id
    delete t.drafts[parent.id]
  }
  t.nodes.push(n)
  visit(t,id)
  return n
}
export function openTerm(t,src,term,article=src) {
  const previous=byId(t,t.active)
  const origin=articleFor(t,article)
  if(sourceOf(t,origin)!==src)throw Error('术语与当前原文不匹配。')
  let n=index(t).terms.get(origin.id)?.get(term.word)
  if(!n){
    const word=term.word
    n={type:'term',id:'n'+t.nodes.length,parent:origin.id,sourceId:src.id,word,label:clip(word,14),title:word,
      english:term.english,text:term.definition,key:term.role,relation:'解释术语',time:Date.now(),
      suggestions:['能用一个例子说明“'+word+'”吗？','这里为什么会用到“'+word+'”？']}
    if(origin.attachments)n.attachments=origin.attachments
    t.nodes.push(n)
  }
  visit(t,n.id,previous?.type!=='term'||previous.parent!==origin.id)
}
export function articleFor(t,n){
  if(n.type!=='term')return n
  return byId(t,n.parent)
}
export function dismissTerm(t){
  const n=byId(t,t.active)
  if(n?.type!=='term')return
  const target=articleFor(t,n)
  if(t.trail.at(-1)===target.id)t.trail.pop()
  visit(t,target.id,false)
}
export function rewind(t,id){
  const item=byId(t,id)
  if(!isQuestion(item))throw Error('请选择需要返回的问题。')
  const next={...t,nodes:structuredClone(t.nodes.slice(0,t.nodes.indexOf(item)+1))}
  next.id=crypto.randomUUID()
  next.name=clip(t.name,24)+' · 第 '+num(t,item)+' 问'
  next.nodes[0].label=next.nodes[0].title=next.name
  next.summary=next.nodes.at(-1).synthesis
  next.previous=questions(next).at(-2)?.synthesis||[]
  next.updated=id
  next.drafts={}
  next.input=''
  delete next.view
  next.trail=[]
  visit(next,id,false)
  return next
}

// 按原文位置标注。空白、符号以及没有被模型选中的内容全部保留。
export function align(text,groups){
  let cursor=0
  const result=[]
  for(const [part,label] of groups){
    // 同时出现整句与其中的短语时，保留能分别标注的短语。
    if(part===text&&groups.some(([phrase])=>phrase!==part&&phrase.trim()&&text.includes(phrase)))continue
    const start=text.indexOf(part,cursor)
    if(start<cursor)continue
    if(start>cursor)result.push([text.slice(cursor,start),''])
    result.push([part,label])
    cursor=start+part.length
  }
  if(cursor<text.length)result.push([text.slice(cursor),''])
  return result
}
