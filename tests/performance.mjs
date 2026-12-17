import {performance} from 'node:perf_hooks'
import assert from 'node:assert/strict'
import {run,endpoint} from '../core/model.mjs'
import {topic,questions,prepare,commit,openTerm,byId} from '../web/scene.js'
import {records} from '../web/view.js'
import {exportMarkdown,validate} from '../web/storage.js'

const config={base:process.env.JUDU_TEST_URL||'http://127.0.0.1:18273/v1',model:process.env.JUDU_TEST_MODEL||'qwen-local',schema:true}
assert(endpoint(config.base).local)
const lines=[
  '训练时，优化器根据梯度调整模型参数。',
  '神经网络通过反向传播计算损失函数对参数的梯度。',
  '学习率过大时，梯度下降可能越过最低点。',
  '训练集上的误差下降时，验证集上的误差可能增大。',
  '正则化通过约束模型参数来缓解过拟合。',
  '在分类任务中，交叉熵衡量预测分布与目标分布的差异。',
  '注意力机制根据查询和键的相似度为不同的值分配权重。',
  '卷积神经网络通过卷积核提取图像的局部特征。',
  '在监督学习中，训练数据通常包含输入样本及其对应的标签。',
  '批量大小影响每次梯度估计使用的样本数量。'
]
const t=topic('人工智能','模型训练')
for (const input of lines){
  const job=prepare(t,'capture',input)
  const v=await run({job,config})
  const src=commit(t,job,v)
  for(const word of src.terms)openTerm(t,src,word)
  if(src.suggestions.length){
    const follow=prepare(t,'ask',src.suggestions[0])
    commit(t,follow,await run({job:follow,config}))
  }
  console.log('已解读',src.label,'当前记录数',t.nodes.length)
  if(t.nodes.length>38)break
}
validate(t)
assert(t.nodes.length>33)
const page1=records(t,{view:'history',index:0})
const page2=records(t,{view:'history',index:1})
assert(page1!==page2 && page2.includes('data-id='))
assert(exportMarkdown(t).includes(lines[0]))
const samples=[]
for(let i=0;i<300;i++){
  const start=performance.now()
  records(t,{view:'history',index:0})
  samples.push(performance.now()-start)
}
samples.sort((a,b)=>a-b)
const start=performance.now()
for(let i=0;i<10000;i++)assert.equal(byId(t,t.active).id,t.active)
console.log({records:t.nodes.length,questions:questions(t).length,historyFirstPageP50ms:samples[149],
  historyFirstPageP95ms:samples[284],lookup10000ms:performance.now()-start})
