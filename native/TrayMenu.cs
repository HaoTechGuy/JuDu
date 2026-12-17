using System;
using System.Drawing;
using System.Windows.Forms;

namespace JuDu {
    internal enum ReaderMode { Reading, Badge, Tray }

    internal sealed class TrayMenu:IDisposable {
        readonly NotifyIcon icon;
        readonly ContextMenuStrip menu;
        readonly ToolStripMenuItem showBadge,hideBadge;
        internal bool Registered {get{return icon.Visible;}}
        internal ContextMenuStrip Menu {get{return menu;}}

        public TrayMenu(Icon art,Action open,Action badge,Action tray,Action quit){
            menu=new ContextMenuStrip();
            var show=new ToolStripMenuItem("打开句读",null,(s,e)=>open());
            showBadge=new ToolStripMenuItem("显示桌面悬浮按钮",null,(s,e)=>badge());
            hideBadge=new ToolStripMenuItem("隐藏到托盘",null,(s,e)=>tray());
            menu.Items.Add(show);
            menu.Items.Add(showBadge);
            menu.Items.Add(hideBadge);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出句读",null,(s,e)=>quit());
            icon=new NotifyIcon{Icon=art,Text="句读 · 单击打开，右键查看菜单",ContextMenuStrip=menu};
            icon.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)open();};
            icon.Visible=true;
        }
        public void State(ReaderMode mode) {
            showBadge.Enabled=mode!=ReaderMode.Badge;
            hideBadge.Enabled=mode!=ReaderMode.Tray;
        }
        public void Dispose(){
            icon.Visible=false;
            icon.Dispose();
            menu.Dispose();
        }
    }
}
