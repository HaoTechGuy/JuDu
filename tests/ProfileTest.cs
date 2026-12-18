using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckProfile(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"读取历史测试资料");
            await Wait(w,"q('#answer [data-act=read-original]')&&q('#synthesis .cite')");
            await CheckDefaultTree(w);
            await Click(w,"#synthesis .cite");
            await AwaitSide(w,true);
            await Wait(w,"q('[data-act=restore]')?.offsetHeight>0");
            await Click(w,"[data-act=restore]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#synthesis .meta').textContent.includes('1')");
            await CheckDefaultTree(w);
            await Click(w,"#profile-open");
            await Wait(w,"q('#modal').open&&q('#profile')&&q('.profile-counts strong').textContent==='0'");
            await Click(w,"#profile-control summary");
            await Click(w,"#learn-history");
            await Wait(w,"q('#profile-result').textContent.includes('5 条')&&q('.profile-counts strong').textContent==='2'");
            await Wait(w,"q('#profile').scrollWidth<=q('#profile').clientWidth && q('#modal').getBoundingClientRect().left>=q('#reader').getBoundingClientRect().left");
            await Click(w,"[data-value=刚入门]");
            await Click(w,"[data-value=多举例子]");
            await Js(w,"const goal=q('#reader-goal');goal.value='学习优化器和梯度';goal.dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Click(w,"#term-book summary");
            await Wait(w,"q('#terms-list').textContent.includes('梯度')");
            await Click(w,"[data-master=梯度]");
            await MeasureContrast(w,"阅读画像");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open");
            string path=Path.Combine(root,"data","reading-profile-v1.dat");
            if(!File.Exists(path)||Encoding.UTF8.GetString(File.ReadAllBytes(path)).Contains("学习优化器和梯度"))throw new Exception("画像未加密保存");
            using(var saved=new Service(root,dir)){
                string report=saved.Read("reading-profile-v1");
                if(!report.Contains("学习优化器和梯度")||report.Contains("训练时，优化器")||report.Contains("梯度和预测误差有什么区别")||report.Contains("最低点在"))
                    throw new Exception("画像内容和预期不一致");
            }
            Console.WriteLine("主动纳入历史、跨分支去重、标记掌握与加密保存通过");
            await Click(w,"#subject");
            await AwaitSide(w,true);
            await Click(w,"[data-act=new]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&!q('#capture').hidden&&q('#field').value==='人工智能'");
            await AwaitSide(w,false);
            await Task.Delay(450);
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#profile-open')?.title.includes('个性化')&&!document.querySelector('#capture').hidden)")=="true",18,"重新载入主题");
            await Click(w,"#profile-open");
            await Wait(w,"q('#reader-goal').value==='学习优化器和梯度'&&q('[data-master=梯度]').getAttribute('aria-pressed')==='true'&&!q('#learn-history')");
            await Click(w,"#modal [data-act=dismiss]");
            await Js(w,"const input=q('#source');input.value='训练时，优化器根据梯度调整模型参数。';input.dispatchEvent(new Event('input',{bubbles:true}));click('[data-act=explain]');return true;");
            await Wait(w,"q('#activity').hidden&&q('#answer .profile-link')&&q('#answer .word')&&q('#answer').offsetWidth>0",150);
            await Wait(w,"q('#answer .reader-example p')?.textContent.length>0");
            Console.WriteLine("新主题的例子 "+await Js(w,"return q('#answer .reader-example p').textContent.slice(0,130);"));
            await Click(w,"#answer .word");
            await Wait(w,"q('#mark-term')&&!q('#mark-term').hidden");
            await Click(w,"#mark-term");
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Click(w,"#answer .word");
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Click(w,"#profile-open");
            await Wait(w,"q('.profile-counts strong').textContent==='3'&&document.querySelectorAll('.profile-counts strong')[2].textContent==='2'");
            await Click(w,"[data-value=核对证据]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open");
            await Js(w,"const input=q('#draft');input.value='原文是否给出了学习率的具体取值？';input.dispatchEvent(new Event('input',{bubbles:true}));click('#send');return true;");
            await Wait(w,"q('#activity').hidden&&q('#answer .profile-link')&&q('#answer .evidence').open&&q('#synthesis .cite')",150);
            await Click(w,"#answer .profile-link");
            await Click(w,"[data-value=local]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#profile-open').title.includes('仅统计')");
            await Js(w,"const input=q('#draft');input.value='请用一句话回答。';input.dispatchEvent(new Event('input',{bubbles:true}));click('#send');return true;");
            await Wait(w,"q('#activity').hidden&&!q('#answer .profile-link')&&q('#answer h2').textContent.includes('一句话')",150);
            await Click(w,"#profile-open");
            await Wait(w,"document.querySelectorAll('.profile-counts strong')[1].textContent==='4'");
            await Click(w,"#profile-control summary");
            await Click(w,"#clear-profile");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#profile-open').title.includes('暂停')&&q('#answer .prose')");
            using(var saved=new Service(root,dir)){
                var cleared=saved.Read("reading-profile-v1");
                if(cleared.Contains("梯度")||!cleared.Contains("\"mode\":\"off\"")||!saved.Storage.Current().Contains("训练时"))throw new Exception("清空画像后阅读历史有异常");
            }
            Console.WriteLine("跨主题应用、重复点词、仅统计与清空后保留原文通过");
        }
    }
}
