import test from 'node:test'
import assert from 'node:assert/strict'
import {webAddress,allowedURL,appendWeb} from '../../core/sources.mjs'
import {suggestSearch} from '../../web/search.js'
import {topic,prepare} from '../../web/scene.js'

test('搜索词去掉重复词、邮箱、长数字与网址',()=>{
  const query=suggestSearch('请解释梯度下降时的学习率。联系 study@example.org，电话 12345678900。https://example.org/phd', ['梯度下降'])
  assert(query.includes('梯度')&&query.includes('学习'))
  assert(!query.includes('study')&&!query.includes('example')&&!query.includes('12345678900'))
  assert.equal(query.split(' ').length,new Set(query.split(' ')).size)
  assert(suggestSearch('人工智能 '.repeat(500)).length<=100)
})
test('网页地址只接受公开 HTTPS 地址，保留网页查询参数',()=>{
  const address='https://developers.google.com/machine-learning/crash-course/linear-regression/hyperparameters?hl=zh-cn'
  assert.equal(webAddress(address+'#header').href,address)
  assert(!allowedURL(address))
  for(const url of ['http://www.example.org/','file:///C:/','javascript:alert(0)','https://localhost/','https://127.0.0.1/',
    'https://[::1]/','https://10.0.0.1/','https://intranet/','https://site.local/','https://company.internal/',
    'https://a@www.example.org/','https://www.example.org:9999/','https://www.example.org/\\test']){
    assert.equal(webAddress(url),null)
  }
})
test('搜索无可用网页时停止，不改变已有参考材料',()=>{
  const job=prepare(topic('人工智能'),'capture','梯度下降的学习率如何选择？')
  const before=structuredClone(job.materials)
  assert.throws(()=>appendWeb(job,[],'梯度下降'),/搜索结果/)
  assert.deepEqual(job.materials,before)
  assert(!job.webSearch)
})
