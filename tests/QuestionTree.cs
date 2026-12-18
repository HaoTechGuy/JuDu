using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckDefaultTree(ReaderWindow w){
            if(w.Side=="inside"){
                await AwaitSide(w,false);
                return;
            }
            await AwaitSide(w,true);
            await Wait(w,"q('#graph[data-ready=true] .node.hot')&&q('#bar [data-act=tree]').getAttribute('aria-expanded')==='true'",18);
        }
        static async Task<int[]> TreePoint(ReaderWindow w,string selector){
            return Service.Json.Deserialize<int[]>(await Js(w,"const r=q('"+selector+"').getBoundingClientRect();return [Math.round(r.left+r.width/2),Math.round(r.top+r.height/2)];"));
        }
        static async Task TreeGesture(ReaderWindow w,string selector,int dx=0,int dy=0){
            var xy=await TreePoint(w,selector);
            foreach(string type in new[]{"mousePressed","mouseMoved","mouseReleased"}){
                var input=new {type,button="left",buttons=type=="mouseReleased"?0:1,clickCount=1,
                    x=xy[0]+(type=="mousePressed"?0:dx),y=xy[1]+(type=="mousePressed"?0:dy)};
                await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Service.Json.Serialize(input));
            }
            await Task.Delay(150);
        }
        static async Task CheckTreeBounds(ReaderWindow w){
            await Task.Delay(330);
            var result=await Js(w,"const g=q('#graph'),b=g.getBoundingClientRect(),l=q('#lens').getBoundingClientRect(),nodes=[...g.querySelectorAll('.node')];"+
                "const inBox=(el,r)=>{const a=el.getBoundingClientRect();return a.width>0&&a.height>0&&a.left>=r.left-1&&a.right<=r.right+1&&a.top>=r.top-1&&a.bottom<=r.bottom+1};"+
                "const controls=[...document.querySelectorAll('.tree-zoom button,.tree-zoom input,.tree-actions button,#lens header button,.graphbar button')];"+
                "return {width:b.width,height:b.height,zoom:g.dataset.zoom,total:nodes.length,fit:nodes.every(n=>inBox(n,b)),controls:controls.filter(el=>el.offsetHeight).every(el=>inBox(el,l)),path:g.querySelectorAll('.active-edge').length,overflow:q('#lens').scrollWidth-q('#lens').clientWidth};");
            Console.WriteLine(result);
            await Wait(w,"q('#graph').clientHeight>85&&q('#graph .active-edge')&&q('.tree-info strong')&&q('#bar').scrollWidth<=q('#bar').clientWidth+1",3);
            var metrics=Service.Json.Deserialize<Dictionary<string,object>>(result);
            if(!(bool)metrics["fit"]||!(bool)metrics["controls"]||(int)metrics["overflow"]>1)
                throw new Exception("追问树或操作按钮超出范围");
        }
        static async Task CheckLinkedPane(ReaderWindow w,string id){
            await TreeGesture(w,"#graph .node.id"+id);
            await Wait(w,"q('#branch-pane')?.dataset.node==='"+id+"'&&q('.branch-article').clientHeight>90&&q('.linked-ideas button').offsetWidth>0");
            var visible=await Js(w,"const panel=q('#branch-pane'),body=q('.branch-article').getBoundingClientRect();"+
                "const actions=[...panel.querySelectorAll('.branch-header button,footer button')];"+
                "return actions.length===4&&actions.every(button=>{const r=button.getBoundingClientRect();"+
                "return r.top>=0&&r.bottom<=innerHeight+1&&(r.bottom<=body.top+1||r.top>=body.bottom-1)&&"+
                "button.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2))})&&"+
                "panel.scrollWidth<=panel.clientWidth+1&&q('#reader').scrollWidth<=q('#reader').clientWidth+1;");
            if(visible!="true")throw new Exception("联动阅读区的操作按钮与正文重叠或超出边界");
            await TreeGesture(w,"#branch-pane [data-act=return-current]");
            await Wait(w,"q('#branch-pane').hidden&&q('#draft').value.includes('保留这条问题')");
        }
        static async Task CheckQuestionTree(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"打开多分支记录");
            await CheckDefaultTree(w);
            if(w.Side=="inside")throw new Exception("测试需要能并排阅读的工作区");
            await CheckTreeBounds(w);
            await Wait(w,"q('.tree-links .ref-link')&&q('#graph .edgeLabel.reference')&&q('#graph .node.inspected.hot')");
            var bounds=w.ReadingBounds;
            var height=await Js(w,"return q('#graph').clientHeight;");
            await TreeGesture(w,".tree-split",0,48);
            await Wait(w,"q('#graph').clientHeight>"+height+"+32");
            if(w.ReadingBounds!=bounds)throw new Exception("调整树的高度改变了阅读窗口");
            await Js(w,"q('.tree-split').focus();return true;");
            await ReaderKey(w,"Home","Home",36);
            await Wait(w,"Math.abs(q('#graph').clientHeight-"+height+")<=1");
            var first=Service.Json.Deserialize<string>(await Js(w,"return q('.tree-links .ref-link').dataset.jump;"));
            var current=Service.Json.Deserialize<string>(await Js(w,"return q('#graph .node.hot').dataset.jump;"));
            var before=await Js(w,"return q('#answer h2').textContent;");
            await EnterText(w,"#draft","保留这条问题");
            var originalScroll=await Js(w,"const box=q('#answer');box.scrollTop=135;return Math.round(box.scrollTop);");
            await TreeGesture(w,"#graph .node.id"+first);
            await Wait(w,"q('.node.inspected').dataset.jump==='"+first+"'&&q('#draft').value==='保留这条问题'&&q('#answer h2').textContent==="+before);
            await Wait(w,"q('#branch-pane').dataset.node==='"+first+"'&&q('#branch-pane .prose').offsetHeight>0&&q('#branch-pane h2').textContent!=="+before+"&&!q('#dock').offsetHeight");
            await Click(w,"#branch-pane [data-act=read-original]");
            await Wait(w,"q('#branch-pane .branch-article .quote')?.offsetWidth>0&&q('#branch-pane').dataset.node===q('#graph .inspected').dataset.jump");
            await Click(w,"#branch-pane .branch-article .word");
            await Wait(w,"q('#branch-definition').offsetHeight>0&&q('#draft').value==='保留这条问题'");
            await ReaderKey(w,"Escape","Escape",27);
            await Wait(w,"q('#branch-definition').hidden&&!q('#branch-pane').hidden");
            await Click(w,"#branch-pane [data-act=return-current]");
            await Wait(w,"q('#branch-pane').hidden&&q('.node.hot.inspected')&&q('#draft').value==='保留这条问题'&&Math.abs(q('#answer').scrollTop-"+originalScroll+")<=1");
            await Click(w,"#synthesis [data-id=\""+first+"\"]");
            await Wait(w,"q('#branch-pane').dataset.node==='"+first+"'&&q('#graph .inspected').dataset.jump==='"+first+"'");
            Console.WriteLine("树和正文双向定位、回看时查词、保留草稿和原滚动位置通过");
            await Click(w,"#lens [data-act=focus]");
            await Wait(w,"q('#graph[data-ready=true] .inspected')?.dataset.jump==='"+first+"'&&!q('#graph .node.id"+current+"')");
            await Click(w,"[data-map=locate]");
            await Wait(w,"q('#graph[data-ready=true] .node.hot.inspected')?.dataset.jump==='"+current+"'");
            await TreeGesture(w,"#graph .node.id"+first);
            await Click(w,"#branch-pane [data-act=tree-compare]");
            await Wait(w,"q('.refpill')&&q('#draft').value.startsWith('保留这条问题')&&q('#draft').value.includes('对比')&&q('#activity').hidden");
            var combined=await Js(w,"return q('#draft').value;");
            await TreeGesture(w,"#graph .node.id"+first);
            await Click(w,"#lens [data-act=tree-wide]");
            await Click(w,".tree-info [data-act=preview]");
            await Wait(w,"!q('#lens').classList.contains('tree-wide')&&q('#branch-pane').offsetHeight>0");
            await Wait(w,"q('#graph[data-ready=true] .node.inspected')?.dataset.jump==='"+first+"'",15);
            await Click(w,".plan-toggle");
            await Wait(w,"q('.tree-prompts').offsetHeight>0&&q('.tree-prompts').textContent.includes('找反例')&&q('.tree-prompts').textContent.includes('核对依据')");
            await Click(w,".tree-prompts button");
            await Wait(w,"q('#graph .node.hot')?.dataset.jump==='"+first+"'&&q('#draft').value.length>0&&q('#activity').hidden");
            await TreeGesture(w,"#graph .node.id"+current);
            await Click(w,"#branch-pane [data-act=tree-ask]");
            await Wait(w,"q('#draft').value==="+combined+"&&q('.refpill')&&q('#answer h2').textContent==="+before);
            Console.WriteLine("节点预览、跨分支对比、建议问题和两份草稿通过");
            var p=await TreePoint(w,"#graph");
            var original=await Js(w,"return Number(q('#graph').dataset.zoom);");
            var wheel=new {type="mouseWheel",x=p[0],y=p[1],deltaX=0,deltaY=-210};
            await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Service.Json.Serialize(wheel));
            await Wait(w,"Number(q('#graph').dataset.zoom)>"+original);
            await Click(w,"[data-map=actual]");
            await Wait(w,"q('#graph').dataset.zoom==='100'");
            await Click(w,"[data-map=in]");
            await Wait(w,"q('#graph').dataset.zoom==='125'");
            var oldBox=await Js(w,"return q('#graph svg').getAttribute('viewBox');");
            await TreeGesture(w,"#graph",-28,-45);
            await Wait(w,"q('#graph svg').getAttribute('viewBox')!=="+oldBox+"&&q('#draft').value==="+combined);
            await Click(w,"[data-map=locate]");
            await Wait(w,"q('#graph .hot.inspected')&&q('#graph .hot').getBoundingClientRect().bottom<=q('#graph').getBoundingClientRect().bottom");
            await Click(w,"[data-map=fit]");
            await CheckTreeBounds(w);
            await Click(w,"#lens [data-act=tree-wide]");
            await Wait(w,"q('#lens').classList.contains('tree-wide')&&q('#lens').clientWidth>700");
            await CheckTreeBounds(w);
            var width=await Js(w,"return q('#graph').clientWidth;");
            await TreeGesture(w,".tree-split",-55,0);
            await Wait(w,"q('#graph').clientWidth<"+width+"-30");
            await ReaderKey(w,"Escape","Escape",27);
            await Wait(w,"!q('#lens').classList.contains('tree-wide')&&!q('#lens').hidden");
            await Click(w,"#lens [data-act=focus]");
            await Wait(w,"q('#graph[data-ready=true]')&&q('#lens [data-act=focus]').getAttribute('aria-pressed')==='true'");
            await Click(w,"#lens [data-act=focus]");
            await Wait(w,"q('#graph[data-ready=true]')&&q('#lens [data-act=focus]').getAttribute('aria-pressed')==='false'");
            await Js(w,"q('.tree-zoom input').focus();return true;");
            var startValue=await Js(w,"return Number(q('.tree-zoom input').value);");
            await ReaderKey(w,"ArrowRight","ArrowRight",39);
            await Wait(w,"Number(q('#graph').dataset.zoom)==="+startValue+"+1");
            await Click(w,"[data-map=fit]");
            await DragEdge(w,"se",-170,-390);
            await CheckTreeBounds(w);
            await CheckLinkedPane(w,first);
            w.WindowState=FormWindowState.Maximized;
            await Task.Delay(500);
            await CheckTreeBounds(w);
            await CheckLinkedPane(w,first);
            await Click(w,"[data-map=actual]");
            await Click(w,"#bar [data-act=tree]");
            await AwaitSide(w,false);
            await Task.Delay(780);
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#draft')?.value.includes('对比'))")=="true",18,"重载草稿");
            await AwaitSide(w,false);
            await Click(w,"#bar [data-act=tree]");
            await CheckDefaultTree(w);
            await Wait(w,"q('#graph').dataset.zoom==='100'");
            Console.WriteLine("滚轮缩放、平移、定位、适应窗口、大图以及重载后恢复通过");
        }
    }
}
