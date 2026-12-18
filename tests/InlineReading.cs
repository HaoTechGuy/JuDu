using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckStreamBounds(ReaderWindow w,string area){
            var visible=await Js(w,"const box=q('"+area+"'),stop=q('#activity [data-act=stop]'),b=box.getBoundingClientRect(),r=stop.getBoundingClientRect();"+
                "return !!box.querySelector('#generating')&&box.scrollWidth<=box.clientWidth+1&&b.height>70&&"+
                "b.bottom<=r.top+1&&r.bottom<=innerHeight&&r.width>0&&stop.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2));");
            if(visible!="true")throw new Exception("生成中的正文或停止按钮不可见 "+area);
        }
        static async Task CheckInline(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动连续阅读");
            const string text="训练时，优化器根据梯度调整模型参数。";
            await EnterText(w,"#source",text);
            await Click(w,"#capture [data-act=explain]");
            await Wait(w,"q('#capture #generating')&&q('#source').readOnly&&q('#source').value==='"+text+"'");
            await CheckStreamBounds(w,"#capture");
            await Wait(w,"q('#capture #partial')?.offsetHeight>0",140);
            await Wait(w,"q('#activity').hidden&&q('#answer>.prose')&&q('#answer .quote')",145);
            await CheckDefaultTree(w);
            Console.WriteLine("本机模型首次解读保留原文，生成正文在同一滚动区");
            await DragEdge(w,"se",-170,-380);
            const string prompt="用一个数字例子说明学习率怎样影响参数更新。";
            await EnterText(w,"#draft",prompt);
            var previous=await Js(w,"return q('#answer>.prose').textContent;");
            var scroll=await Js(w,"q('#answer').scrollTop=40;return Math.round(q('#answer').scrollTop);");
            await Click(w,"#send");
            await Wait(w,"q('#answer #sent-question')?.textContent==='"+prompt+"'&&!q('#draft').value&&q('#answer>.prose').textContent==="+previous);
            await CheckStreamBounds(w,"#answer");
            await Wait(w,"q('#answer #partial')?.offsetHeight>0",140);
            await Click(w,"#follow-answer");
            await Wait(w,"q('#follow-answer').textContent==='查看新回答'&&Math.abs(q('#answer').scrollTop-"+scroll+")<=1");
            await Task.Delay(450);
            await Wait(w,"Math.abs(q('#answer').scrollTop-"+scroll+")<=1");
            await Click(w,"#follow-answer");
            await Wait(w,"q('#answer').scrollHeight-q('#answer').scrollTop-q('#answer').clientHeight<=12");
            await Click(w,"#activity [data-act=stop]");
            await Wait(w,"q('#activity').hidden&&q('#draft').value==='"+prompt+"'&&Math.abs(q('#answer').scrollTop-"+scroll+")<=1&&q('#answer>.prose').textContent==="+previous);
            Console.WriteLine("小窗回看、跟随、停止、阅读位置和草稿恢复通过");
            w.WindowState=FormWindowState.Maximized;
            await Task.Delay(580);
            await Click(w,"#send");
            await Wait(w,"q('#answer #partial')?.offsetHeight>0",140);
            await CheckStreamBounds(w,"#answer");
            await Wait(w,"q('#activity').hidden&&q('#answer>h2').textContent==='"+prompt+"'&&q('.previous-answer .prose').textContent==="+previous+"&&q('#answer>.prose').textContent.length>0",145);
            await Wait(w,"q('.node.hot')&&q('#answer .previous-answer').open&&q('#synthesis .cite')&&!q('#draft').value");
            Console.WriteLine("最大化窗口重新发送、保留上文、更新综合答案与追问树通过");
            w.WindowState=FormWindowState.Normal;
            await Task.Delay(630);
            var last=await Js(w,"return q('#answer>.prose').textContent;");
            await EnterText(w,"#draft","如果学习率减半，结果有什么变化？");
            await Click(w,"#send");
            await Wait(w,"q('#answer #partial')?.offsetHeight>0",145);
            await Js(w,"const a=q('#answer'),h=q('#answer>.answerhead');a.scrollTop+=h.getBoundingClientRect().top-a.getBoundingClientRect().top-10;return true;");
            await Wait(w,"q('#follow-answer').textContent==='查看新回答'");
            await Wait(w,"q('#activity').hidden&&q('#answer>h2').textContent.includes('减半')",145);
            await Wait(w,"q('#answer').querySelectorAll('.previous-answer').length===1&&q('.previous-answer .prose').textContent==="+last);
            await Wait(w,"!q('#latest-answer').hidden");
            await Click(w,"#latest-answer");
            await Wait(w,"q('#latest-answer').hidden&&q('#answer>h2').getBoundingClientRect().top<q('#answer').getBoundingClientRect().bottom");
            Console.WriteLine("第二次追问只保留紧邻的上文，阅读上文时完成后可手动查看新回答");
        }
    }
}
