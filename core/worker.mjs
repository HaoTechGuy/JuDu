import { run } from './model.mjs'
import { text } from 'node:stream/consumers'
import { ZodError } from 'zod'

async function execute() {
  const request=JSON.parse(await text(process.stdin))
  const value=await run(request,progress=>process.stdout.write(JSON.stringify({progress})+'\n'))
  return {value}
}
execute().then(data=>process.stdout.write(JSON.stringify(data))).catch(error=>{
  const message=error instanceof SyntaxError || error instanceof ZodError?'返回的 JSON 不符合阅读格式。请检查模型是否支持 JSON 输出。':error.message
  process.stdout.write(JSON.stringify({error:message}))
  process.exitCode=1
})
