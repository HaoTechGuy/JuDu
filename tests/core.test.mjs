import test from 'node:test'
import assert from 'node:assert/strict'
import {run,endpoint} from '../core/model.mjs'
import {topic,prepare,commit,openTerm,rewind,align,questions,related,byId} from '../web/scene.js'
const config={base:process.env.JUDU_TEST_URL||'http://127.0.0.1:18273/v1',model:process.env.JUDU_TEST_MODEL||'qwen-local',schema:true,env:false}

test('本机模型与密钥地址隔离',()=>{
  assert.equal(endpoint('https://api.deepseek.com/v1/chat/completions').deepseek,true)
  assert.equal(endpoint('https://api.deepseek.com.example.com/v1').deepseek,false)
  assert.equal(endpoint('https://token.pjlab.org.cn/v1/chat/completions').lab,true)
  assert.equal(endpoint('https://token.pjlab.org.cn.example.net/v1').lab,false)
  assert.throws(()=>endpoint('https://token.pjlab.org.cn/portal/user/keys'))
  assert.throws(()=>endpoint('http://example.com/'))
  assert.equal(endpoint(config.base).local,true)
})

test('使用本机模型解读，引用，保存两次回答并恢复先前进度',async()=>{
  const t=topic('人工智能')
  const request=async(kind,input,ref)=>{
    const job=prepare(t,kind,input,ref)
    const data=await run({job,config})
    console.log(kind,data)
    return commit(t,job,data,ref)
  }
  const src=await request('capture','训练时，优化器根据梯度调整模型参数。')
  assert.equal(align(src.original,src.groups).map(pair=>pair[0]).join(''),src.original)
  assert(src.terms.length)
  openTerm(t,src,src.terms[0])
  const first=await request('ask','为什么要调整模型参数？')
  const second=await request('ask','请用一个简单的数字例子来说明。',first.id)
  assert(related(t,second.id).includes(first))
  assert.equal(questions(t).length,2)
  assert.equal(byId(t,first.id).text,first.text)
  assert.equal(t.previous,first.synthesis)
  assert.equal(t.summary,second.synthesis)
  const restored=rewind(t,first.id)
  assert.equal(questions(restored).length,1)
  assert.equal(restored.active,first.id)
  assert.notEqual(restored.id,t.id)
  assert.equal(questions(t).length,2)
})
