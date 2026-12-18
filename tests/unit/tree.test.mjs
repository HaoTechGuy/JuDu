import {test} from 'node:test'
import assert from 'node:assert/strict'
import {camera,frame,anchoredZoom} from '../../web/tree-camera.js'
import {appendQuestion} from '../../web/reading.js'

test('全图容纳宽分支、长路径和负坐标',()=>{
  for(const [width,height] of [[142,72],[3500,280],[440,5200],[12000,7000]]){
    const area=frame({x:-28,y:-42,width,height},332,164)
    const view=camera(area)
    assert.equal(view.x,-28+width/2)
    assert.equal(view.y,-42+height/2)
    assert(width*view.zoom<=area.width-23.99)
    assert(height*view.zoom<=area.height-23.99)
  }
})

test('滚轮缩放以指针下的图中位置为中心',()=>{
  const area=frame({x:0,y:0,width:1300,height:1800},420,400)
  const prior=camera(area,1)
  const after=anchoredZoom(area,prior,2,320,140)
  assert.equal(prior.x+110,after.x+110/after.zoom)
  assert.equal(prior.y-60,after.y-60/after.zoom)
})

test('平移到极限时仍能看到树，调整窗口后保持手动倍率',()=>{
  const bounds={x:0,y:0,width:2000,height:1700}
  const area=frame(bounds,400,360)
  const view=camera(area,2,{x:-1e5,y:1e5})
  assert.equal(view.x,94)
  assert.equal(view.y,1616)
  const wider=camera(frame(bounds,900,720),view.zoom,view)
  assert.equal(wider.zoom,2)
  assert.equal(camera(area,10).zoom,3)
})

test('从追问树加入问题时保留草稿且不重复追加',()=>{
  const original='这里的最低点是唯一的吗？'
  const next='可以给一个反例吗？'
  const result=appendQuestion(original,next)
  assert.equal(result,original+'\n'+next)
  assert.equal(appendQuestion(result,next),result)
  assert.throws(()=>appendQuestion(original,next,original.length),/上限/)
})
