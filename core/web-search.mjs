import {Client,StreamableHTTPClientTransport} from '@modelcontextprotocol/client'
import {webAddress} from './sources.mjs'

const objective='优先返回与搜索词直接相关的原始文献、官网、标准和权威媒体。优先选择来自不同网站且有明确时间和出处的内容。'

// Exa 在每份文本摘录开头标注出处。
function exaPages(content){
  const rows=[]
  for(const item of content){
    if(item.type!=='text')continue
    const blocks=item.text.replaceAll('\r\n','\n').split(/\n\n---\n\n(?=Title: )/)
    for(const block of blocks){
      const fields=/^Title: ([^\n]+)\nURL: (\S+)\nPublished: ([^\n]*)\nAuthor:[^\n]*\n(?:Highlights|Text):\s*([\s\S]*)$/.exec(block.trim())
      if(!fields)continue
      const [,name,address,published,body]=fields
      rows.push({url:address,title:name,publish_date:published,excerpts:[body]})
    }
  }
  return rows
}

function excerpts(rows){
  const pages=new Map()
  for(const row of rows){
    const url=webAddress(row.url)
    const title=row.title?.trim().slice(0,200)
    const text=row.excerpts?.join('\n…\n').trim().slice(0,1300).trim()
    if(!url||!title||!text||pages.has(url.href))continue
    const date=/^\d{4}-\d{2}-\d{2}/.test(row.publish_date)?row.publish_date.slice(0,10):''
    pages.set(url.href,{title,text,date,url:url.href,site:url.hostname})
    if(pages.size===5)break
  }
  return [...pages.values()]
}

export async function searchWeb(input,provider,token){
  const query=input.trim()
  if(!query||query.length>100)throw Error('请填写 100 个字符以内的搜索词。')
  if(!['parallel','exa'].includes(provider))throw Error('网页搜索服务无效。')
  const exa=provider==='exa'
  const endpoint=new URL(exa?'https://mcp.exa.ai/mcp?tools=web_search_exa':'https://mcp.parallel.ai/mcp')
  const service=exa?'Exa':'Parallel'
  const quota=()=>Error(service+' 搜索额度已达限制。请稍后再试，或在「设置 → 网页搜索」中配置密钥或更换服务。')
  const client=new Client({name:'JuDu',version:'1.9.0'})
  const timeout=AbortSignal.timeout(20000)
  const transport=new StreamableHTTPClientTransport(endpoint,{
    fetch:async(url,init)=>{
      if(new URL(url).origin!==endpoint.origin)throw Error('网页搜索地址无效。')
      const signal=init.signal?AbortSignal.any([timeout,init.signal]):timeout
      const headers=new Headers(init.headers)
      if(token)headers.set('x-api-key',token)
      const response=await fetch(url,{...init,headers,signal,credentials:'omit',redirect:'error'})
      if(response.status===429||response.status===402)throw quota()
      if(response.status===401||response.status===403)throw Error(service+' 未授权，请检查网页搜索密钥。')
      return response
    }
  })
  try{
    await client.connect(transport)
    const tool=exa?{name:'web_search_exa',arguments:{query,objective,numResults:5}}:
      {name:'web_search',arguments:{objective,search_queries:[query]}}
    const result=await client.callTool(tool,{signal:timeout})
    if(result.isError){
      if(/rate limit|quota|too many requests|usage limit|free limit|credits/i.test(result.content[0]?.text||''))throw quota()
      throw Error(service+' 未完成搜索，请更换搜索词或检查搜索密钥。')
    }
    const pages=excerpts(exa?exaPages(result.content):result.structuredContent.results)
    if(!pages.length)throw Error('没有找到可用的网页摘录，请更换搜索词。')
    return pages
  }finally{await client.close()}
}
