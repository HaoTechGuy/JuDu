import {topic,questions,captures,byId} from './scene.js'

export function validate(t){
  if(!t || !Array.isArray(t.nodes) || t.nodes[0]?.id!=='root' || t.nodes[0].parent ||
     t.nodes[0].type!=='topic'||typeof t.id!=='string')throw Error('主题数据不完整。')
  if(t.view&&(!Array.isArray(t.view.spots)||!['read','capture'].includes(t.view.mode)))throw Error('无法读取阅读位置。')
  const seen=new Set()
  for(const n of t.nodes){
    if(!/^(root|n\d+)$/.test(n.id)||seen.has(n.id)||n.id!=='root'&&!seen.has(n.parent)||
      n.ref&&!seen.has(n.ref)||n.sourceId&&!seen.has(n.sourceId))throw Error('主题中存在无效的引用。')
    seen.add(n.id)
  }
  if(t.active&&!seen.has(t.active))throw Error('找不到上次的阅读位置。')
  if(t.trail.some(key=>!seen.has(key)))throw Error('记录中的上次访问路径不完整。')
  const count=questions(t).length
  if(t.summary.some(p=>p.refs.some(r=>!Number.isInteger(r)||r<1||r>count)))throw Error('综合答案引用了不存在的问答。')
  return t
}

export function journal({t,labels,pin,customField},revision){
  const {id,active,clock,drafts,field,input,trail,view,skillId,attachments}=t
  return {revision,labels,pin,customField,t:{id,active,clock,drafts,field,input,trail,view,skillId,attachments}}
}

export function hydrate(state,input){
  if(state.version!==2)throw Error('本地历史版本不受支持。')
  if(input?.revision===state.revision && input.t.id===state.t.id){
    Object.assign(state.t,input.t)
    for(const key of ['labels','pin','customField'])state[key]=input[key]
  }
  validate(state.t)
  return state
}

export class Library {
  constructor(call,read){
    this.call=call
    this.read=read
    this.queue=Promise.resolve()
    this.version=''
    this.lastInput=''
  }
  async archive(t){
    const file=await this.call('archive',{text:JSON.stringify(t)})
    return {file,id:t.id,name:t.name,field:t.field,count:questions(t).length,
      captures:captures(t).length,clock:t.clock,star:!!t.star}
  }
  async open(row) {
    const t=validate(JSON.parse(await this.call('fetch-topic',{text:row.file})))
    if(t.id!==row.id)throw Error('主题与目录记录不匹配。')
    t.star=row.star
    return t
  }
  async load(info){
    if(info.workspace){
      const state=hydrate(JSON.parse(info.workspace),null)
      this.loadingInput=true
      const saved=await this.call('input-state')
      if(saved)hydrate(state,JSON.parse(saved))
      this.loadingInput=false
      this.version=state.revision
      this.content=state.t.nodes
      this.length=this.content.length
      this.lastInput=JSON.stringify(journal(state,this.version))
      return state
    }
    if(!info.state)return {t:topic(),library:[],labels:true,pin:true,customField:''}
    const state=JSON.parse(info.state)
    if(state.version!==1)throw Error('旧版记录的格式无法识别。')
    validate(state.t)
    const library=[]
    for(const item of state.library)library.push(await this.archive(validate(item)))
    return {...state,library}
  }
  save(force=false){
    const op=async()=>{
      const state=this.read()
      const t=state.t
      if(!force&&this.content===t.nodes&&this.length===t.nodes.length){
        const text=JSON.stringify(journal(state,this.version))
        if(text!==this.lastInput){
          await this.call('journal',{text})
          this.lastInput=text
        }
        return
      }
      const revision=crypto.randomUUID()
      const text=JSON.stringify({...state,version:2,revision})
      const input=JSON.stringify(journal(state,revision))
      const count=t.nodes.length
      await this.call('save',{text,flag:force})
      this.version=revision
      this.content=t.nodes
      this.length=count
      this.lastInput=input
    }
    this.queue=this.queue.then(op,op)
    return this.queue
  }
}

// 用缩进的代码块保存用户原文和模型回答，防止 Markdown 阅读器加载外部资源。
export function exportMarkdown(t){
  const literal=s=>String(s).split(/\r?\n/).map(line=>'    '+line).join('\n')
  const title=t.name.replace(/[\r\n]/g,' ').replace(/[\\`*_{}[\]()#+.!<>~|-]/g,'\\$&')
  const out=['# '+title,literal(t.field+' · '+captures(t).length+' 次拾取 · '+questions(t).length+' 次追问')]
  if(t.summary.length)out.push('## 综合答案',...t.summary.map(v=>literal(v.text)))
  const numbers=new Map(questions(t).map((q,i)=>[q.id,i+1]))
  let index=0
  for(const item of t.nodes.slice(1)){
    const parent=byId(t,item.parent)
    if(item.type==='source')out.push('## 第 '+(++index)+' 次拾取',literal(item.original),'### 整段意思')
    else if(item.type==='term'){
      out.push('### 术语',literal(item.word))
      if(numbers.has(parent.id))out.push('来自第 '+numbers.get(parent.id)+' 问。')
    }
    else{
      out.push('### 第 '+numbers.get(item.id)+' 问',literal(item.title))
      out.push(literal('接着'+(numbers.has(parent.id)?'第 '+numbers.get(parent.id)+' 问':parent.title)+
        (item.ref?'，引用第 '+numbers.get(item.ref)+' 问':'')+'。'))
    }
    if(item.skill)out.push(literal('Skill · '+item.skill))
    out.push(literal(item.text))
    if(item.example)out.push('### 举个例子',literal(item.example))
    if(item.formula)out.push(literal(item.formula))
    if(item.key!==item.text)out.push(literal(item.key))
    if(item.terms?.length)out.push('### 术语解释',...item.terms.map(v=>literal(v.word+'　'+v.definition+' '+v.role)))
    if(item.background?.length)out.push('### 补充知识',...item.background.map(v=>literal(v.title+'　'+v.text)))
    if(item.materials?.length||item.evidence?.length){
      out.push('### 事实来源',literal('O · 本次拾取的原文。摘录已匹配文字，结论仍需核对。'))
      if(item.webSearch)out.push(literal('网页搜索词 · '+item.webSearch.query))
      for(const r of item.materials||[])out.push(literal([r.id+' · '+r.kind+' · '+r.title,r.site,r.date,r.retrieved?'检索于 '+r.retrieved:'',r.url,r.text].filter(Boolean).join('\n')))
      for(const e of item.evidence||[])out.push(literal('['+e.id+'] '+e.claim+'\n摘录　'+e.quote))
    }
  }
  return out.join('\n\n')+'\n'
}
