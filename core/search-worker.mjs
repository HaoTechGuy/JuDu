import {text} from 'node:stream/consumers'
import {searchWeb} from './web-search.mjs'

async function execute(){
  const {query,provider,token}=JSON.parse(await text(process.stdin))
  const value=await searchWeb(query,provider,token)
  process.stdout.write(JSON.stringify({value}))
}

execute().catch(error=>{
  const message=error.message
  const reason=/^(Exa |Parallel |没有找到可用|请填写)/.test(message)?message:
    /timeout|timed out/i.test(message)?'网页搜索超时，请稍后重试。':'无法完成网页搜索，请检查网络后重试。'
  process.stdout.write(JSON.stringify({error:reason}))
  process.exitCode=1
})
