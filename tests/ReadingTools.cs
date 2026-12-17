using System;
using System.Threading.Tasks;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckLookup(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready),25,"启动资料检索");
            await Click(w,"#capture-sources");
            foreach(var provider in new[]{"zh","en","paper"}){
                await Click(w,"[data-provider="+provider+"]");
                var text=provider=="zh"?"市盈率":provider=="en"?"price earnings ratio":"financial statements";
                await Js(w,"q('#query').value='"+text+"';click('#search-source');return true;");
                await Wait(w,"q('#matches article') && !q('#search-source').disabled",30);
                Console.WriteLine(provider+" "+await Js(w,"return q('#matches strong').textContent;"));
                await Click(w,"#matches [data-add]");
            }
            await Wait(w,"document.querySelectorAll('#chosen .line').length===3");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#capture-sources').textContent.includes('3')");
            await Click(w,"#capture-sources");
            await Click(w,"#chosen [data-remove]");
            await Click(w,"#task footer [data-act=dismiss]");
            await Wait(w,"!q('#modal').open&&q('#capture-sources').textContent.includes('3')");
            Console.WriteLine("三种资料检索、添加、取消修改均通过");
        }
        static async Task CheckReadingTools(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动阅读工具");
            await Click(w,"#field");
            await Click(w,"#chooser [data-option=\"8\"]");
            await Wait(w,"!q('#custom').hidden&&document.activeElement===q('#custom')");
            await Js(w,"q('#custom').value='流体力学';q('#custom').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Click(w,"#field");
            await Click(w,"#chooser [data-option=\"0\"]");
            await Wait(w,"q('#custom').hidden&&q('#field').value==='自动识别'");
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='true'");
            await Click(w,"#skill");
            await Task.Delay(320);
            await Wait(w,"q('#chooser').open&&q('#chooser').getBoundingClientRect().right<=innerWidth&&q('#chooser').getBoundingClientRect().top>=0");
            await Click(w,"#chooser [data-close]");
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='false'");
            await Task.Delay(420);
            await Click(w,"#field");
            await Wait(w,"q('#chooser').open && q('#chooser .landmark') && q('#chooser [aria-pressed=true]')===document.activeElement");
            await Task.Delay(320);
            await Wait(w,"q('#chooser').getBoundingClientRect().bottom<=innerHeight && q('#chooser').getBoundingClientRect().left>=0 && q('#chooser').scrollWidth<=q('#chooser').clientWidth");
            await Js(w,"document.activeElement.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowDown',bubbles:true}));document.activeElement.dispatchEvent(new KeyboardEvent('keydown',{key:'ArrowRight',bubbles:true}));return true;");
            await Wait(w,"document.activeElement.textContent.includes('金融')");
            await Js(w,"document.activeElement.click();return true;");
            await Wait(w,"q('#field').value==='金融' && !q('#chooser').open && q('#field').getAttribute('aria-expanded')==='false'");
            await Click(w,"#skill");
            await Wait(w,"q('#chooser').open&&q('#chooser .options').children.length===7");
            await Click(w,"#chooser [data-new]");
            await Wait(w,"q('#modal').open && q('#skill-title')");
            await Js(w,"q('#skill-title').value='报表检查';q('#skill-rules').value='明确指标口径和适用期间，列出缺少的计算条件。';click('#task [type=submit]');return true;");
            await Wait(w,"!q('#modal').open&&q('#skill').textContent.includes('报表检查')");
            await Click(w,"#capture-sources");
            await Click(w,"[data-provider=note]");
            await Js(w,"q('#doc-name').value='Investor.gov · 市盈率';q('#doc-text').value='市盈率是股价与每股收益的比值。';click('#task [type=submit]');return true;");
            await Wait(w,"!q('#modal').open&&q('#capture-sources').textContent.includes('1')");
            await Task.Delay(250);
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#skill')?.textContent.includes('报表检查')&&document.querySelector('#capture-sources').textContent.includes('1')&&document.querySelector('#field').value==='金融')")=="true",16,"重启后恢复领域、Skill 和摘录");
            await Click(w,"#skill");
            await Click(w,"#chooser [data-edit]");
            await Js(w,"q('#skill-title').value='报表核对';click('#task [type=submit]');return true;");
            await Wait(w,"q('#skill').textContent.includes('报表核对')&&!q('#modal').open");
            await Click(w,"#skill");
            await Click(w,"#chooser [data-edit]");
            await Wait(w,"q('#modal').open&&q('#remove-skill')&&q('#skill-title').value==='报表核对'");
            await Js(w,"q('#remove-skill').checked=true;click('#task [type=submit]');return true;");
            await Wait(w,"q('#skill').textContent.includes('通俗解读')&&!q('#modal').open");
            await Js(w,"click('#skill');click('#chooser [data-new]');click('#task [data-act=dismiss]');click('#skill');click('#chooser [data-new]');return true;");
            await Task.Delay(320);
            await Wait(w,"q('#modal').open&&q('#skill-title')&&q('#skill-rules')");
            await Click(w,"#task [data-act=dismiss]");
            await Click(w,"#skill");
            await Click(w,"#chooser [data-option=\"1\"]");
            await Wait(w,"q('#skill').textContent.includes('财报精读')");
            Console.WriteLine("金融领域、键盘选择、自定义 Skill 和摘录保存均通过");
            await Js(w,"const input=q('#source');input.value='市盈率反映股价与每股收益的比值。';input.dispatchEvent(new Event('input',{bubbles:true}));click('[data-act=explain]');return true;");
            await Wait(w,"q('#activity').hidden&&q('#answer .word')&&q('#answer .used-skill').textContent.includes('财报精读')",150);
            await Wait(w,"q('#answer .evidence').open&&q('#answer .finance-note')&&q('#answer .evidence').textContent.includes('Investor.gov')");
            await Click(w,"#answer .evidence>summary");
            await Wait(w,"!q('#answer .evidence').open");
            await Click(w,"#answer .evidence>summary");
            await Wait(w,"q('#answer .evidence').open&&q('#answer .evidence').textContent.includes('手动摘录')&&q('#answer [data-act=open-source]')");
            Console.WriteLine(await Js(w,"return [q('#answer .prose').textContent,q('#answer .evidence summary').textContent];"));
            await Click(w,"#ask-skill");
            await Click(w,"#chooser [data-option=\"2\"]");
            await Wait(w,"q('#ask-skill').textContent.includes('数字核对')&&q('#ask-sources').textContent.includes('1')");
            await Js(w,"const input=q('#draft');input.value='只用公式说明需要哪两个数。';input.dispatchEvent(new Event('input',{bubbles:true}));click('#send');return true;");
            await Wait(w,"q('#activity').hidden&&q('#answer .used-skill').textContent.includes('数字核对')&&q('#answer .evidence')&&q('#synthesis .cite')",150);
            await Wait(w,"q('#composer .toolbar').scrollWidth<=q('#composer .toolbar').clientWidth");
            await Until(()=>Task.FromResult(w.Storage.Current().Contains("数字核对")),8,"保存追问使用的 Skill");
            var history=w.Storage.Current();
            if(!history.Contains("财报精读")||!history.Contains("数字核对")||!history.Contains("手动摘录"))throw new Exception("缺少阅读方式或资料记录");
            Console.WriteLine("真实模型解读、来源展示、追问切换 Skill 和综合答案通过");
        }
    }
}
