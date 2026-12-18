using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace JuDu {
    internal static partial class DesktopTest {
        static Options PublicTestSettings(){
            var home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JuDuReader");
            if(root==home)throw new InvalidOperationException("测试需要独立资料目录");
            using(var actual=new Service(home,dir)){
                var config=actual.Config;
                if(config.url!=Options.Lab)throw new InvalidOperationException("本项测试只使用 PJLab DeepInfer。");
                if(!config.env&&String.IsNullOrWhiteSpace(config.token))throw new InvalidOperationException("本机未配置 DeepInfer");
                Console.WriteLine("测试使用 PJLab DeepInfer，配置只在进程内使用。");
                return config;
            }
        }
        static int requests;
        static async Task SendPublic(ReaderWindow w,string value,bool capture,bool intoTray=false){
            if(++requests>4)throw new InvalidOperationException("已达到四次请求的上限");
            string input=capture?"#source":"#draft";
            string button=capture?"[data-act=explain]":"#send";
            var timer=Stopwatch.StartNew();
            Console.WriteLine("发起第 "+requests+" 次公开例句测试");
            await Js(w,"const field=q('"+input+"');field.value="+Service.Json.Serialize(value)+";field.dispatchEvent(new Event('input',{bubbles:true}));"+
                "if(q('"+button+"').disabled)throw Error();click('"+button+"');"+(intoTray?"click('[data-act=tray]');":"")+"return true;");
            if(intoTray){
                await Until(()=>Task.FromResult(w.IsTray),8,"后台生成");
                await Until(()=>Task.FromResult(w.Browser==null),155,"等待回复保存和界面释放");
                w.Reveal();
                await Until(()=>Task.FromResult(w.Ready),20,"恢复后台回答");
            }
            await Wait(w,"q('#activity').hidden&&q('#capture').hidden&&!q('#answer').hidden&&q('#answer .prose').textContent.length>0"+(capture?"&&q('#answer .quote')":"&&q('#draft').value.length===0"),intoTray?12:140);
            Console.WriteLine("第 "+requests+" 次完成，耗时 "+timer.ElapsedMilliseconds+" ms。");
        }
        static async Task CheckPublicExamples(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready),25,"独立的测试窗口");
            if(w.Storage.HasWorkspace)throw new InvalidOperationException("需要空白测试目录");
            await Wait(w,"!q('#capture').hidden&&!q('#source').value");
            await Js(w,"q('#field').value='人工智能';q('#field').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await SendPublic(w,"训练时，优化器根据梯度调整模型参数。",true);
            await Wait(w,"q('#answer .quote .role')&&q('#answer .words button')&&q('#answer .background')");
            Console.WriteLine(await Js(w,"return {groups:document.querySelectorAll('#answer .quote .role').length,terms:[...document.querySelectorAll('#answer .words button')].map(n=>n.textContent)};"));
            await Js(w,"const word=[...document.querySelectorAll('#answer .words button')].find(n=>n.textContent==='梯度');if(word)word.click();return true;");
            await SendPublic(w,"梯度和预测误差有什么区别？请用一句话分别说明。",false,true);
            await Wait(w,"q('.cite')&&q('.answerhead b, .answerhead strong').textContent.includes('1')");
            Console.WriteLine(await Js(w,"return q('#answer .prose').textContent.slice(0,260);"));
            await Click(w,"[data-act=pickup]");
            await SendPublic(w,"在梯度下降中，过大的学习率可能使参数越过损失函数的最低点。",true);
            await Click(w,"#more");
            await Click(w,"[data-act=refs]");
            await AwaitSide(w,true);
            await Click(w,"#lens [data-act=ref]");
            await AwaitSide(w,false);
            await Wait(w,"q('.refpill').textContent.includes('1')");
            await SendPublic(w,"沿用前面关于梯度的解释。设损失函数为 (x-2)²，从 x=3 开始，学习率为 0.8。一次普通梯度下降后 x 是多少？请写出小数结果。",false);
            Console.WriteLine(await Js(w,"return q('#answer .prose').textContent.slice(0,260);"));
            await Wait(w,"q('#answer').textContent.includes('1.4') && q('#synthesis .meta').textContent.includes('2') && q('#answer .amber')");
            await CheckDefaultTree(w);
            if(w.Side=="inside")await Click(w,"#bar [data-act=tree]");
            await Wait(w,"q('#graph[data-ready=true] .node.hot') && q('#graph').textContent.includes('引用')");
            Console.WriteLine("完成 4 个实际请求，跨段引用、数字结果、托盘恢复与追问树均通过。");
        }
    }
}
