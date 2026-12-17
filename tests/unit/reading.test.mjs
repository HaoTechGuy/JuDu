import test from 'node:test'
import assert from 'node:assert/strict'
import {openMode,appendDefinition} from '../../web/reading.js'
import {hydrate,journal} from '../../web/storage.js'
import {topic} from '../../web/scene.js'
import {ease} from '../../web/motion.js'

test('选词给已有草稿追加一行，完整保留问题及原有换行',()=>{
  const text='梯度和方向有什么关系？\n'
  const combined=appendDefinition(text,'梯度')
  assert(combined.startsWith(text+'“梯度”'))
  assert(!combined.includes('\n\n'))
  assert(appendDefinition('','差分').startsWith('“差分”'))
})
test('追加后超过输入上限时立即提示',()=>{
  assert.throws(()=>appendDefinition('梯度','优化器',6),/上限/)
})
test('输入日志保存阅读视图状态，但不会改变其他主题',()=>{
  const record=topic('电磁学')
  const state={t:record,version:2,revision:crypto.randomUUID(),library:[]}
  const snapshot=structuredClone(state)
  record.input='介质对电场有什么影响？'
  record.view={mode:'capture',spots:[],folded:true,inputCursor:3}
  const delta=journal(state,state.revision)
  const result=hydrate(snapshot,delta)
  assert.equal(result.t.view.inputCursor,3)
  assert(result.t.view.folded)
  assert.equal(openMode(result.t),'capture')
  assert(!topic().view)
})
test('动画进度不超出边界，反向中点保持对称',()=>{
  assert.equal(ease(0),0)
  assert.equal(ease(1),1)
  assert.equal(ease(.5),.5)
  for(let i=1;i<=120;i++)assert(ease(i/120)>ease((i-1)/120))
})
