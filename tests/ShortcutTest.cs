using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr handle,int id,uint flags,uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr handle,int id);
        [StructLayout(LayoutKind.Explicit,Size=40)]
        struct KeyboardInput {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public ushort key;
            [FieldOffset(12)] public uint flags;
        }
        [DllImport("user32.dll",SetLastError=true)]
        static extern uint SendInput(uint count,KeyboardInput[] input,int size);

        static int HoldTestHotkey(){
            using(var handle=new Form()){
                if(!RegisterHotKey(handle.Handle,900,0x4006,(uint)Keys.F14))return 1;
                Console.WriteLine("ready");
                Console.Out.Flush();
                Console.ReadLine();
                return UnregisterHotKey(handle.Handle,900)?0:1;
            }
        }
        static Process StartHotkeyOwner(){
            return Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--hold-hotkey"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true
            });
        }
        static void ReleaseOwner(Process other){
            other.StandardInput.Close();
            if(!other.WaitForExit(4000)||other.ExitCode!=0)throw new Exception("测试程序未释放快捷键");
        }
        static int CheckRegistration(){
            var prefs=new Preferences{pickup="U",toggle="I",snip="O"};
            using(var form=new Form())
            using(var storage=new Service(root,dir))
            using(var shortcuts=new Shortcuts(form.Handle,prefs)){
                Action<Preferences> save=next=>storage.Save("preferences",Service.Json.Serialize(next));
                save(prefs);
                var original=storage.Read("preferences");
                string[] proposed={"Ctrl+Shift+F14","Ctrl+Alt+U",""};
                if(!shortcuts.Pickup||!shortcuts.Toggle||!shortcuts.Snip)throw new Exception("初始快捷键注册失败");
                using(var other=StartHotkeyOwner()){
                    if(other.StandardOutput.ReadLine()!="ready")throw new Exception("无法注册跨进程测试快捷键");
                    try{
                        var preview=shortcuts.Check(proposed,null);
                        var conflict=shortcuts.Check(proposed,save);
                        if(preview[0]==null||!preview[0].Contains("占用")||conflict[0]!=preview[0]||
                           original!=storage.Read("preferences")||shortcuts.ActionFor(1)!=1||!shortcuts.Snip)
                            throw new Exception("跨进程冲突提示或旧快捷键保护失败");
                        Console.WriteLine("另一个进程持有 Ctrl + Shift + F14，检查与保存均提示占用");
                    }finally{ReleaseOwner(other);}
                }
                var errors=shortcuts.Check(proposed,save);
                if(Array.Exists(errors,msg=>msg!=null)||shortcuts.ActionFor(1)!=2||shortcuts.Snip)
                    throw new Exception("释放后重新注册或快捷键换位失败");
                var actual=Service.Json.Deserialize<Preferences>(storage.Read("preferences"));
                if(actual.pickup!=proposed[0]||actual.toggle!=proposed[1]||actual.snip!="")throw new Exception("快捷键保存失败");
                shortcuts.Dispose();
                using(var restored=new Shortcuts(form.Handle,actual)){
                    if(!restored.Pickup||!restored.Toggle||restored.Snip)throw new Exception("重启后注册失败");
                }
            }
            Console.WriteLine("重新注册、快捷键换位、停用、加密保存和恢复通过");
            return 0;
        }
        static async Task RecordKeys(ReaderWindow w,string name,params Keys[] keys){
            w.Activate();
            if(GetForegroundWindow()!=w.Handle)SetForegroundWindow(w.Handle);
            await Until(()=>Task.FromResult(GetForegroundWindow()==w.Handle&&Control.ModifierKeys==Keys.None),5,"等待测试窗口获得前台焦点");
            await Click(w,"#pref-"+name);
            await Until(()=>Task.FromResult(w.ActiveControl is ShortcutRecorder&&w.ActiveControl.Focused&&((ShortcutRecorder)w.ActiveControl).Listening),4,"快捷键录入焦点");
            if(GetForegroundWindow()!=w.Handle||Control.ModifierKeys!=Keys.None)
                throw new Exception("测试窗口没有独占输入焦点");
            var input=new KeyboardInput[keys.Length*2];
            for(int i=0;i<keys.Length;i++){
                input[i]=new KeyboardInput{type=1,key=(ushort)keys[i]};
                input[input.Length-i-1]=new KeyboardInput{type=1,key=(ushort)keys[i],flags=2};
            }
            if(SendInput((uint)input.Length,input,40)!=input.Length)throw new Exception("无法发送测试组合键");
            await Task.Delay(240);
            Console.WriteLine(await Js(w,"return [q('#pref-"+name+"').textContent,q('#hint-"+name+"').textContent];"));
            await Wait(w,"q('#pref-"+name+"').getAttribute('aria-pressed')==='false'&&!q('#check-keys').disabled",4);
        }
        static async Task CheckShortcuts(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动设置测试");
            await Click(w,"#bar [data-act=settings]");
            await Click(w,"[data-page=keys]");
            await Wait(w,"q('#modal').open&&!q('#key-settings').hidden&&q('#model-settings').disabled&&q('#pref-pickup').textContent==='Ctrl+Alt+U'");
            await RecordKeys(w,"pickup",Keys.Escape);
            await Wait(w,"q('#modal').open&&q('#pref-pickup').textContent==='Ctrl+Alt+U'");
            await RecordKeys(w,"pickup",Keys.ControlKey,Keys.Menu,Keys.I);
            await Wait(w,"q('#hint-pickup').textContent.includes('重复')&&q('#task [type=submit]').disabled");
            using(var other=StartHotkeyOwner()){
                if(await other.StandardOutput.ReadLineAsync()!="ready")throw new Exception("另一个进程无法注册测试快捷键");
                try{
                    await RecordKeys(w,"pickup",Keys.ControlKey,Keys.ShiftKey,Keys.F14);
                    await Wait(w,"q('#hint-pickup').textContent.includes('占用')&&q('#task [type=submit]').disabled");
                }finally{ReleaseOwner(other);}
            }
            using(var owner=new Form()){
                await Click(w,"#check-keys");
                await Wait(w,"!q('#task [type=submit]').disabled&&q('#hint-pickup').textContent.includes('可以使用')");
                if(!RegisterHotKey(owner.Handle,901,0x4006,(uint)Keys.F14))throw new Exception("检查后未释放快捷键");
                try{
                    await Click(w,"#task [type=submit]");
                    await Wait(w,"q('#modal').open&&q('#hint-pickup').textContent.includes('占用')");
                    if(!w.PickupKey||RegisterHotKey(owner.Handle,902,0x4003,(uint)Keys.U))throw new Exception("旧快捷键已被释放");
                }finally{UnregisterHotKey(owner.Handle,901);}
                await RecordKeys(w,"pickup",Keys.ControlKey,Keys.ShiftKey,Keys.D8);
                await Wait(w,"q('#pref-pickup').textContent==='Ctrl+Shift+8'&&!q('#task [type=submit]').disabled");
                await Click(w,"#clear-snip");
                await Wait(w,"!q('#task [type=submit]').disabled&&q('#clear-snip').disabled");
                await Click(w,"#task [type=submit]");
                await Wait(w,"!q('#modal').open&&q('#keys').textContent.includes('Ctrl + Shift + 8')");
                using(var storage=new Service(root,dir)){
                    var persisted=Service.Json.Deserialize<Preferences>(storage.Read("preferences"));
                    if(persisted.pickup!="Ctrl+Shift+8"||persisted.toggle!="Ctrl+Alt+I"||persisted.snip!="")
                        throw new Exception("加密保存的快捷键与界面不一致");
                }
                if(RegisterHotKey(owner.Handle,903,0x4006,(uint)Keys.D8))throw new Exception("新快捷键未注册");
                if(!RegisterHotKey(owner.Handle,904,0x4003,(uint)Keys.U))throw new Exception("保存后旧快捷键仍然占用");
                UnregisterHotKey(owner.Handle,904);
            }
            w.Core.Reload();
            await Until(async()=>await w.Core.ExecuteScriptAsync("Boolean(document.querySelector('#keys')?.textContent.includes('Ctrl + Shift + 8'))")=="true",15,"重载后保留设置");
            await DragEdge(w,"se",-200,-320);
            await Click(w,"#capture [data-act=shortcuts]");
            await Wait(w,"q('#settings-tabs')&&!q('#key-settings').hidden&&q('#clear-snip').disabled");
            await Wait(w,"q('#modal').scrollWidth<=q('#modal').clientWidth+1&&q('#key-settings').scrollWidth<=q('#key-settings').clientWidth+1&&q('#task footer').getBoundingClientRect().bottom<=innerHeight");
            await Click(w,"#default-keys");
            await Wait(w,"q('#pref-snip').textContent==='Ctrl+Alt+S'");
            await Click(w,"#task [data-act=dismiss]");
            await Wait(w,"!q('#modal').open&&q('#keys').textContent.includes('Ctrl + Shift + 8')");
            Console.WriteLine("快捷键录入、冲突检查、保存、取消和窄窗口通过");
        }
    }
}
