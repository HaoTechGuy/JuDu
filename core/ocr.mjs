import {readFile} from 'node:fs/promises'
import {join} from 'node:path'
import {availableParallelism} from 'node:os'
import {PNG} from 'pngjs'
import {InferenceSession,Tensor} from 'onnxruntime-node'
import {PaddleOcrService,parseRecognitionDictionary} from 'paddleocr'

const margin=16
const ort={
  Tensor,
  InferenceSession:{
    create:bytes=>InferenceSession.create(bytes,{
      executionProviders:['cpu'],intraOpNumThreads:Math.min(3,availableParallelism()),
      interOpNumThreads:1,logSeverityLevel:3
    })
  }
}

export async function openEngine(folder){
  const load=async name=>{
    const b=await readFile(join(folder,name))
    return b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)
  }
  const [detection,recognition,dictionary]=await Promise.all([
    load('ppocr6_small_det.onnx'),load('ppocr6_small_rec.onnx'),readFile(join(folder,'dic.txt'),'utf8')
  ])
  return PaddleOcrService.createInstance({
    ort,modelPreset:'PP-OCRv6_small',
    detection:{modelBuffer:detection,padding:margin,limitType:'max',maxSideLength:2048,maxSideLimit:2304},
    recognition:{modelBuffer:recognition,charactersDictionary:parseRecognitionDictionary(dictionary)}
  })
}

// 长图分段识别，两侧多留上下文。按文字框中心归属保留完整行。
export function bands(width,height){
  const span=Math.min(1600,Math.max(640,Math.floor(1600000/width)))
  const items=[]
  for(let start=0;start<height;start+=span){
    const end=Math.min(height,start+span)
    items.push({start,end,top:Math.max(0,start-112),bottom:Math.min(height,end+112)})
  }
  return items
}

export async function recognizeImage(engine,png){
  const source=PNG.sync.read(png)
  const {width,height}=source
  if(width>8192||height>8192||width*height>13000000)throw Error('图片过大，请缩小截图区域。')
  const lines=[]
  for(const {top,bottom,start,end} of bands(width,height)){
    let part=source
    if(top!==0||bottom!==height){
      part=new PNG({width,height:bottom-top})
      PNG.bitblt(source,part,0,top,width,bottom-top,0,0)
    }
    const results=await engine.recognize(part)
    for(const {box,text,confidence} of results){
      const center=top+box.y+box.height/2-margin
      if(center<start||center>=end||!text.trim())continue
      lines.push({text:text.trim(),uncertain:confidence<0.87})
    }
  }
  return {text:lines.map(v=>v.text).join('\n'),review:lines.flatMap((v,j)=>v.uncertain?[j+1]:[])}
}
