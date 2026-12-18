using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuDu {
    // 仅在录入控件拥有焦点时，让组合键进入当前窗口的常规按键消息。
    internal sealed class ShortcutRecorder:Control {
        [StructLayout(LayoutKind.Sequential)]
        struct InputDevice {
            public ushort page,usage;
            public uint flags;
            public IntPtr target;
        }
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices(ref InputDevice device,uint count,uint size);
        static void RecordingMode(bool enabled){
            const uint NoHotkeys=0x200,Remove=1;
            var keyboard=new InputDevice{page=1,usage=6,flags=enabled?NoHotkeys:Remove,target=IntPtr.Zero};
            if(!RegisterRawInputDevices(ref keyboard,1,(uint)Marshal.SizeOf(keyboard)))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        readonly Action<object> send;
        int session;
        Keys pending;
        public bool Listening {get{return session!=0;}}
        public ShortcutRecorder(Action<object> notify){
            send=notify;
            TabStop=false;
            AccessibleName="录入快捷键";
            SetBounds(0,0,1,1);
        }
        public void Start(int ticket){
            if(ticket<=0)throw new ArgumentException("录入编号无效。");
            Stop();
            if(!Focus())throw new InvalidOperationException("请在句读窗口中点击要修改的快捷键。");
            RecordingMode(true);
            session=ticket;
        }
        public void Stop(){
            if(!Listening)return;
            RecordingMode(false);
            int ticket=session;
            session=0;
            pending=Keys.None;
            send(new {op="shortcut-input",epoch=ticket,done=true});
        }
        protected override void OnLostFocus(EventArgs e){
            Stop();
            base.OnLostFocus(e);
        }
        protected override void OnKeyUp(KeyEventArgs e){
            if(Listening){HandleKey(e.KeyCode,false);e.Handled=true;}
            else base.OnKeyUp(e);
        }
        void HandleKey(Keys key,bool down){
            if(key==Keys.Escape||key==Keys.Tab){Stop();return;}
            if(pending!=Keys.None){
                if(!down&&key==(pending&Keys.KeyCode)){
                    send(new {op="shortcut-input",epoch=session,value=Shortcuts.Format(pending)});
                    Stop();
                }
                return;
            }
            var mods=ModifierKeys;
            if(key==Keys.ControlKey||key==Keys.ShiftKey||key==Keys.Menu){
                send(new {op="shortcut-input",epoch=session,preview=Shortcuts.Modifiers(mods).TrimEnd('+')});
                return;
            }
            if(!down)return;
            string text=Shortcuts.Format(mods|key);
            if(!Shortcuts.Supported(text)){
                string error=key==Keys.F12||key==Keys.LWin||key==Keys.RWin||text=="Alt+F4"
                    ?"这是系统保留组合，请换一组按键。":"请用 Ctrl 或 Alt 搭配字母、数字，或按功能键。";
                send(new {op="shortcut-input",epoch=session,invalid=error});
                return;
            }
            pending=mods|key;
            send(new {op="shortcut-input",epoch=session,preview=text});
        }
        public override bool PreProcessMessage(ref Message m){
            if(Listening&&m.Msg>=0x100&&m.Msg<=0x105){
                if(m.Msg==0x100||m.Msg==0x104||m.Msg==0x101||m.Msg==0x105)
                    HandleKey((Keys)m.WParam.ToInt32(),m.Msg==0x100||m.Msg==0x104);
                return true;
            }
            return base.PreProcessMessage(ref m);
        }
    }
}
