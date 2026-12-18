using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuDu {
    internal sealed class Shortcuts:IDisposable {
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool UnregisterHotKey(IntPtr h,int id);
        readonly IntPtr handle;
        readonly Preferences prefs;
        static readonly string[] names={"拾取选中文字","唤出或收起窗口","截图读图"};
        static readonly Dictionary<string,Keys> supported=BuildKeys();
        int[] active=new int[3];
        string[] values;
        public bool Pickup {get{return active[0]!=0;}}
        public bool Toggle {get{return active[1]!=0;}}
        public bool Snip {get{return active[2]!=0;}}
        public int ActionFor(int id){return id==0?0:Array.IndexOf(active,id)+1;}

        public static string Modifiers(Keys keys){
            return ((keys&Keys.Control)!=0?"Ctrl+":"")+((keys&Keys.Alt)!=0?"Alt+":"")+((keys&Keys.Shift)!=0?"Shift+":"");
        }
        public static string Format(Keys keys){
            Keys key=keys&Keys.KeyCode;
            var main=key>=Keys.D0&&key<=Keys.D9?((int)key-(int)Keys.D0).ToString():key.ToString();
            return Modifiers(keys)+main;
        }
        static Dictionary<string,Keys> BuildKeys(){
            var map=new Dictionary<string,Keys>();
            for(int m=0;m<=7;m++){
                var mods=((m&1)!=0?Keys.Alt:0)|((m&2)!=0?Keys.Control:0)|((m&4)!=0?Keys.Shift:0);
                for(Keys key=Keys.D0;key<=Keys.F24;key++){
                    bool function=key>=Keys.F1&&key<=Keys.F24&&key!=Keys.F12;
                    bool normal=key>=Keys.A&&key<=Keys.Z||key>=Keys.D0&&key<=Keys.D9;
                    if(!function&&(!normal||(m&3)==0))continue;
                    var chord=mods|key;
                    if(chord==(Keys.Alt|Keys.F4))continue;
                    map.Add(Format(chord),chord);
                }
            }
            return map;
        }
        public static bool Supported(string value){return supported.ContainsKey(value);}
        static string Upgrade(string old){
            return old.Length==1&&old[0]>='A'&&old[0]<='Z'?"Ctrl+Alt+"+old:old;
        }
        public Shortcuts(IntPtr h,Preferences settings){
            handle=h;
            prefs=settings;
            values=new[]{Upgrade(prefs.pickup),Upgrade(prefs.toggle),Upgrade(prefs.snip)};
            prefs.SetKeys(values);
            for(int i=0;i<values.Length;i++){
                var key=values[i];
                if(key!=""&&Array.IndexOf(values,key)==i&&Reserve(key,i+1)==null)active[i]=i+1;
            }
        }
        string Reserve(string value,int id){
            Keys keys;
            if(!supported.TryGetValue(value,out keys))return "请使用 Ctrl 或 Alt 搭配字母、数字，或选择功能键。";
            uint mods=0x4000;
            if((keys&Keys.Control)!=0)mods|=2;
            if((keys&Keys.Alt)!=0)mods|=1;
            if((keys&Keys.Shift)!=0)mods|=4;
            if(RegisterHotKey(handle,id,mods,(uint)(keys&Keys.KeyCode)))return null;
            int error=Marshal.GetLastWin32Error();
            if(error==1409)return "系统或其他应用已占用，请换一组按键。";
            return "Windows 无法注册这组按键（错误 "+error+"）。";
        }
        void Release(int id){
            if(id!=0&&!UnregisterHotKey(handle,id))throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        // 检查和保存共用 Windows 注册结果。旧组合保留到新组合全部可用并写入成功。
        public string[] Check(string[] next,Action<Preferences> save){
            if(next==null||next.Length!=3)throw new ArgumentException("缺少快捷键设置。");
            var errors=new string[3];
            var pending=new int[3];
            var acquired=new List<int>();
            try{
                for(int i=0;i<next.Length;i++){
                    if(next[i]=="")continue;
                    int other=Array.IndexOf(next,next[i]);
                    if(other==i)other=Array.IndexOf(next,next[i],i+1);
                    if(other>=0){errors[i]="与「"+names[other]+"」重复。";continue;}
                    int current=Array.IndexOf(values,next[i]);
                    if(current>=0&&active[current]!=0){pending[i]=active[current];continue;}
                    int id=1;
                    while(Array.IndexOf(active,id)>=0||acquired.Contains(id))id++;
                    errors[i]=Reserve(next[i],id);
                    if(errors[i]==null){pending[i]=id;acquired.Add(id);}
                }
                if(save!=null&&!Array.Exists(errors,e=>e!=null)){
                    save(prefs.WithKeys(next));
                    var previous=active;
                    active=pending;
                    values=next;
                    prefs.SetKeys(next);
                    acquired.Clear();
                    foreach(int id in previous)if(id!=0&&Array.IndexOf(active,id)<0)Release(id);
                }
                return errors;
            }finally{foreach(int id in acquired)Release(id);}
        }
        public void Dispose(){
            foreach(int id in active)Release(id);
            Array.Clear(active,0,active.Length);
        }
    }
}
