using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuDu {
    internal sealed class BadgeArt : IDisposable {
        readonly Bitmap mark, shadow;
        public BadgeArt(string assets) {
            mark=new Bitmap(Path.Combine(assets,"brand","judu.png"));
            shadow=new Bitmap(Path.Combine(assets,"brand","backdrop.png"));
        }
        public Bitmap Render(int size, bool hover, bool pressed) {
            var image=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
            float zoom=pressed?0.955f:hover?1.035f:1f;
            float side=size*zoom;
            float x=(size-side)/2f;
            float y=x+(pressed?1f:hover?-1f:0f)*size/64f;
            using(var g=Graphics.FromImage(image)) {
                g.Clear(Color.Transparent);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.CompositingQuality=CompositingQuality.HighQuality;
                g.DrawImage(shadow,x,y,side,side);
                g.DrawImage(mark,x+side*.1f,y+side*.1f,side*.8f,side*.8f);
            }
            return image;
        }
        public void Dispose(){ mark.Dispose();shadow.Dispose(); }
    }

    // 透明度由每个像素决定，窗口外沿和阴影不使用区域裁切。
    internal sealed class FloatingBadge : Form {
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {
            public byte Operation,Flags,Opacity,Alpha;
        }
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool UpdateLayeredWindow(IntPtr window,IntPtr screen,ref Point position,ref Size dimensions,
            IntPtr source,ref Point origin,uint key,ref Blend blend,int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window,IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);

        const int Layered=0x00080000,ToolWindow=0x00000080,NoActivate=0x08000000;
        readonly ToolTip tip=new ToolTip{ShowAlways=true,InitialDelay=430,ReshowDelay=150,AutoPopDelay=5000};
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly BadgeArt art;
        readonly Action open;
        readonly Action<Point> placed;
        Bitmap current;
        Point grabAt,starting;
        bool moved,pressed,hover;

        protected override bool ShowWithoutActivation{get{return true;}}
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                cp.ExStyle|=Layered|ToolWindow|NoActivate;
                return cp;
            }
        }
        public FloatingBadge(string assets,Action openWindow,Action toTray,Action quit,Action<Point> positionChanged) {
            art=new BadgeArt(assets);
            open=openWindow;
            placed=positionChanged;
            Text="句读";
            AccessibleName="打开句读";
            AccessibleRole=AccessibleRole.PushButton;
            FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;
            TopMost=true;
            ShowInTaskbar=false;
            Cursor=Cursors.Hand;
            menu.Items.Add("打开句读",null,(s,e)=>open());
            menu.Items.Add("隐藏到托盘",null,(s,e)=>toTray());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出句读",null,(s,e)=>quit());
            ContextMenuStrip=menu;
        }
        internal static int Inset(int size){return (int)Math.Round(size*.1d);}
        public Point AnchorPoint{
            get{
                int pad=Inset(Width);
                return new Point(Right-pad,Top+pad);
            }
        }
        public void Present(Point anchor,string shortcut) {
            pressed=moved=hover=false;
            Location=anchor;
            int size=(int)Math.Round(64*GetDpiForWindow(Handle)/96d);
            int inset=Inset(size);
            var area=Screen.FromPoint(new Point(anchor.X-1,anchor.Y+1)).WorkingArea;
            Bounds=new Rectangle(anchor.X-size+inset,anchor.Y-inset,size,size);
            Clamp(area);
            tip.SetToolTip(this,"句读"+(shortcut.Length>0?"    "+shortcut.Replace("+"," + "):"")+"\n点击展开，拖动移动，右键打开菜单");
            DrawFrame();
            Show();
        }
        void Clamp(Rectangle area) {
            Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),
                               Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
        }
        void DrawFrame() {
            var image=art.Render(Width,hover,pressed);
            var dest=Location;
            var size=image.Size;
            var origin=Point.Empty;
            var mode=new Blend{Opacity=255,Alpha=1};
            var screen=GetDC(IntPtr.Zero);
            var dc=CreateCompatibleDC(screen);
            var bmp=image.GetHbitmap(Color.FromArgb(0));
            var old=SelectObject(dc,bmp);
            try {
                if(!UpdateLayeredWindow(Handle,screen,ref dest,ref size,dc,ref origin,0,ref mode,2))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                if(current!=null)current.Dispose();
                current=image;
            } finally {
                SelectObject(dc,old);
                DeleteObject(bmp);
                DeleteDC(dc);
                ReleaseDC(IntPtr.Zero,screen);
                if(image!=current)image.Dispose();
            }
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x84&&current!=null&&!pressed){
                var p=PointToClient(Cursor.Position);
                if(!ClientRectangle.Contains(p)||p.X>=current.Width||p.Y>=current.Height||current.GetPixel(p.X,p.Y).A<120){
                    m.Result=new IntPtr(-1);
                    return;
                }
            }
            base.WndProc(ref m);
        }
        protected override void OnMouseEnter(EventArgs e){
            base.OnMouseEnter(e);
            if(!hover&&Visible){hover=true;DrawFrame();}
        }
        protected override void OnMouseLeave(EventArgs e){
            base.OnMouseLeave(e);
            hover=false;
            if(!pressed&&Visible)DrawFrame();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            tip.Hide(this);
            grabAt=PointToScreen(e.Location);
            starting=Location;
            moved=false;
            pressed=true;
            Capture=true;
            DrawFrame();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(!pressed||!Capture)return;
            Point p=PointToScreen(e.Location);
            int dx=p.X-grabAt.X,dy=p.Y-grabAt.Y;
            if(!moved && Math.Abs(dx)+Math.Abs(dy)<Math.Max(4,Width/14))return;
            moved=true;
            Location=new Point(starting.X+dx,starting.Y+dy);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(e.Button!=MouseButtons.Left||!pressed)return;
            pressed=false;
            Capture=false;
            if(!moved){open();return;}
            Clamp(Screen.FromRectangle(Bounds).WorkingArea);
            placed(AnchorPoint);
            DrawFrame();
        }
        protected override void OnVisibleChanged(EventArgs e){
            base.OnVisibleChanged(e);
            if(!Visible){pressed=false;hover=false;tip.Hide(this);}
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                if(current!=null)current.Dispose();
                tip.Dispose();
                menu.Dispose();
                art.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
