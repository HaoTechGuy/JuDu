using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task MeasureContrast(ReaderWindow w,string area){
            await Task.Delay(350);
            string script=File.ReadAllText(Path.Combine("tests","contrast.js"));
            string result=await w.Core.ExecuteScriptAsync(script);
            if(result=="null")throw new Exception("未能测量 "+area);
            var text=Service.Json.Deserialize<string>(result);
            Console.WriteLine(area+" "+text);
            if(!text.StartsWith("通过"))throw new Exception("对比度检查失败 "+area);
        }
        static async Task ChooseTheme(ReaderWindow w,string value,string expected){
            await Click(w,"#bar [data-act=settings]");
            await Wait(w,"q('#modal').open&&q('.appearance')");
            await Wait(w,"q('.appearance').scrollWidth<=q('.appearance').clientWidth");
            await Click(w,".appearance [data-mode="+value+"]");
            await Wait(w,"q('.appearance [aria-pressed=true]').dataset.mode==='"+value+"'&&getComputedStyle(document.documentElement).colorScheme==='"+expected+"'");
            await MeasureContrast(w,"模型设置");
            await Click(w,"#modal [data-act=dismiss]");
            await Wait(w,"!q('#modal').open");
            var color=w.Browser.DefaultBackgroundColor;
            string css=String.Format("rgb({0}, {1}, {2})",color.R,color.G,color.B);
            if(w.BackColor.ToArgb()!=color.ToArgb()||await Js(w,"return getComputedStyle(q('#reader')).backgroundColor;")!="\""+css+"\"")
                throw new Exception("启动与正文底色不一致 "+css);
            using(var stored=new Service(root,dir)){
                if(Service.Json.Deserialize<Preferences>(stored.Read("preferences")).theme!=value)
                    throw new Exception("没有保存外观选择");
            }
        }
        static async Task CheckAppearance(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动外观检查");
            await Wait(w,"q('#answer [data-act=read-original]')&&q('#synthesis .cite')");
            var system=Service.Json.Deserialize<string>(await Js(w,"return getComputedStyle(document.documentElement).colorScheme;"));
            Console.WriteLine("系统外观 "+system);
            await Click(w,"#answer [data-act=read-original]");
            foreach(string mode in new[]{"light","dark"}){
                await ChooseTheme(w,mode,mode);
                await MeasureContrast(w,"阅读页与事实来源");
                await Click(w,"#answer .word");
                await Wait(w,"!q('#meaning').hidden");
                await MeasureContrast(w,"选词与解释");
                await Click(w,"#meaning [data-act=dismiss-term]");
                await Click(w,"#more");
                await MeasureContrast(w,"更多菜单");
                await Click(w,"#ask-sources");
                await MeasureContrast(w,"资料");
                await Click(w,"#task [data-act=dismiss]");
                await Click(w,"#bar [data-act=history]");
                await AwaitSide(w,true);
                await MeasureContrast(w,"历史");
                await Click(w,"#lens [data-act=tree]");
                await Wait(w,"q('#graph[data-ready=true] .node.hot text')&&q('#graph .edgeLabel text')",16);
                await MeasureContrast(w,"追问树");
                await Click(w,"#lens [data-act=close]");
                await AwaitSide(w,false);
                await Click(w,"[data-act=pickup]");
                await Wait(w,"!q('#capture').hidden");
                await MeasureContrast(w,"取词页");
                foreach(var selector in new[]{"#field","#skill"}){
                    await Click(w,selector);
                    await Wait(w,"q('#chooser').open");
                    await MeasureContrast(w,selector);
                    await Click(w,"#chooser [data-close]");
                }
                await Click(w,"[data-act=cancel-pick]");
                await Wait(w,"q('#capture').hidden");
                await Click(w,"#bar [data-act=mini]");
                await Until(()=>Task.FromResult(w.IsMini),5,"收起阅读窗");
                if(mode=="light")await Until(()=>Task.FromResult(w.Browser==null),22,"空闲释放后保留手动外观");
                w.Reveal();
                await Until(()=>Task.FromResult(w.Ready&&w.Visible),20,"恢复窗口");
                await Wait(w,"getComputedStyle(document.documentElement).colorScheme==='"+mode+"'");
            }
            await ChooseTheme(w,"system",system);
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='true'");
            await MeasureContrast(w,"宽屏原文与解读");
            Console.WriteLine("切换外观、加密保存、关闭设置与恢复阅读通过");
        }
    }
}
