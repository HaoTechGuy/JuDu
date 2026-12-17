export const presets=[
  {id:'read',name:'通俗解读',icon:'book-open-text',hint:'句子结构、关键术语和背景知识',
    instruction:'从读者最容易卡住的词开始，讲清词语间的关系。用一个熟悉的例子解释原意，保留原句的限制条件。'},
  {id:'reports',name:'财报精读',icon:'chart-no-axes-combined',hint:'核对期间、币种、利润和现金流',
    instruction:'阅读报表时，核对主体、期间、币种、单位和指标口径。区分收入、净利润和经营现金流，说明合并范围及调整口径是否可比。区分披露事实、管理层解释与分析推断。若只有指标定义，解释指标的含义、计算条件和局限。多份材料中相同的定义只讲一次，禁止编造缺失数字。'},
  {id:'numbers',name:'数字核对',icon:'calculator',hint:'复算增幅、基数、单位和假设',
    instruction:'列出已知值和各自出处，确认基期、单位、分母和可比性。把代入数值的计算过程放在 formula 中，交代四舍五入。区分百分比与百分点、同比与环比。缺少输入时给出缺项和通用公式，禁止补造数字。'},
  {id:'evidence',name:'事实核对',icon:'list-checks',hint:'逐条区分依据、推断和待核实内容',
    instruction:'逐条列出可以核对的主张，区分材料明确记载、由材料推算和材料不足。保留时间、限定条件和分歧。优先使用原始披露，指出哪些材料只能证明标题或出处。对待核实的内容说明还需要什么证据。'},
  {id:'paper',name:'论文精读',icon:'graduation-cap',hint:'研究问题、假设、方法和适用范围',
    instruction:'说清作者想回答的问题、研究方法、对照对象、衡量标准和结论。逐项检查假设、适用条件与证据边界，区分相关性和因果性。给出一条读者可以带回原文核对的问题。'},
  {id:'derive',name:'公式推导',icon:'sigma',hint:'符号、量纲、推导和验算',
    instruction:'解释每个符号的含义与单位，说明成立条件。逐步写出推理和所用定理，给出公式及可手算的检验。涉及方程时核对初始条件和边界条件，示例数值需明确标为举例。'},
  {id:'explain',name:'科普写作',icon:'pen-line',hint:'日常类比、口语解释和措辞边界',
    instruction:'用适合对非专业读者讲述的语言重述原意，给一个短类比并说明类比的局限。逐字保留原文的重要限定词和数量级，指出一句容易夸大结论的说法。'}
]

export function customSkill(id,name,instruction){
  if(!/^user-[a-f0-9-]{36}$/.test(id))throw Error('Skill 标识无效。')
  const title=name.trim(),text=instruction.trim()
  if(!title||title.length>20)throw Error('请填写不超过 20 个字符的名称。')
  if(!text||text.length>4000)throw Error('请填写 1 至 4000 个字符的阅读要求。')
  return {id,name:title,instruction:text,icon:'puzzle',hint:text.split('\n')[0].slice(0,45)}
}

export function getSkill(id,custom=[]){
  const found=[...presets,...custom].find(item=>item.id===(id||'read'))
  if(!found)throw Error('这个 Skill 已移除，请选择其他阅读方式。')
  return found
}
