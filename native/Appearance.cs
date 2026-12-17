using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;

namespace JuDu {
    internal sealed partial class ReaderWindow {
        bool dark;

        static CoreWebView2PreferredColorScheme ColorScheme(string mode){
            switch(mode){
                case "system":return CoreWebView2PreferredColorScheme.Auto;
                case "light":return CoreWebView2PreferredColorScheme.Light;
                case "dark":return CoreWebView2PreferredColorScheme.Dark;
                default:throw new ArgumentException("请选择跟随系统、浅色或深色。");
            }
        }

        // 浏览器尚未显示时，窗口和启动画面沿用阅读页的底色。
        void ApplyPalette(){
            const string key=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            dark=prefs.theme=="dark"||(prefs.theme=="system"&&Convert.ToInt32(Registry.GetValue(key,"AppsUseLightTheme",1))==0);
            bool contrast=SystemInformation.HighContrast;
            BackColor=contrast?SystemColors.Window:dark?Color.FromArgb(23,30,33):Color.FromArgb(252,251,248);
            ForeColor=contrast?SystemColors.WindowText:dark?Color.FromArgb(219,227,228):Color.FromArgb(46,59,62);
            if(cover!=null){
                cover.BackColor=BackColor;
                cover.ForeColor=ForeColor;
                cover.Invalidate();
            }
            if(Browser!=null){
                Browser.BackColor=BackColor;
                Browser.DefaultBackgroundColor=BackColor;
            }
            if(IsHandleCreated)WindowFrame.Tint(Handle,ContainsFocus,dark);
        }
    }
}
