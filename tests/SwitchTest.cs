using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static void Choose(ContextMenuStrip menu,string text){
            var item=menu.Items.OfType<ToolStripMenuItem>().Single(a=>a.Text==text);
            if(!item.Enabled)throw new Exception("菜单不可用 "+text);
            item.PerformClick();
        }
        static async Task CheckTray(ReaderWindow w) {
            if(!w.Tray.Registered)throw new Exception("未注册通知区域图标");
            await Click(w,"[data-act=tray]");
            await Until(()=>Task.FromResult(w.IsTray&&!w.Visible&&!w.Badge.Visible),5,"叉号隐藏到托盘");
            Choose(w.Tray.Menu,"显示桌面悬浮按钮");
            await Until(()=>Task.FromResult(w.IsMini&&w.Badge.Visible&&!w.Visible),5,"托盘返回浮窗");
            Choose(w.Badge.ContextMenuStrip,"隐藏到托盘");
            await Until(()=>Task.FromResult(w.IsTray&&!w.Badge.Visible),5,"悬浮按钮隐藏到托盘");
            Choose(w.Tray.Menu,"打开句读");
            await Until(()=>Task.FromResult(w.Visible&&w.Ready&&!HasCover(w)),20,"托盘展开");
            await Wait(w,"q('#source').value==='悬浮按钮恢复检查'");
            Choose(w.Tray.Menu,"隐藏到托盘");
            await Until(()=>Task.FromResult(w.IsTray&&w.Browser==null),20,"托盘空闲释放");
            Choose(w.Tray.Menu,"打开句读");
            await Until(()=>Task.FromResult(w.Visible&&w.Ready&&!HasCover(w)),20,"托盘释放后展开");
            await Wait(w,"q('#source').value==='悬浮按钮恢复检查'");
            Console.WriteLine("通知图标、窗口关闭按钮、两套右键菜单、托盘恢复和文字保留通过");
        }
        static bool HasCover(ReaderWindow w){
            return w.Controls.Count>0&&w.Controls[0].Name=="ReaderCover"&&w.Controls[0].Visible;
        }
        static async Task CheckSwitch(ReaderWindow w){
            await Until(()=>Task.FromResult(w.IsMini&&w.Badge.Visible),8,"桌面按钮");
            int exposed=0;
            var clock=Stopwatch.StartNew();
            using(var observer=new Timer{Interval=16}){
                observer.Tick+=(s,e)=>{
                    if(w.Visible && !HasCover(w) && (!w.FlushOnClose||w.Core==null||w.Core.IsSuspended||!w.Browser.Visible))exposed++;
                };
                observer.Start();
                w.Reveal();
                await Until(()=>Task.FromResult(w.FlushOnClose&&!HasCover(w)),25,"首次可读");
                await Wait(w,"!q('#capture').hidden");
                Console.WriteLine("首次展开用时 "+clock.ElapsedMilliseconds+" ms，界面就绪前无保护的采样次数 "+exposed);
                await Js(w,"q('#source').value='悬浮按钮恢复检查';q('#source').dispatchEvent(new Event('input',{bubbles:true}));return true;");
                for(int n=0;n<6;n++){
                    await Click(w,"[data-act=mini]");
                    await Until(()=>Task.FromResult(w.IsMini&&w.Badge.Visible),5,"快速收起");
                    w.Reveal();
                    await Until(()=>Task.FromResult(w.FlushOnClose&&!HasCover(w)&&w.Visible),10,"快速恢复");
                    await Wait(w,"q('#source').value==='悬浮按钮恢复检查'");
                }
                await Click(w,"[data-act=mini]");
                await Until(()=>Task.FromResult(w.IsMini&&w.Browser==null),20,"等待阅读界面释放");
                clock.Restart();
                int before=exposed;
                w.Reveal();
                await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose&&!HasCover(w)),25,"释放后重新加载");
                await Wait(w,"q('#source').value==='悬浮按钮恢复检查'");
                Console.WriteLine("释放后展开用时 "+clock.ElapsedMilliseconds+" ms，界面就绪前无保护的采样次数 "+(exposed-before));
                await CheckTray(w);
                observer.Stop();
            }
            if(exposed!=0)throw new Exception("存在界面尚未就绪就直接显示的时段，采样次数 "+exposed);
        }
    }
}
