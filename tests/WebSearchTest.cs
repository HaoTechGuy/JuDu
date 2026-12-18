using System;
using System.Threading.Tasks;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckWebHistory(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"恢复联网解读");
            await CheckDefaultTree(w);
            await Click(w,"#answer [data-act=read-original]");
            await Wait(w,"q('#answer>.answerhead [data-act=web-evidence]')");
            await Click(w,"#answer>.answerhead [data-act=web-evidence]");
            await Wait(w,"q('#answer>.evidence').open&&q('#answer>.evidence .web-site').offsetHeight>0");
            var data=Service.Json.Deserialize<WebWorkspace>(w.Storage.Current());
            foreach(var row in data.t.nodes[1].materials){
                if(row.site!=null&&Sources.VerifiedAddress(row.url,row.ticket).IdnHost!=row.site)
                    throw new Exception("重载后地址与网页来源不符");
            }
            await Click(w,"#bar [data-act=settings]");
            await Click(w,"[data-page=search]");
            await Wait(w,"q('#search-provider').value==='parallel'&&!q('#search-token').value");
            await Js(w,"q('#search-provider').focus();return true;");
            await ReaderKey(w,"ArrowDown","ArrowDown",40);
            await Wait(w,"q('#search-provider').value==='exa'");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#web-help').textContent.includes('Exa')");
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#web-help')?.textContent.includes('Exa'))")=="true",20,"搜索设置重载");
            await Wait(w,"q('#web-query').hidden&&q('#web-toggle').getAttribute('aria-pressed')==='false'");
            Console.WriteLine("网页来源重载、链接复核、设置切换、重新打开和默认关闭通过");
        }
        static async Task CheckWebSearch(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动网页搜索测试");
            await Wait(w,"q('#web-toggle').getAttribute('aria-pressed')==='false'&&q('#web-query').hidden");
            await Click(w,"#capture-sources");
            await Wait(w,"q('[data-provider=web]').getAttribute('aria-pressed')==='true'");
            await EnterText(w,"#query","梯度下降 学习率 机器学习");
            await Click(w,"#search-source");
            await Wait(w,"q('#matches [data-add]')&&!q('#search-source').disabled",32);
            Console.WriteLine("网页手动检索 "+await Js(w,"return [q('#matches small').textContent,q('#matches').children.length];"));
            await Click(w,"#matches [data-add]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#capture-sources').textContent.includes('1')");
            await Click(w,"#capture-sources");
            await Click(w,"#chosen [data-remove]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&!q('#capture-sources').textContent.includes('1')");
            const string original="训练时，优化器根据梯度调整模型参数。";
            await EnterText(w,"#source",original);
            await Click(w,"#web-toggle");
            await Wait(w,"!q('#web-query').hidden&&q('#web-keywords').value.includes('梯度')");
            const string search="Google Developers 机器学习速成课程 梯度下降 学习率";
            await EnterText(w,"#web-keywords",search);
            await Click(w,"[data-act=explain]");
            await Wait(w,"q('#reader').classList.contains('searching')&&q('#activity').offsetHeight>0");
            await Click(w,"#activity [data-act=stop]");
            await Wait(w,"q('#activity').hidden&&q('#source').value==='"+original+"'&&q('#web-keywords').value==='"+search+"'");
            await Click(w,"[data-act=explain]");
            await Wait(w,"q('#reader').classList.contains('searching')");
            await Wait(w,"q('#activity').hidden&&q('#answer>.evidence .web-record')?.textContent.includes('Google Developers')",160);
            await Wait(w,"q('#composer #web-toggle').getAttribute('aria-pressed')==='false'&&q('#web-query').hidden");
            await Click(w,"#answer>.answerhead [data-act=web-evidence]");
            await Wait(w,"q('#answer>.evidence').open&&q('#answer>.evidence .web-site').getBoundingClientRect().top<q('#answer').getBoundingClientRect().bottom");
            await Wait(w,"q('#answer>.evidence .web-site').offsetHeight>0&&q('#answer>.evidence [data-act=open-source]')");
            var data=Service.Json.Deserialize<WebWorkspace>(w.Storage.Current());
            int count=0;
            foreach(var page in data.t.nodes[1].materials){
                if(page.ticket==null)continue;
                count++;
                var url=Sources.VerifiedAddress(page.url,page.ticket);
                if(url.IdnHost!=page.site||String.IsNullOrWhiteSpace(page.text))throw new Exception("网页来源校验失败");
                bool rejected=false;
                try{Sources.VerifiedAddress(page.url+"changed",page.ticket);}
                catch(ArgumentException){rejected=true;}
                if(!rejected)throw new Exception("来源链接和检索结果不一致");
            }
            if(count==0||count>3)throw new Exception("联网解读的网页数量异常");
            Console.WriteLine("停止和重试、模型解读及 "+count+" 份网页材料校验通过");
            await DragEdge(w,"se",-180,-360);
            await EnterText(w,"#draft","为什么学习率过大会越过最低点？");
            await Click(w,"#web-toggle");
            await Wait(w,"q('#composer #web-keywords').offsetWidth>75&&q('#send').getBoundingClientRect().bottom<innerHeight&&q('#composer').scrollWidth<=q('#composer').clientWidth+1");
            await EnterText(w,"#web-keywords","gradient descent learning rate overshoot minimum");
            await Click(w,"#send");
            await Wait(w,"q('#activity').hidden&&q('#answer>.evidence .web-record')?.textContent.includes('overshoot')&&q('#web-query').hidden",160);
            await EnterText(w,"#draft","请用一句话解释。");
            await Click(w,"#send");
            await Wait(w,"q('#activity').hidden&&q('#answer>h2').textContent.includes('一句话')&&!q('#answer>.evidence .web-record')&&!q('#answer>.evidence .web-site')",150);
            Console.WriteLine("窄窗联网追问、独立搜索词与下一问默认关闭通过");
        }
        internal class WebWorkspace {public WebTopic t {get;set;}}
        internal class WebTopic {public WebNode[] nodes {get;set;}}
        internal class WebNode {public Sources.WebResult[] materials {get;set;}}
    }
}
