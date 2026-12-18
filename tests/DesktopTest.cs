using System;
using System.IO;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace JuDu {
    internal static partial class DesktopTest {
        static string root,dir;
        static bool migration,badge,switching,drawer,review,offline,online,maximize,readingTools,lookup,sizing,interaction,appearance,profile;
        static int result=1;
        static bool pictureTest,regionTest,imageDraft,localOnly,sources,hotkeys,settingsLayout,readingSpeed,readingFlow,treeTest,inlineTest,webSearch,webHistory;
        [STAThread]
        static int Main(string[] args){
            Console.OutputEncoding=new System.Text.UTF8Encoding(false);
            if(args.Length==1&&args[0]=="--hold-hotkey")return HoldTestHotkey();
            if(args.Length>0 && args[0]=="editor")return Editor();
            if(args.Length==1&&args[0]=="editor-selection")return SelectionEditor();
            if(args.Length==1&&args[0]=="--selection")return CheckSelections();
            root=Path.GetFullPath(Path.Combine("obj","desktop-"+Guid.NewGuid().ToString("N")));
            dir=Boot.Extract(root);
            if(args.Length==1&&args[0]=="--resource-speed")return CheckResourceSpeed();
            if(args.Length==1&&args[0]=="--shortcut-registration")return CheckRegistration();
            if(args.Length==1&&args[0]=="--accuracy"){
                CheckAccuracy().GetAwaiter().GetResult();
                return 0;
            }
            migration=args.Length==2&&args[0]=="--migrate";
            badge=args.Length==1&&args[0]=="--badge";
            switching=args.Length==1&&args[0]=="--switch";
            drawer=args.Length==1&&args[0]=="--drawer";
            maximize=args.Length>=1&&args[0]=="--maximize";
            review=args.Length==2&&args[0]=="--review";
            offline=args.Length==1&&args[0]=="--offline";
            readingTools=args.Length==1&&args[0]=="--reading-tools";
            lookup=args.Length==1&&args[0]=="--lookup";
            sizing=args.Length==1&&args[0]=="--sizing";
            interaction=args.Length==2&&args[0]=="--interaction";
            appearance=args.Length==2&&args[0]=="--appearance";
            profile=args.Length==2&&args[0]=="--profile";
            pictureTest=args.Length==1&&args[0]=="--picture";
            localOnly=args.Length==1&&args[0]=="--local-ocr";
            regionTest=args.Length==1&&args[0]=="--region";
            imageDraft=args.Length==2&&args[0]=="--image-draft";
            sources=args.Length==2&&args[0]=="--sources";
            hotkeys=args.Length==1&&args[0]=="--shortcuts";
            settingsLayout=args.Length==1&&args[0]=="--settings-layout";
            readingSpeed=args.Length==2&&args[0]=="--reading-speed";
            readingFlow=args.Length==2&&args[0]=="--reading-flow";
            treeTest=args.Length==2&&args[0]=="--tree";
            inlineTest=args.Length==1&&args[0]=="--inline";
            webSearch=args.Length==1&&args[0]=="--web-search";
            webHistory=args.Length==2&&args[0]=="--web-history";
            if(interaction||appearance||profile||imageDraft||sources||readingSpeed||readingFlow||treeTest||webHistory){
                var folder=Path.Combine(root,"data","v2");
                Directory.CreateDirectory(folder);
                File.Copy(args[1],Path.Combine(folder,"workspace.dat"));
            }
            online=args.Length==2&&args[0]=="--public-examples"&&args[1]=="--allow-four-requests";
            if(migration||review||(maximize&&args.Length==2)) {
                Directory.CreateDirectory(Path.Combine(root,"data"));
                File.Copy(args[1],Path.Combine(root,"data","library.dat"));
            }
            return Run();
        }
        static int Editor(){
            using(var form=new Form())
            using(var box=new RichTextBox()){
                form.ShowInTaskbar=false;
                form.Opacity=0;
                form.Controls.Add(box);
                box.Text="阅读材料：训练时，优化器根据梯度调整模型参数。其余文字";
                form.Shown+=(s,e)=>{
                    box.Select(5,"训练时，优化器根据梯度调整模型参数。".Length);
                    Console.WriteLine(box.Handle.ToInt64());
                    Console.Out.Flush();
                };
                var timer=new Timer{Interval=20000};
                timer.Tick+=(s,e)=>form.Close();
                timer.Start();
                Application.Run(form);
            }
            return 0;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Run(){
            CoreWebView2Environment.SetLoaderDllFolderPath(dir);
            using(var settings=new Service(root,dir)){
                var prefs=new Preferences{pickup="U",toggle="I",snip="O"};
                if(settingsLayout){prefs.width=480;prefs.height=530;prefs.theme="dark";}
                settings.Save("preferences",Service.Json.Serialize(prefs));
                if(pictureTest)settings.Configure(new Options{provider="custom",url="http://127.0.0.1:18274/v1",model="judu-vision",vision="judu-vision",env=false,schema=true});
                if(offline)settings.Configure(new Options{provider="custom",url="http://127.0.0.1:0/v1",model="qwen-local",env=false});
                if(readingTools||interaction||profile||inlineTest||webSearch)settings.Configure(new Options{provider="custom",url="http://127.0.0.1:18273/v1",model="qwen-local",env=false,schema=true});
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using(var win=new ReaderWindow(root,dir,badge||switching,false,online?PublicTestSettings():null)) {
                win.Opacity=0;
                win.ShowInTaskbar=false;
                win.StartupFailed+=ex=>Console.Error.WriteLine(ex);
                win.Shown+=async(s,e)=>{
                    try {
                        if(maximize)await CheckMaximized(win);
                        else if(pictureTest||localOnly)await CheckPicture(win);
                        else if(imageDraft)await CheckImageDraft(win);
                        else if(sources)await CheckSources(win);
                        else if(hotkeys)await CheckShortcuts(win);
                        else if(settingsLayout)await CheckSettingsLayout(win);
                        else if(readingSpeed)await CheckReadingSpeed(win);
                        else if(readingFlow)await CheckReadingFlow(win);
                        else if(treeTest)await CheckQuestionTree(win);
                        else if(inlineTest)await CheckInline(win);
                        else if(webSearch)await CheckWebSearch(win);
                        else if(webHistory)await CheckWebHistory(win);
                        else if(regionTest)await CheckRegion(win);
                        else if(appearance)await CheckAppearance(win);
                        else if(profile)await CheckProfile(win);
                        else if(sizing)await CheckSizing(win);
                        else if(interaction)await CheckInteraction(win);
                        else if(readingTools)await CheckReadingTools(win);
                        else if(lookup)await CheckLookup(win);
                        else if(online)await CheckPublicExamples(win);
                        else if(offline)await CheckOffline(win);
                        else if(review)await Review(win);
                        else if(drawer)await CheckDrawer(win);
                        else if(switching)await CheckSwitch(win);
                        else if(badge)await CheckBadge(win);
                        else if(migration)await CheckMigration(win);
                        else await Check(win);
                        Console.WriteLine("桌面检查通过");
                        result=0;
                    }catch(Exception ex){Console.Error.WriteLine(ex);}
                    finally{win.FlushOnClose=false;win.Close();}
                };
                Application.Run(win);
            }
            return result;
        }
        static async Task Until(Func<Task<bool>> fn,int seconds,string what) {
            var time=Stopwatch.StartNew();
            while(!await fn()){
                if(time.Elapsed.TotalSeconds>seconds)throw new Exception("超时 "+what);
                await Task.Delay(180);
            }
        }
        static async Task<string> Js(ReaderWindow w,string code) {
            var value=await w.Core.ExecuteScriptAsync("(()=>{const q=s=>document.querySelector(s);const click=s=>q(s).click();"+code+"})()");
            if(value=="null")throw new Exception("页面操作失败 "+code);
            return value;
        }
        static async Task Wait(ReaderWindow w,string predicate,int seconds=10){
            await Until(async()=>{
                var text=await Js(w,"return q('#notice').hidden&&(!q('#dialog-error')||q('#dialog-error').hidden)?Boolean("+predicate+"):q('#notice').textContent+(q('#dialog-error')?.textContent||'')");
                if(text!="true"&&text!="false")throw new Exception("页面提示 "+text);
                return text=="true";
            },seconds,predicate);
        }
        static async Task Click(ReaderWindow w,string selector) {
            await Js(w,"click('"+selector+"');return true;");
        }
        static async Task CheckMigration(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"首次迁移");
            var old=w.Storage;
            var source=Path.Combine(root,"data","library.dat");
            var before=File.ReadAllBytes(source);
            if(!old.HasWorkspace)throw new Exception("缺少新版目录");
            var original=old.Current();
            await Wait(w,"q('.cite') && !q('#synthesis').hidden");
            await Click(w,"[data-act=topics]");
            await Click(w,"[data-act=rename]");
            await Js(w,"q('#newname').value='恢复副本测试';return true;");
            await Click(w,"#task [type=submit]");
            await Wait(w,"q('#subject').textContent.includes('恢复副本测试')");
            if(!old.HasPrevious||old.Previous()!=original)throw new Exception("上一次保存的副本不完整");
            var saved=Path.Combine(old.Root,"workspace.dat");
            var bytes=File.ReadAllBytes(saved);
            if(System.Text.Encoding.UTF8.GetString(bytes).Contains("恢复副本测试"))throw new Exception("主题未加密");
            // 在独立测试目录中重现写入不完整的文件。
            using(var stream=new FileStream(saved,FileMode.Open,FileAccess.Write)){stream.SetLength(bytes.Length/2);}
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#modal[open] #task'))")=="true",10,"检测记录损坏");
            await Click(w,"#task [type=submit]");
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('.cite'))")=="true",10,"读取恢复记录");
            if(old.Current()!=original||!System.Linq.Enumerable.SequenceEqual(before,File.ReadAllBytes(source)))throw new Exception("恢复后内容不一致");
            Console.WriteLine("旧版记录迁移、密文检查、截断数据检测与完整恢复通过");
        }
        static long Memory(ReaderWindow w) {
            long total=Process.GetCurrentProcess().WorkingSet64;
            foreach(var info in w.Core.Environment.GetProcessInfos()){
                using(var p=Process.GetProcessById(info.ProcessId))total+=p.WorkingSet64;
            }
            return total/(1024*1024);
        }
        static async Task Check(ReaderWindow w) {
            await Until(()=>Task.FromResult(w.Ready),25,"启动");
            await Wait(w,"!q('#capture').hidden");
            Console.WriteLine("WebView2 已启动，测试快捷键 U "+w.PickupKey+"，I "+w.WindowKey);
            if(!w.PickupKey||!w.WindowKey)throw new Exception("系统快捷键不可用");
            await Click(w,"#capture [data-act=shortcuts]");
            await RecordKeys(w,"pickup",Keys.ControlKey,Keys.Menu,Keys.Y);
            await Wait(w,"!q('#task [type=submit]').disabled&&q('#pref-pickup').textContent.includes('Y')");
            await Click(w,"#task [type=submit]");
            await Wait(w,"q('#keys').textContent.includes('Alt + Y')");
            var info=new ProcessStartInfo(Application.ExecutablePath,"editor"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true
            };
            using(var editor=Process.Start(info)){
                var handle=new IntPtr(long.Parse(await editor.StandardOutput.ReadLineAsync()));
                var actual=await Task.Run(()=>ReaderWindow.Selection(handle));
                if(!editor.HasExited)editor.Kill();
                if(actual!="训练时，优化器根据梯度调整模型参数。")throw new Exception("选中文字不匹配 "+actual);
                Console.WriteLine("已读到原生选区 "+actual);
            }
            await Click(w,"[data-act=settings]");
            await Wait(w,"q('#provider').value==='deepinfer'&&!q('#key').value&&q('#url').value==='https://token.pjlab.org.cn/v1'&&q('#models').value==='deepseek-v4.1-flash'&&q('#models').options.length===5");
            await Js(w,"q('#provider').value='deepseek';q('#provider').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Wait(w,"q('#url').value==='https://api.deepseek.com'&&q('[data-act=keys]').hidden");
            await Js(w,"q('#provider').value='deepinfer';q('#provider').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Wait(w,"!q('#key').value&&!q('[data-act=keys]').hidden&&q('#env-name').textContent.includes('DEEPINFER_API_KEY')");
            await Js(w,"q('#provider').value='custom';q('#provider').dispatchEvent(new Event('input',{bubbles:true}));q('#url').value='http://127.0.0.1:18273/v1';q('#url').dispatchEvent(new Event('input',{bubbles:true}));q('#format').value='schema';return !q('#env').checked;");
            await Wait(w,"!q('#env').checked");
            await Click(w,"[data-act=models]");
            await Wait(w,"q('#model').value==='qwen-local'");
            await Click(w,"[data-act=test]");
            await Wait(w,"q('#test-result').textContent.includes('已连接')",65);
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open");
            await Js(w,"q('#field').value='人工智能';q('#field').dispatchEvent(new Event('input',{bubbles:true}));q('#source').value='训练时，优化器根据梯度调整模型参数。';q('#source').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Click(w,"[data-act=explain]");
            await Wait(w,"!q('#answer').hidden&&q('#answer .word')&&!q('#activity').offsetWidth",150);
            Console.WriteLine("已解读 "+await Js(w,"return q('#answer .prose').textContent;"));
            await Click(w,"#answer .word");
            await Wait(w,"!q('#meaning').hidden&&q('#answer .quote')&&q('#meaning .meaning-text').textContent.length>0");
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Wait(w,"q('#meaning').hidden&&q('#answer .quote')");
            await Click(w,"#answer .word");
            await Wait(w,"!q('#meaning').hidden");
            await Js(w,"q('#draft').value='请用一个例子解释它在这句话中的作用。';q('#draft').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Click(w,"#send");
            await Wait(w,"!q('#partial').hidden && q('#partial').textContent.length>0",145);
            await Wait(w,"!q('#draft').value && q('#dock').offsetHeight && q('#answer').offsetHeight && q('#answer #sent-question').textContent==='请用一个例子解释它在这句话中的作用。'");
            Console.WriteLine("已收到实时回答片段");
            await Wait(w,"!q('#synthesis').hidden&&q('#activity').hidden",150);
            Console.WriteLine("已生成综合答案 "+await Js(w,"return q('#synthesis .s-text').textContent;"));
            await Click(w,"[data-act=history]");
            await Wait(w,"q('.entry')");
            await Js(w,"q('#find').value='优化器';q('#find').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Task.Delay(250);
            await Wait(w,"q('.entry')");
            await Click(w,"[data-act=path]");
            await Wait(w,"q('.step')");
            await Click(w,"[data-act=tree]");
            await Wait(w,"q('#graph[data-ready=true] .node.hot')",20);
            await Wait(w,"q('#graph .edgeLabel').textContent!==null");
            await Click(w,"[data-act=close]");
            var initialMemory=Memory(w);
            await Click(w,"[data-act=mini]");
            await Until(()=>Task.FromResult(w.IsMini),5,"收起");
            await Task.Delay(1800);
            Console.WriteLine("进程组工作集（MiB）：展开 "+initialMemory+"，收起 "+Memory(w)+"，挂起 "+w.Core.IsSuspended);
            if(!w.Core.IsSuspended)throw new Exception("窗口收起后未挂起");
            var ids=new System.Collections.Generic.List<int>();
            foreach(var proc in w.Core.Environment.GetProcessInfos())ids.Add(proc.ProcessId);
            await Until(()=>Task.FromResult(w.Browser==null),17,"释放阅读界面");
            await Task.Delay(2600);
            var measured=Process.GetCurrentProcess().WorkingSet64;
            foreach(var process in Process.GetProcesses())using(process){
                if(ids.Contains(process.Id)&&!process.HasExited)measured+=process.WorkingSet64;
            }
            Console.WriteLine("收起并释放阅读界面后的进程组工作集（MiB） "+measured/(1024*1024));
            var resume=Stopwatch.StartNew();
            w.Reveal();
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),20,"重新加载阅读界面");
            await Wait(w,"q('.cite')");
            Console.WriteLine("恢复耗时（毫秒） "+resume.ElapsedMilliseconds);
            var store=new Service(root,dir);
            if(!store.Storage.Current().Contains("训练时")||store.Config.model!="qwen-local")throw new Exception("读取本机记录失败");
            await Click(w,"[data-act=topics]");
            await Click(w,"[data-act=archive]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"q('.saved') && !q('#capture').hidden");
            await Click(w,"[data-act=star]");
            await Wait(w,"q('.starred')");
            await Click(w,"[data-act=delete]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"q('[data-act=undelete]')");
            await Click(w,"[data-act=undelete]");
            await Wait(w,"q('.saved')");
            await Click(w,".saved");
            await Wait(w,"q('.cite')&&!q('#synthesis').hidden");
            await Task.Delay(750);
            int writes=w.Storage.Journals,cold=w.Storage.Snapshots;
            long bytes=w.Storage.BytesWritten;
            await Js(w,"for(const c of '请用一个更具体的生活例子来解释这句话。'){q('#draft').value+=c;q('#draft').dispatchEvent(new Event('input',{bubbles:true}))}return true;");
            await Task.Delay(900);
            Console.WriteLine("连续输入写入 "+(w.Storage.Journals-writes)+" 次，字节 "+(w.Storage.BytesWritten-bytes)+"，完整快照 "+(w.Storage.Snapshots-cold));
            if(w.Storage.Journals!=writes+1||w.Storage.Snapshots!=cold)throw new Exception("草稿写入次数异常");
            w.Core.Reload();
            await Task.Delay(700);
            await Wait(w,"q('#draft')&&q('#draft').value.endsWith('来解释这句话。')&&q('.cite')");
            await Click(w,"[data-act=topics]");
            await Click(w,"[data-act=rename]");
            await Js(w,"q('#newname').value='梯度的方向';return true;");
            await Click(w,"#task [type=submit]");
            await Wait(w,"q('#subject').textContent.includes('梯度的方向')");
            await Click(w,"[data-act=close]");
            await Click(w,"#send");
            await Wait(w,"!q('#activity').hidden");
            await Task.Delay(700);
            await Click(w,"[data-act=stop]");
            await Until(async()=>await Js(w,"return q('#activity').hidden && q('#draft').value.endsWith('来解释这句话。');")=="true",8,"取消并保留问题");
            Console.WriteLine("取消、草稿和主题管理通过");
            Console.WriteLine("追问树、加密记录、收起和重新打开主题通过");
        }
    }
}
