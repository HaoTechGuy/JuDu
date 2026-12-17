using System;
using System.Runtime.InteropServices;

namespace JuDu {
    internal sealed class Preferences {
        public string pickup {get;set;}
        public string toggle {get;set;}
        public string theme {get;set;}
        public int right {get;set;}
        public int top {get;set;}
        public bool located {get;set;}
        public int width {get;set;}
        public int height {get;set;}
        public int badgeRight {get;set;}
        public int badgeTop {get;set;}
        public bool badgePlaced {get;set;}
        public Preferences(){pickup="J";toggle="K";theme="system";}

        public static string Letter(string key){
            if(String.IsNullOrEmpty(key)||key.Length!=1||key[0]<'A'||key[0]>'Z')throw new ArgumentException("快捷键必须使用 A 至 Z 的字母。");
            return key;
        }
    }

    internal sealed class Shortcuts:IDisposable {
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr h,int id);
        readonly IntPtr handle;
        public bool Pickup {get;private set;}
        public bool Toggle {get;private set;}
        public Shortcuts(IntPtr h,Preferences prefs){handle=h;Bind(prefs.pickup,prefs.toggle);}
        void Bind(string first,string second){
            Pickup=RegisterHotKey(handle,1,0x4003,Preferences.Letter(first)[0]);
            Toggle=RegisterHotKey(handle,2,0x4003,Preferences.Letter(second)[0]);
        }
        public void Change(Preferences prefs,string first,string second){
            Preferences.Letter(first);Preferences.Letter(second);
            if(first==second)throw new ArgumentException("两个快捷键需要使用不同字母。");
            Dispose();
            Bind(first,second);
            if(!Pickup||!Toggle){
                var conflict=Pickup?second:first;
                Dispose();
                Bind(prefs.pickup,prefs.toggle);
                throw new ArgumentException("Ctrl + Alt + "+conflict+" 正被占用，请选择其他字母。");
            }
            prefs.pickup=first;prefs.toggle=second;
        }
        public void Dispose(){
            if(Pickup)UnregisterHotKey(handle,1);
            if(Toggle)UnregisterHotKey(handle,2);
            Pickup=Toggle=false;
        }
    }
}
