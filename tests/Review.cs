using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckOffline(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动断网测试");
            await EnterText(w,"#source","光通过透镜。");
            await Js(w,"click('[data-act=explain]');click('[data-act=stop]');return true;");
            await Wait(w,"q('#activity').hidden&&q('#status').textContent.includes('已停止')&&q('#source').value==='光通过透镜。'");
            await Js(w,"q('#source').value='光通过透镜。';q('#source').dispatchEvent(new Event('input',{bubbles:true}));click('[data-act=explain]');click('[data-act=tray]');return true;");
            await Until(()=>Task.FromResult(w.IsTray),5,"请求中隐藏到托盘");
            await Until(()=>Task.FromResult(w.Browser==null),24,"请求结束后释放阅读控件");
            w.Reveal();
            await Until(()=>Task.FromResult(w.Ready&&w.Visible),20,"展开窗口");
            await Until(async()=>await Js(w,"return q('#source').value==='光通过透镜。' && !q('[data-act=explain]').disabled && q('#activity').hidden;")=="true",6,"恢复输入");
            await Click(w,"[data-act=explain]");
            await Until(async()=>await Js(w,"return !q('#notice').hidden&&q('#activity').hidden&&q('#source').value==='光通过透镜。'&&!q('[data-act=explain]').disabled;")=="true",15,"连接失败保留输入");
            await Click(w,"#notice [data-act=dismiss-notice]");
            await Wait(w,"q('#notice').hidden&&q('#source').value==='光通过透镜。'");
            Console.WriteLine("主动停止、真实连接失败、保留原文、后台请求结束后释放界面和恢复均通过");
        }
        static async Task Review(ReaderWindow w){
            var failures=new List<string>();
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"读取公开例句测试记录");
            await Wait(w,"q('#answer .prose')&&q('.cite')");
            await Js(w,"q('#draft').value='保留这个问题';q('#draft').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Js(w,"const p=q('#answer .prose');const r=document.createRange();r.selectNodeContents(p);getSelection().removeAllRanges();getSelection().addRange(r);p.dispatchEvent(new PointerEvent('pointerup',{bubbles:true}));return true;");
            await Wait(w,"!q('#explain-selected').hidden");
            await Click(w,"#explain-selected");
            if(await Js(w,"return q('#draft').value.startsWith('保留这个问题')&&q('#draft').value.includes('在这里是什么意思')&&q('#draft').value.includes(q('#answer .prose').textContent.trim());")!="true")failures.Add("选词未被正确追加至已有草稿");
            await Click(w,"[data-act=fold]");
            await Click(w,"[data-act=pickup]");
            await Js(w,"q('#source').value='新原文尚未提交';q('#source').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Click(w,"[data-act=cancel-pick]");
            await Wait(w,"q('#capture').hidden");
            await Click(w,"[data-act=tree]");
            await AwaitSide(w,true);
            await Click(w,"#bar [data-act=tree]");
            await Task.Delay(650);
            if(w.SidePosition>0){
                failures.Add("重复点击追问树入口无法收起");
                await Click(w,"#lens [data-act=close]");
                await AwaitSide(w,false);
            }
            await Click(w,"[data-act=tray]");
            await Until(()=>Task.FromResult(w.IsTray&&w.Browser==null),20,"托盘释放界面");
            w.Reveal();
            await Until(()=>Task.FromResult(w.Ready&&!HasCover(w)),20,"托盘恢复");
            if(await Js(w,"return q('#capture').hidden && !q('#answer').hidden;")!="true"){
                failures.Add("返回阅读后重启进入未提交原文");
                await Click(w,"[data-act=cancel-pick]");
            }
            if(await Js(w,"return q('.s-text').hidden;")!="true")failures.Add("综合答案的收起状态丢失");
            await Click(w,"[data-act=pickup]");
            await Wait(w,"q('#source').value==='新原文尚未提交'");
            await Click(w,"[data-act=cancel-pick]");
            await Click(w,"#bar [data-act=history]");
            await AwaitSide(w,true);
            await Click(w,"#lens [data-act=history]");
            await Task.Delay(650);
            if(w.SidePosition==0)failures.Add("点击侧栏内当前历史标签意外关闭面板");
            if(failures.Count!=0)throw new InvalidOperationException(String.Join("，",failures));
            Console.WriteLine("选词追加、阅读位置、综合答案、未提交原文、追问树与历史标签通过。");
            await Click(w,"[data-act=close]");
            await AwaitSide(w,false);
            await Js(w,"document.dispatchEvent(new KeyboardEvent('keydown',{key:'f',ctrlKey:true,bubbles:true}));return true;");
            await AwaitSide(w,true);
            await Wait(w,"document.activeElement===q('#find')");
            await Click(w,"[data-act=close]");
            await AwaitSide(w,false);
            await Task.Delay(650);
            var original=w.Storage.Current();
            var input=Path.Combine(w.Storage.Root,"input.dat");
            using(var stream=new FileStream(input,FileMode.Open,FileAccess.Write))stream.SetLength(10);
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#modal[open] h2')?.textContent.includes('输入记录'))")=="true",12,"检测输入文件损坏");
            await Click(w,"#task [type=submit]");
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('.cite'))")=="true",12,"重新打开原回答");
            if(original!=w.Storage.Current()||Directory.GetFiles(w.Storage.Root,"input-preserved-*.dat").Length!=1)
                throw new Exception("修复草稿影响了完整的阅读资料。");
            using(var keys=new Service(root,dir))
            using(var random=RandomNumberGenerator.Create()){
                var bytes=new byte[32];
                random.GetBytes(bytes);
                var secret=Convert.ToBase64String(bytes);
                keys.Configure(new Options{env=false,token=secret});
                if(keys.Config.token!=secret)throw new Exception("密钥未能保存");
                keys.Configure(new Options{env=false,erase=true});
                if(!String.IsNullOrEmpty(keys.Config.token))throw new Exception("密钥未能清除");
                using(var after=new Service(root,dir)){
                    if(!String.IsNullOrEmpty(after.Config.token))throw new Exception("密钥在重启后仍然存在");
                }
            }
            Console.WriteLine("快捷搜索、输入文件独立恢复与密钥清除通过");
        }
    }
}
