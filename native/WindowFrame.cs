using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuDu {
    internal static class WindowFrame {
        const int CornerPreference=33,FrameColor=34;
        const int Round=2;
        [StructLayout(LayoutKind.Sequential)]
        struct Margins {
            public int left,right,top,bottom;
        }
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int length);
        [DllImport("dwmapi.dll")]
        static extern int DwmExtendFrameIntoClientArea(IntPtr window,ref Margins margins);
        public static bool Rounded {get{return Environment.OSVersion.Version.Build>=22000;}}
        static void Set(IntPtr handle,int attribute,int value){
            Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(handle,attribute,ref value,sizeof(int)));
        }
        public static void Apply(IntPtr handle,bool dark){
            var margins=new Margins{left=1,right=1,top=1,bottom=1};
            Marshal.ThrowExceptionForHR(DwmExtendFrameIntoClientArea(handle,ref margins));
            if(Rounded)Set(handle,CornerPreference,Round);
            Tint(handle,false,dark);
        }
        public static void Tint(IntPtr handle,bool active,bool dark){
            if(!Rounded)return;
            var edge=SystemInformation.HighContrast?SystemColors.WindowFrame:
                dark?(active?Color.FromArgb(81,119,111):Color.FromArgb(58,72,76)):
                    (active?Color.FromArgb(146,177,167):Color.FromArgb(199,209,206));
            Set(handle,FrameColor,ColorTranslator.ToWin32(edge));
        }
    }

    // 阅读区在屏幕上的位置固定，侧栏只使用工作区内的可用空间。
    internal sealed class DrawerPlan {
        public readonly string Side;
        public readonly int ReaderWidth,Extent;
        public DrawerPlan(DrawerPlan original,int width){
            Side=original.Side;
            Extent=original.Extent;
            ReaderWidth=width;
        }
        public DrawerPlan(Rectangle work,Rectangle reader,int limit,int minimum,int margin){
            ReaderWidth=reader.Width;
            int left=reader.Left-work.Left-margin;
            int right=work.Right-reader.Right-margin;
            if(Math.Max(left,right)<minimum){Side="inside";Extent=0;return;}
            Side=left>=limit||left>=right?"left":"right";
            Extent=Math.Min(limit,Side=="left"?left:right);
        }
        public Rectangle Reader(Rectangle bounds){
            return new Rectangle(Side=="left"?bounds.Right-ReaderWidth:bounds.Left,bounds.Top,ReaderWidth,bounds.Height);
        }
        public Rectangle Window(Rectangle reading,int position){
            int reveal=(int)Math.Round(Extent*Math.Max(0,Math.Min(10000,position))/10000.0);
            return new Rectangle(reading.X-(Side=="left"?reveal:0),reading.Y,reading.Width+reveal,reading.Height);
        }
        public Rectangle Viewport(Size client){
            int width=ReaderWidth+Extent;
            return new Rectangle(Side=="left"?client.Width-width:0,0,width,client.Height);
        }
    }
}
