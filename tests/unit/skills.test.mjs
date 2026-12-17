import test from 'node:test'
import assert from 'node:assert/strict'
import {prepare,topic,fields,align} from '../../web/scene.js'
import {buildPrompt} from '../../core/model.mjs'
import {customSkill,getSkill,presets} from '../../core/skills.mjs'
import {materials,allowedURL,checkEvidence} from '../../core/sources.mjs'
import {journal,hydrate} from '../../web/storage.js'

test('金融领域与阅读方式独立，同一主题可以切换阅读方式',()=>{
  assert(fields.includes('金融'))
  const t=topic('金融')
  const text='财报披露了经营现金流和净利润。'
  assert.equal(new Set(presets.map(x=>x.id)).size,presets.length)
  for(const item of presets){
    t.skillId=item.id
    const job=prepare(t,'capture',text)
    const [system,content]=buildPrompt(job)
    assert(system.includes('现金流'))
    assert(content.includes(item.instruction))
    assert(!system.includes(text))
    assert.equal(job.field,'金融')
    assert(job.materials.some(s=>s.title.includes('SEC')))
  }
})

test('自定义阅读要求只进入选中该 Skill 的请求',()=>{
  const t=topic('金融')
  const custom=customSkill('user-'+crypto.randomUUID(),'报告阅读','列出每种金额的计价单位。')
  t.skillId=custom.id
  const [system,material]=buildPrompt(prepare(t,'capture','净利润',null,[custom]))
  assert(!system.includes(custom.instruction))
  assert(material.includes(custom.instruction))
  assert(!buildPrompt(prepare(topic(),'capture','净利润',null,[custom])).join('').includes(custom.instruction))
  assert.throws(()=>getSkill(custom.id))
  assert.throws(()=>customSkill(custom.id,'','要求'))
  assert.throws(()=>customSkill(custom.id,'名称','字'.repeat(4001)))
})

test('对照资料正文和回答原句，拒绝越界编号与无法复现的摘录',()=>{
  const refs=materials('市盈率','')
  const {id,text}=refs[0]
  const job={source:'市盈率',materials:refs}
  const claim='市盈率',quote=text
  const evidence=[{id,quote,claim},{id:'R9',quote,claim},{id,quote:'预测股价',claim},{id,quote,claim:'股价预测'}]
  const result=checkEvidence(job,{text,evidence})
  assert.deepEqual(result.evidence,[{id,quote,claim}])
  assert.equal(result.rejected,3)
  assert.equal(checkEvidence(job,{text}).evidence.length,0)
})

test('原文、附加资料和内置资料各有来源，未匹配时不得生成链接',()=>{
  const t=topic('金融')
  const paper={kind:'手动摘录',title:'市盈率',text:'市盈率是股价与每股收益的比值。'}
  t.attachments=[paper]
  const job=prepare(t,'capture','请解释市盈率的含义。')
  assert.equal(job.materials[0].text,paper.text)
  assert.equal(job.materials[1].id,'R2')
  assert(allowedURL(job.materials[1].url))
  const [,content]=buildPrompt(job)
  assert.equal(content.split(paper.text).length,2)
  assert(content.includes('sameTextAs'))
  assert.deepEqual(materials('阅读领域',''),[])
  assert.throws(()=>materials('','',[paper,paper,paper,paper]))
  assert.throws(()=>materials('','',[{...paper,text:''}]))
})

test('资料打开仅允许指定的 HTTPS 来源',()=>{
  for(const url of ['javascript:alert(1)','file:///c:/','http://doi.org/','https://doi.org.invalid/','https://abc@doi.org/','https://doi.org:3000/']){
    assert(!allowedURL(url))
  }
  assert(allowedURL('https://www.investor.gov/introduction-investing/investing-basics/glossary/price-earnings-pe-ratio'))
})

test('主题记录恢复领域、Skill 和资料，独立新主题保持默认设置',()=>{
  const t=topic('金融')
  const state={version:2,t,revision:crypto.randomUUID(),library:[]}
  const original=structuredClone(state)
  t.skillId='numbers'
  t.attachments=materials('复利','')
  const restored=hydrate(original,journal(state,state.revision)).t
  assert.equal(restored.skillId,'numbers')
  assert.equal(restored.attachments[0].text,t.attachments[0].text)
  assert.equal(topic().attachments.length,0)
  assert.equal(getSkill().id,'read')
})

test('原文整句与内部短语同时出现时，保留短语和全部标点',()=>{
  const text='训练时，优化器根据梯度调整模型参数。'
  const groups=[[text,'谁'],['优化器','什么'],['根据梯度','为什么'],['调整模型参数','做什么']]
  const spans=align(text,groups)
  assert.equal(spans.map(([text])=>text).join(''),text)
  assert.equal(spans.filter(([,hint])=>hint).length,3)
})
