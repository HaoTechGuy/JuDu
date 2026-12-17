import {test} from 'node:test'
import assert from 'node:assert/strict'
import {endpoint,decode,buildPrompt} from '../../core/model.mjs'
import {align,topic,byId,path,related,questions,clip,prepare,draft} from '../../web/scene.js'
import {hydrate,validate,exportMarkdown,journal} from '../../web/storage.js'
import {esc} from '../../web/view.js'

test('精确识别 PJLab 官方地址，拒绝密钥管理页面',()=>{
  assert(endpoint('https://token.pjlab.org.cn/v1/chat/completions').lab)
  assert(!endpoint('https://token.pjlab.org.cn.example.org/v1').lab)
  assert(!endpoint('https://token.pjlab.org.cn:8443/v1').lab)
  assert.throws(()=>endpoint('https://token.pjlab.org.cn/portal/user/keys'))
})
test('远程接口要求 HTTPS，URL 不能携带认证数据',()=>{
  for(const value of ['file:///windows','http://example.org','https://api.example.org?key=test','https://user@api.example.org/v1','https://example.org#fragment']){
    assert.throws(()=>endpoint(value))
  }
  assert(endpoint('http://127.0.0.1:18273/v1').local)
  assert(endpoint('http://[::1]:8888/v1').local)
})
test('不同服务不共用环境变量身份',()=>{
  assert(endpoint('https://api.deepseek.com/').deepseek)
  assert(!endpoint('https://token.pjlab.org.cn/v1').deepseek)
  assert(!endpoint('https://api.deepseek.com/v1').lab)
})
test('空白输出和无效格式就地终止',()=>{
  for(const text of ['','   ','[]','<html>','null','{}'])assert.throws(()=>decode('capture',text,{source:'文本'}))
})
test('句子标注不改变原始字符，包括重复词、换行和公式',()=>{
  const text='波遇到边界，波会怎样？\r\n∂u/∂t = α∇²u'
  const parts=align(text,[['波','什么'],['波','什么'],['∂u/∂t','变化率']])
  assert.equal(parts.map(([w])=>w).join(''),text)
  assert.equal(parts.filter(([,label])=>label==='什么').length,2)
})
test('标题按 Unicode 字符裁切',()=>{
  assert.equal(clip('𝛼的大小',2),'𝛼的…')
})
test('模型输出及主题标题经过 HTML 编码',()=>{
  const text='a<b>c & "x"'
  assert.equal(esc(text),'a&lt;b&gt;c &amp; &quot;x&quot;')
  assert(!exportMarkdown(topic('科学','<img src=x>')).includes('<img src=x>'))
})
test('新主题之间无共享状态',()=>{
  const a=topic('科学'),b=topic('计算机')
  a.input='光在介质中的传播'
  assert.notEqual(a.id,b.id)
  assert(!JSON.stringify(prepare(b,'capture','计算机中的端口')).includes(a.input))
  assert.equal(questions(b).length,0)
  assert.equal(draft(a).text,'')
})
test('输入日志仅能恢复到匹配的主题和版本',()=>{
  const t=topic('PDE')
  const state={version:2,revision:crypto.randomUUID(),t,library:[]}
  const saved=structuredClone(state)
  t.input='热传导方程'
  const current=journal(state,state.revision)
  assert.equal(hydrate(structuredClone(saved),current).t.input,t.input)
  assert.equal(hydrate(structuredClone(saved),{...current,revision:'older'}).t.input,'')
  assert.equal(hydrate({...saved,t:topic()},current).t.input,'')
})
test('损坏的引用不能进入索引',()=>{
  const t=topic()
  t.nodes[0].parent='root'
  assert.throws(()=>validate(t))
  assert.throws(()=>hydrate({version:250},null))
})
test('空主题的索引、关系和路径一致',()=>{
  const t=topic()
  assert.deepEqual(path(t,'root'),[byId(t,'root')])
  assert.deepEqual(related(t,'root'),t.nodes)
  assert.equal(byId(t,'n1'),undefined)
})
test('专用领域的提示词与待读内容相互隔离',()=>{
  const input='求解 Δu=0 的边值问题'
  const [system,material]=buildPrompt(prepare(topic('PDE'),'capture',input))
  assert(system.includes('边界条件'))
  assert(!system.includes(input))
  assert(material.includes(input))
})
