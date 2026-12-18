using System;
using System.Threading.Tasks;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task ReaderKey(ReaderWindow w,string key,string code,int virtualKey,int modifiers=0){
            foreach(string type in new[]{"keyDown","keyUp"})
                await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",Service.Json.Serialize(
                    new {type,key,code,windowsVirtualKeyCode=virtualKey,modifiers}));
        }
        static async Task EnterText(ReaderWindow w,string target,string text){
            await Js(w,"q('"+target+"').focus();q('"+target+"').select();return true;");
            await w.Core.CallDevToolsProtocolMethodAsync("Input.insertText",Service.Json.Serialize(new {text}));
            await Wait(w,"q('"+target+"').value==="+Service.Json.Serialize(text));
        }
        static async Task CheckReadingFlow(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"打开阅读记录");
            await Wait(w,"q('#answer .word')&&q('#replying .question-context')&&q('#suggestions .suggest')");
            var question=await Js(w,"return q('#answer h2').textContent;");
            var word=await Js(w,"return q('#answer .word').textContent;");
            var suggestion=await Js(w,"return q('#suggestions .suggest span').textContent;");
            await Click(w,"#suggestions .suggest");
            await Wait(w,"q('#activity').hidden&&q('#draft').value==="+suggestion+"&&!q('#send').disabled");
            await Click(w,"#answer .word");
            await Wait(w,"q('#meaning h2').textContent==="+word+"&&!q('#draft').value&&q('#answer h2').textContent==="+question);
            await EnterText(w,"#draft","这个词在当前回答中是什么意思？");
            await Click(w,"#replying .question-context");
            await AwaitSide(w,true);
            await Wait(w,"q('#lens .step.at')?.previousElementSibling?.querySelector('b')?.textContent==="+question);
            await Click(w,"#lens [data-act=close]");
            await AwaitSide(w,false);
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Wait(w,"q('#draft').value==="+suggestion+"&&q('#answer h2').textContent==="+question);
            await Click(w,"#answer .word");
            await Wait(w,"q('#draft').value==='这个词在当前回答中是什么意思？'");
            await Click(w,"#meaning [data-act=dismiss-term]");
            Console.WriteLine("建议问题保留在草稿，点词后问题路径和两份草稿正确");
            await ReaderKey(w,"f","KeyF",70,2);
            await AwaitSide(w,true);
            await EnterText(w,"#find",Service.Json.Deserialize<string>(word));
            await Wait(w,"q('.match-count')&&q('.search-hit mark')&&!q('#results i[data-lucide]')");
            await ReaderKey(w,"Enter","Enter",13);
            await Wait(w,"q('#lens .review')&&q('#lens [data-act=lens-back]')");
            var match=await Js(w,"return q('#lens [data-act=find-in-tree]').dataset.id;");
            await Click(w,"#lens [data-act=find-in-tree]");
            await Wait(w,"q('#graph[data-ready=true] .inspected')?.dataset.jump==="+match+"&&Number(q('#graph').dataset.zoom)>=100",18);
            await ReaderKey(w,"Escape","Escape",27);
            await Wait(w,"q('#lens .review')&&q('#lens [data-act=lens-back]')");
            await ReaderKey(w,"Escape","Escape",27);
            await Wait(w,"q('#find')?.value==="+word+"&&q('.search-hit mark')");
            await ReaderKey(w,"Escape","Escape",27);
            await Wait(w,"!q('#find').value&&!q('.match-count')");
            await ReaderKey(w,"Escape","Escape",27);
            await AwaitSide(w,false);
            Console.WriteLine("搜索命中、键盘预览、返回搜索和清除关键词通过");
            await Click(w,"#composer [data-act=pickup]");
            await EnterText(w,"#source","光通过透镜。\n保留这一行。");
            await Click(w,"#capture [data-act=clear]");
            await Wait(w,"!q('#source').value&&!q('#undo-input').hidden");
            await ReaderKey(w,"z","KeyZ",90,2);
            await Wait(w,"q('#source').value.includes('保留这一行')&&q('#undo-input').hidden");
            await Click(w,"#capture [data-act=clear]");
            await Click(w,"#undo-input");
            await Click(w,"[data-act=cancel-pick]");
            await Wait(w,"q('#draft').value==="+suggestion);
            await DragEdge(w,"se",-240,-420);
            await Wait(w,"q('#answer').clientHeight>65&&q('#reader').scrollWidth<=q('#reader').clientWidth+1&&q('#composer').scrollWidth<=q('#composer').clientWidth+1");
            await Click(w,"#answer .word");
            await Wait(w,"!q('#meaning').hidden&&q('#answer').clientHeight>45&&q('#send').getBoundingClientRect().bottom<innerHeight");
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Click(w,"#composer [data-act=pickup]");
            await Wait(w,"q('#source').value.includes('保留这一行')");
            await Task.Delay(820);
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#source')?.value.includes('保留这一行'))")=="true",16,"重新加载后保留输入");
            await Click(w,"[data-act=cancel-pick]");
            await Wait(w,"q('#draft').value==="+suggestion);
            Console.WriteLine("清空撤销、窄窗查词和重载后保留两处输入通过");
            await Click(w,"#subject");
            await AwaitSide(w,true);
            await Click(w,"#lens [data-act=new]");
            await EnterText(w,"#newname","新的阅读主题");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#subject').textContent.includes('新的阅读主题')&&!q('#source').value");
            await AwaitSide(w,false);
            await Click(w,"#subject");
            await AwaitSide(w,true);
            await Click(w,"#lens [data-act=resume][data-index=\"0\"]");
            await CheckDefaultTree(w);
            await Wait(w,"q('#draft').value==="+suggestion+"&&q('#answer h2').textContent==="+question);
            await Click(w,"#answer .word");
            await Wait(w,"q('#draft').value==='这个词在当前回答中是什么意思？'");
            Console.WriteLine("跨主题恢复回答和术语草稿通过");
        }
    }
}
