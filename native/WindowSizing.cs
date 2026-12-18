using System;
using System.Drawing;
using System.Windows.Forms;

namespace JuDu {
    internal sealed partial class ReaderWindow {
        bool sizing;
        string sizingEdge;
        Rectangle sizeOrigin,sizeWork;
        DrawerPlan sizePlan;

        Size ReadingSize(Rectangle work){
            int width=prefs.width>0?Math.Max(352,prefs.width):480;
            int height=prefs.height>0?Math.Max(396,prefs.height):(compact?530:732);
            return new Size(Math.Min(Px(width),work.Width),Math.Min(Px(height),work.Height));
        }
        internal void BeginSizing(string edge){
            if(exiting||mini||fitClient||drawer==null||moveActive)return;
            switch(edge){
                case "n":case "s":case "w":case "e":case "ne":case "nw":case "se":case "sw":break;
                default:throw new ArgumentException("窗口边缘无效");
            }
            sizeOrigin=ReadingBounds;
            sizeWork=Screen.FromRectangle(sizeOrigin).WorkingArea;
            sizePlan=drawer;
            sizingEdge=edge;
            sizing=true;
        }
        static int LimitEdge(int value,int min,int max){
            return Math.Max(min,Math.Min(value,max));
        }
        internal void ResizeReading(int dx,int dy,bool done){
            if(!sizing||exiting||mini||fitClient)return;
            int left=sizeOrigin.Left,top=sizeOrigin.Top,right=sizeOrigin.Right,bottom=sizeOrigin.Bottom;
            int minWidth=Math.Min(Px(352),sizeOrigin.Width),minHeight=Math.Min(Px(396),sizeOrigin.Height);
            int extent=(int)Math.Round(sizePlan.Extent*position/10000.0);
            int low=sizeWork.Left+(sizePlan.Side=="left"?extent:0);
            int high=sizeWork.Right-(sizePlan.Side=="right"?extent:0);
            if(sizingEdge.Contains("w"))left=LimitEdge(left+dx,low,right-minWidth);
            if(sizingEdge.Contains("e"))right=LimitEdge(right+dx,left+minWidth,high);
            if(sizingEdge.Contains("n"))top=LimitEdge(top+dy,sizeWork.Top,bottom-minHeight);
            if(sizingEdge.Contains("s"))bottom=LimitEdge(bottom+dy,top+minHeight,sizeWork.Bottom);
            var box=Rectangle.FromLTRB(left,top,right,bottom);
            // 拖动期间固定侧栏方向，保持鼠标对面的窗口边缘不动。
            bool sizeChanged=drawer.ReaderWidth!=box.Width||ClientSize.Height!=box.Height;
            drawer=new DrawerPlan(sizePlan,box.Width);
            Arrange(box);
            if(sizeChanged)TellPage();
            if(!done)return;
            sizing=false;
            if(position==0)PlaceReading(sizeWork,box);
            if(box==sizeOrigin)return;
            double scale=96.0/GetDpiForWindow(Handle);
            prefs.width=(int)Math.Round(box.Width*scale);
            prefs.height=(int)Math.Round(box.Height*scale);
            prefs.badgePlaced=false;
            SavePosition();
        }
        internal void RestoreReadingSize(){
            if(mini||exiting||fitClient)return;
            sizing=false;
            prefs.width=prefs.height=0;
            Fit(false);
            SavePosition();
        }
    }
}
