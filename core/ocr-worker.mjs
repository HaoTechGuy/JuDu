import {buffer} from 'node:stream/consumers'
import {openEngine,recognizeImage} from './ocr.mjs'

async function main(){
  const image=await buffer(process.stdin)
  const engine=await openEngine(process.cwd())
  try{
    const value=await recognizeImage(engine,image)
    process.stdout.write(JSON.stringify({value})+'\n')
  }finally{
    await engine.destroy()
  }
}
main()
