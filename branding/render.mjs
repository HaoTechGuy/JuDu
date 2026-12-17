import { mkdir,readFile,writeFile } from 'node:fs/promises'
import { Resvg } from '@resvg/resvg-js'
import { PNG } from 'pngjs'
import { imagesToIco } from 'png-to-ico'
import assert from 'node:assert/strict'

const full=await readFile('web/judu.svg')
const compact=await readFile('branding/compact.svg')
const shadow=await readFile('branding/backdrop.svg')
const widths=[16,20,24,28,32,40,48,56,60,64,72,80,84,96,112,128,256]
const render=(src,size)=>new Resvg(src,{fitTo:{mode:'width',value:size},shapeRendering:2,font:{loadSystemFonts:false}}).render().asPng()
const art='obj/package/brand'
await mkdir(art,{recursive:true})
const frames=widths.map(size=>{
  const png=PNG.sync.read(render(size<=24?compact:full,size))
  assert.equal(png.width,size)
  assert.equal(png.height,size)
  const alpha=png.data.filter((_,i)=>i%4===3)
  assert(alpha[0]===0 && alpha.at(-1)===0)
  assert(alpha.some(value=>value>0 && value<255))
  assert(alpha.filter(value=>value===255).length>size*size*.69)
  return png
})
await writeFile('obj/reader.ico',imagesToIco(frames))
await writeFile(art+'/judu.png',render(full,512))
await writeFile(art+'/backdrop.png',render(shadow,640))
await writeFile('obj/brand.png',render(full,1024))
await writeFile('obj/brand-preview.png',render(full,160))
console.log('Windows 图标尺寸',widths.join(', '))
