import test from 'node:test'
import assert from 'node:assert/strict'
import {freshProfile,fieldStats,readProfile,intent,record,preference,personalHints,termEntry,markTerm,usableWord,trimProfile} from '../../web/profile.js'
import {topic,prepare} from '../../web/scene.js'
import {buildPrompt} from '../../core/model.mjs'

function ask(p,field,title){
  return record(p,field,{type:'question',time:Date.now(),title})
}
test('一次要求不形成习惯，常问例子与核对资料按领域分开',()=>{
  const p=freshProfile()
  ask(p,'人工智能','可以举个例子说明吗？')
  assert.equal(preference(p.fields[0]),null)
  ask(p,'人工智能','再用一个例子讲讲。')
  ask(p,'金融','这份报告的出处呢？')
  ask(p,'金融','有没有研究用数据检验这个观点？')
  assert.equal(preference(fieldStats(p,'人工智能')).style,'多举例子')
  assert.equal(preference(fieldStats(p,'金融')).style,'核对证据')
  assert(!JSON.stringify(p).includes('这份报告'))
  assert(!intent('不要再举例。'))
  assert(!intent('能换一种说法吗？'))
})
test('新习惯可以改变讲解方式，手动指定优先于统计',()=>{
  const p=freshProfile()
  const f=fieldStats(p,'PDE')
  for(let j=0;j<6;j++)ask(p,'PDE','请举例说明。')
  for(let j=0;j<6;j++)ask(p,'PDE','给出推导过程。')
  assert.equal(preference(f),null)
  ask(p,'PDE','请用公式推导。')
  assert.equal(f.recent.length,12)
  assert.equal(f.asks,13)
  assert.equal(preference(f).style,'公式推导')
  f.style='简明回答'
  assert.equal(preference(f).style,'简明回答')
})
test('跨主题只带入当前原文有关的术语，掌握状态由用户标注',()=>{
  const p=freshProfile()
  const field='人工智能'
  const t=topic(field)
  const job=prepare(t,'capture','优化器根据梯度更新参数。')
  record(p,field,{type:'term',word:'梯度',time:Date.now()})
  assert.equal(personalHints(p,job),undefined)
  record(p,field,{type:'term',word:'梯度',time:Date.now()})
  markTerm(p,field,'神经网络',true)
  assert.deepEqual(personalHints(p,job),{revisit:['梯度']})
  markTerm(p,field,'梯度',true)
  assert.deepEqual(personalHints(p,job),{known:['梯度']})
  assert.equal(personalHints(p,prepare(topic('科学'),'capture',job.source)),undefined)
  assert.equal(termEntry(p,field,'梯度').hits,2)
})
test('背景、目标和习惯不进入其他领域，画像内容不作为系统指令',()=>{
  const p=freshProfile()
  const f=fieldStats(p,'工业软件')
  f.goal='了解有限元网格的选择'
  f.level='刚入门'
  const job=prepare(topic('工业软件'),'capture','单元阶次会影响计算资源。')
  job.reader=personalHints(p,job)
  const [system,material]=buildPrompt(job)
  assert(material.includes(f.goal))
  assert(material.includes('刚入门'))
  assert(!system.includes(f.goal))
  assert(!material.includes('"since"'))
  assert(!material.includes('"lookups"'))
  assert.equal(personalHints(p,prepare(topic('金融'),'capture','净利润')),undefined)
})
test('英文缩写必须在本次材料中独立出现，不匹配其他词语内部的字母',()=>{
  const p=freshProfile()
  markTerm(p,'计算机','AI',true)
  assert.equal(personalHints(p,prepare(topic('计算机'),'capture','RAID 阵列')),undefined)
  assert.deepEqual(personalHints(p,prepare(topic('计算机'),'capture','AI 模型')),{known:['AI']})
})
test('仅统计不发送画像，暂停后不再写入',()=>{
  const p=freshProfile()
  p.mode='local'
  fieldStats(p,'计算机').style='公式推导'
  ask(p,'计算机','举例说明')
  assert.equal(personalHints(p,prepare(topic('计算机'),'capture','网络协议')),undefined)
  assert.equal(p.fields[0].asks,1)
  p.mode='off'
  const before=JSON.stringify(p)
  assert(!ask(p,'计算机','参数怎样确定'))
  assert.equal(JSON.stringify(p),before)
  assert.deepEqual(readProfile(before),p)
})
test('限制敏感词条、自动记忆容量和提示长度，保留手动标记',()=>{
  assert(!usableWord('https://example.org'))
  assert(!usableWord('123456789'))
  assert(!usableWord('reader@example.org'))
  assert(usableWord('市盈率'))
  const p=freshProfile()
  markTerm(p,'数学','微积分',true)
  for(let j=0;j<318;j++)record(p,'数学',{type:'term',word:'第'+j+'项',time:j})
  trimProfile(p)
  assert.equal(p.terms.filter(item=>!item.known).length,300)
  assert(termEntry(p,'数学','微积分').known)
  assert.equal(termEntry(p,'数学','第0项'),undefined)
  assert.throws(()=>readProfile('{"version":0}'))
})
