using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuDu {
    internal sealed partial class ReaderWindow {
        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect {
            public int left,top,right,bottom;
        }
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr handle);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
        bool arranging,fitClient,zoomed,moveActive;
        Rectangle floating,moveOrigin;
        Size normalWindowSize;
        bool maximizeFromFloating;

        void SetClientArea(Message message) {
            if(message.LParam==IntPtr.Zero||!IsZoomed(message.HWnd)||IsIconic(message.HWnd))return;
            // 最大化时 Windows 的不可见边框可能超出工作区。只把可见工作区交给阅读控件。
            var rect=(NativeRect)Marshal.PtrToStructure(message.LParam,typeof(NativeRect));
            var proposal=Rectangle.FromLTRB(rect.left,rect.top,rect.right,rect.bottom);
            var area=Rectangle.Intersect(proposal,Screen.FromRectangle(proposal).WorkingArea);
            if(area.Width<=0||area.Height<=0)return;
            rect.left=area.Left;rect.top=area.Top;rect.right=area.Right;rect.bottom=area.Bottom;
            Marshal.StructureToPtr(rect,message.LParam,false);
        }
        void TellPage(){
            if(loaded&&!exiting)Send(new {op="placement",plan=Presentation()});
        }
        void Arrange(Rectangle reading) {
            var target=drawer.Window(reading,position);
            arranging=true;
            try{
                if(Bounds!=target)Bounds=target;
                floating=reading;
                normalWindowSize=target.Size;
                PlaceSurface();
            }finally{arranging=false;}
        }
        void PlaceReading(Rectangle work,Rectangle box){
            box.X=Math.Max(work.Left,Math.Min(box.X,work.Right-box.Width));
            box.Y=Math.Max(work.Top,Math.Min(box.Y,work.Bottom-box.Height));
            var old=drawer;
            int height=ClientSize.Height;
            drawer=new DrawerPlan(work,box,Px(432),Px(332),Px(6));
            Arrange(box);
            if(old!=null&&(height!=ClientSize.Height||old.Side!=drawer.Side||old.Extent!=drawer.Extent||old.ReaderWidth!=drawer.ReaderWidth))TellPage();
        }
        // 由系统安排的窗口使用整个客户区，只有悬浮模式需要预留侧栏画布。
        void SyncWindowMode(){
            if(IsIconic(Handle)||ClientSize.Width<1||ClientSize.Height<1)return;
            var wasZoomed=zoomed;
            zoomed=IsZoomed(Handle);
            if(zoomed&&!wasZoomed)maximizeFromFloating=!fitClient;
            bool backToFloat=!zoomed&&ClientSize==normalWindowSize;
            fitClient=zoomed||!backToFloat;
            if(fitClient){moveActive=false;sizing=false;}
            PlaceSurface();
            TellPage();
            if(wasZoomed&&!zoomed&&maximizeFromFloating){
                var home=new Point(floating.Right,floating.Top);
                BeginInvoke((Action)(()=>{
                    if(exiting||mini||zoomed||IsIconic(Handle))return;
                    // 还原时 WinForms 可能把标题栏与系统边框计入原窗口尺寸。
                    if(ClientSize!=normalWindowSize && ClientSize!=SizeFromClientSize(normalWindowSize))return;
                    fitClient=false;
                    Fit(false,home);
                    TellPage();
                }));
            }
        }
        void ToggleMaximize(){
            if(exiting||mini)return;
            moveActive=false;
            sizing=false;
            if(zoomed){
                WindowState=FormWindowState.Normal;
            }else if(fitClient){
                fitClient=false;
                Fit(false,new Point(floating.Right,floating.Top));
                TellPage();
            }else{
                floating=ReadingBounds;
                WindowState=FormWindowState.Maximized;
            }
        }
        internal void BeginMove(){
            if(exiting||mini||fitClient||drawer==null||sizing)return;
            moveOrigin=ReadingBounds;
            moveActive=true;
        }
        internal void MoveReading(int dx,int dy,bool done){
            if(!moveActive||mini||fitClient)return;
            var moved=moveOrigin;
            moved.Offset(dx,dy);
            var area=Screen.FromRectangle(moved).WorkingArea;
            PlaceReading(area,moved);
            if(done){
                moveActive=false;
                if(dx!=0||dy!=0)prefs.badgePlaced=false;
                SavePosition();
            }
        }
        Point BadgeAnchor(){
            if(prefs.badgePlaced)return new Point(prefs.badgeRight,prefs.badgeTop);
            var r=ReadingBounds;
            var work=Screen.FromRectangle(r).WorkingArea;
            if(fitClient)return new Point(work.Right-Px(8),work.Top+(work.Height-Px(52))/2);
            int size=Px(64),inset=FloatingBadge.Inset(size);
            int top=r.Top+(r.Height-size)/2+inset;
            if(r.Left<=work.Left+Px(10))return new Point(work.Left+size-inset,top);
            if(r.Right>=work.Right-Px(10))return new Point(work.Right-inset,top);
            return anchor;
        }
        Point ExpandAtBadge(Point point){
            var screen=Screen.FromPoint(new Point(point.X-1,point.Y+1)).WorkingArea;
            var size=ReadingSize(screen);
            int width=size.Width,height=size.Height;
            int sizePixels=Px(64);
            int middle=point.Y+sizePixels/2-FloatingBadge.Inset(sizePixels);
            if(point.X<=screen.Left+Px(66))return new Point(screen.Left+width,middle-height/2);
            if(point.X>=screen.Right-Px(14))return new Point(screen.Right,middle-height/2);
            return point;
        }
    }
}
