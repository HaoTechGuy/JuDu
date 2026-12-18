import {childrenOf,clip} from './scene.js'

export function questionIdeas(t,node){
  const used=new Set(childrenOf(t,node.id).map(child=>child.title.trim()))
  const choices=[]
  function add(label,text){
    if(!text||used.has(text.trim()))return
    used.add(text.trim())
    choices.push({label,text})
  }
  for(const text of (node.suggestions||[]).slice(0,2))add('接着问',text)
  const term=node.type==='term'
  const subject=term?'“'+clip(node.word,40)+'”':node.type==='source'?'这段原文':'这个回答'
  add('举例理解','能不能用一个具体例子讲清楚'+subject+'，并说明例子中的每一步对应什么？')
  add('追查前提',term?'理解'+subject+'之前需要知道哪些概念？它们在原文中是什么关系？':
    subject+'中的结论需要哪些前提？哪些是原文明确写出的，哪些需要额外假设？')
  add('找反例',term?'请给出一个看起来像'+subject+'、但不符合它定义的例子，解释关键区别。':
    '改变哪个条件后，'+subject+'中的结论可能不再成立？请给一个反例，说明失效的原因。')
  add('核对依据','请把'+subject+'与原文逐条核对，分别列出有原句支持的内容、推断和暂时缺少依据的部分。')
  return choices
}
