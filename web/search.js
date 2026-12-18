import {byId,draft,sourceOf} from './scene.js'
import {webAddress,allowedURL} from '../core/sources.mjs'

const segmenter=new Intl.Segmenter('zh',{granularity:'word'})
const ignored=new Set('我 你 他 这 那 的 在 了 和 是 有 与 当 里 时候 什么 为什么 怎么 这个 这些 那个 这句话 这里 是否 可以 请 帮 给 解释 一下 一个 用 通过 进行 根据 关于 能 以及 如果 它 会 呢 吗 请问 请用 具体 例子 说明'.split(' '))

export function suggestSearch(text,terms=[]){
  const words=new Set()
  const sample=[...terms,text].join(' ').slice(0,900)
    .replace(/https?:\/\/\S+|\S+@\S+|[a-zA-Z0-9_-]{24,}|\d{7,}/gu,' ')
  for(const {segment,isWordLike} of segmenter.segment(sample)){
    if(!isWordLike||ignored.has(segment)||segment.length<2)continue
    if([...words,segment].join(' ').length>90)break
    words.add(segment)
    if(words.size>=10)break
  }
  return [...words].join(' ')
}

export function webResults(rows){
  return rows.filter(row=>row.site&&row.ticket&&row.title&&row.text&&webAddress(row.url)?.hostname===row.site)
}

export function visitSource(row,call){
  if(row?.site&&row.ticket&&webAddress(row.url)?.hostname===row.site){
    return call('open-source',{text:row.url,name:row.ticket})
  }
  if(!allowedURL(row?.url))throw Error('暂不支持这个来源地址。')
  return call('open-source',{text:row.url})
}

export class SearchControl {
  constructor(){
    this.button=document.querySelector('#web-toggle')
    this.row=document.querySelector('#web-query')
    this.field=document.querySelector('#web-keywords')
    this.options=new WeakMap()
    this.field.addEventListener('input',()=>{
      const state=this.options.get(this.owner)
      if(state)state.manual=this.field.value
    })
    this.field.addEventListener('keydown',event=>{
      if(event.key==='Enter'&&!event.isComposing){
        event.preventDefault()
        this.input.focus()
      }
    })
  }
  configure(settings){
    this.settings=settings
    this.provider=settings.provider==='parallel'?'Parallel':'Exa'
    document.querySelector('#web-help').textContent='仅本次联网。发送时将上方搜索词交给 '+this.provider+'，网页片段交给模型。'
  }
  bindSettings(call){
    const box=document.querySelector('#search-provider')
    const input=document.querySelector('#search-token')
    const clear=document.querySelector('#search-erase')
    function select(settings){
      input.value=''
      clear.checked=false
      input.disabled=false
      const has=box.value==='parallel'?settings.hasParallel:settings.hasExa
      input.placeholder=has?'留空保留已保存的密钥':'可留空试用，有调用次数限制'
      clear.closest('label').hidden=!has
    }
    box.value=this.settings.provider
    select(this.settings)
    box.onchange=()=>select(this.settings)
    clear.onchange=()=>{input.disabled=clear.checked;if(clear.checked)input.value=''}
    return async()=>{
      const result=await call('search-settings',{name:box.value,text:input.value.trim(),flag:clear.checked})
      this.configure(result)
      select(result)
    }
  }
  show(t,mode,busy){
    const capture=mode==='capture'
    this.owner=capture?t:draft(t)
    this.input=document.querySelector(capture?'#source':'#draft')
    const anchor=document.querySelector(capture?'#pick-label':'#ask-skill')
    if(this.button.previousElementSibling!==anchor)anchor.after(this.button)
    if(this.row.previousElementSibling!==this.input)this.input.after(this.row)
    const state=this.options.get(this.owner)
    this.row.hidden=!state||busy
    this.button.disabled=busy
    this.button.setAttribute('aria-pressed',String(!!state))
    this.button.title=state?'本次将搜索网页，点击关闭':'本次联网搜索，发送前可以修改搜索词'
    if(!state||busy)return
    const current=capture?null:byId(t,t.active)
    const src=current&&sourceOf(t,current)
    const terms=current?.word?[current.word]:(src?.terms||[]).slice(0,2).map(item=>item.word)
    this.field.value=state.manual??suggestSearch(this.input.value,terms)
  }
  toggle(t,mode){
    if(this.options.has(this.owner))this.options.delete(this.owner)
    else this.options.set(this.owner,{})
    this.show(t,mode,false)
    this.input.focus()
  }
  reset(t,mode){
    this.options.set(this.owner,{})
    this.show(t,mode,false)
    this.field.focus()
  }
  clear(owner){this.options.delete(owner)}
  request(){
    if(!this.options.has(this.owner))return null
    const query=this.field.value.trim()
    if(!query||query.length>100)throw Error('请填写 100 个字符以内的网页搜索词，或关闭联网。')
    const owner=this.owner
    return {query,complete:()=>this.options.delete(owner)}
  }
}

export function searchFields(){
  return `<section id="search-settings" class="settings-page" hidden aria-label="网页搜索">
    <label for="search-provider">网页搜索服务</label>
    <select id="search-provider"><option value="parallel">Parallel</option><option value="exa">Exa</option></select>
    <p>两家服务都提供有额度限制的免密钥搜索。达到限制后，可以更换服务或填写所选服务的 API Key。切换服务会清空尚未保存的密钥输入。</p>
    <label for="search-token">搜索 API Key（可选）</label>
    <input type="password" id="search-token" maxlength="512" autocomplete="off">
    <label class="inline"><input type="checkbox" id="search-erase">清除所选服务已保存的密钥</label>
    <small>搜索密钥与模型密钥分别加密保存。使用自己的搜索密钥可能计费。</small>
    <p>点击「联网」可在发送前修改搜索词，只对当前输入生效。需要自己挑选网页时，使用「查资料 → 网页」。搜索失败时不会自动换用另一家服务。</p>
    </section>`
}
