import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {appendReading} from '../../web/picture.js'
import {visionContent} from '../../core/model.mjs'

test('截图文字接到已有草稿末尾，保留段间换行',()=>{
  const existing='请根据下面的内容解释：\n'
  assert.equal(appendReading(existing,'  优化器根据梯度调整参数。\n',2000),existing+'优化器根据梯度调整参数。')
  assert.equal(appendReading('上一段','下一段',6000),'上一段\n下一段')
  assert.equal(appendReading('','新原文',6000),'新原文')
})
test('截图确认时检查空文字、追问和原文容量',()=>{
  assert.throws(()=>appendReading('草稿','   ',2000),/识别结果/)
  assert.throws(()=>appendReading('草稿','字'.repeat(1998),2000),/2000/)
  assert.throws(()=>appendReading('','字'.repeat(6001),6000),/6000/)
})
test('Pi 的读图消息只包含当前图片和要求',()=>{
  const png=readFileSync(new URL('../../docs/assets/reading.png',import.meta.url)).toString('base64')
  const parts=visionContent(png,'  请说明图中的引用关系。  ')
  assert.equal(parts.length,2)
  assert.deepEqual(parts[0],{type:'text',text:'请说明图中的引用关系。'})
  assert.deepEqual(parts[1],{type:'image',mimeType:'image/png',data:png})
  assert(visionContent(png)[0].text.includes('单位'))
})
test('拒绝缺失的图片和超过输入上限的读图要求',()=>{
  assert.throws(()=>visionContent(''))
  const png=readFileSync(new URL('../../docs/assets/reading.png',import.meta.url)).toString('base64')
  assert.throws(()=>visionContent(png,'问'.repeat(401)))
})
