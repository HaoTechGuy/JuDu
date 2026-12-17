using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int value,int size);

        static async Task AwaitSide(ReaderWindow w,bool open) {
            await Until(()=>Task.FromResult(w.SidePosition==(open?10000:0)),4,"侧栏运动");
            var expected=open?"open":"shut";
            await Wait(w,"q('#layout').dataset.state==='"+expected+"' && q('#lens').hidden==="+(open?"false":"true"));
        }
        static async Task AssertReadingBounds(ReaderWindow w,Rectangle initial){
            if(w.ReadingBounds!=initial||w.Region!=null||!w.Visible||HasCover(w))throw new Exception("阅读位置或外框变化");
            string code="const box=q('#reader').getBoundingClientRect();return [box.left,box.top,box.width,box.height].map(x=>Math.round(x*devicePixelRatio));";
            int[] css=Service.Json.Deserialize<int[]>(await Js(w,code));
            var actual=w.Browser.PointToScreen(new Point(css[0],css[1]));
            if(Math.Abs(actual.X-initial.Left)>1||Math.Abs(actual.Y-initial.Top)>1||Math.Abs(css[2]-initial.Width)>1||Math.Abs(css[3]-initial.Height)>1)
                throw new Exception("正文位置异常 "+initial+" 实际 "+actual+" "+String.Join(",",css));
        }
        static async Task VerifyMotion(ReaderWindow w,string side){
            var start=w.ReadingBounds;
            var browserSize=w.Browser.Size;
            var samples=new List<int>();
            bool displaced=false;
            var elapsed=Stopwatch.StartNew();
            long completed=0;
            EventHandler sample=(s,e)=>{
                samples.Add(w.Width);
                if(w.Browser.Size!=browserSize||w.ReadingBounds!=start||HasCover(w))displaced=true;
                // 最后一帧可能与前一帧取整到同一像素，记录最后一次实际尺寸变化。
                completed=elapsed.ElapsedMilliseconds;
            };
            w.SizeChanged+=sample;
            await Click(w,"[data-act=topics]");
            await AwaitSide(w,true);
            var reduced=await Js(w,"return matchMedia('(prefers-reduced-motion: reduce)').matches;");
            Console.WriteLine("方向 "+side+"，展开 "+completed+" ms，原生宽度变化 "+samples.Count+" 次，减少动画 "+reduced);
            if(reduced=="false"&&side!="inside"&&(samples.Count<5||completed<290))throw new Exception("展开动画过快或帧数过少");
            await AssertReadingBounds(w,start);
            await Wait(w,"q('#lens').getBoundingClientRect().width>250 && q('#lens').scrollWidth<=q('#lens').clientWidth+1");
            samples.Clear();completed=0;elapsed.Restart();
            await Click(w,"[data-act=close]");
            await AwaitSide(w,false);
            Console.WriteLine("收起 "+completed+" ms，原生宽度变化 "+samples.Count+" 次");
            if(reduced=="false"&&side!="inside"&&(samples.Count<4||completed<200))throw new Exception("收起动画过快或帧数过少");
            await AssertReadingBounds(w,start);
            w.SizeChanged-=sample;
            if(displaced)throw new Exception("动画过程中阅读区有位移或重新排版");
        }
        static async Task CheckDrawer(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),20,"启动窗口");
            if(w.Region!=null||w.ClientSize!=w.Size)throw new Exception("原生窗口客户区不完整");
            int radius;
            if(WindowFrame.Rounded){
                Marshal.ThrowExceptionForHR(DwmGetWindowAttribute(w.Handle,33,out radius,4));
                if(radius!=2)throw new Exception("系统圆角未启用");
                Console.WriteLine("Windows 桌面窗口管理器圆角状态 "+radius);
            }
            await Js(w,"q('#source').value='保留输入和阅读位置';q('#source').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await AssertReadingBounds(w,w.ReadingBounds);
            await VerifyMotion(w,w.Side);
            var initial=w.ReadingBounds;
            for(int k=0;k<4;k++){
                await Click(w,"[data-act=topics]");
                await Task.Delay(100);
                await Click(w,"[data-act=close]");
                await Task.Delay(60);
            }
            await AwaitSide(w,false);
            await AssertReadingBounds(w,initial);
            await Wait(w,"q('#source').value==='保留输入和阅读位置'&& !q('#reader').hidden && !q('#reader').inert");
            Console.WriteLine("连续反向切换后原文与阅读位置一致");
            var area=Screen.FromRectangle(w.Bounds).WorkingArea;
            w.Left=area.Left+12;
            SendMessage(w.Handle,0x231,0,0);
            SendMessage(w.Handle,0x232,0,0);
            await Wait(w,"q('#layout').dataset.side!=='left'");
            await VerifyMotion(w,w.Side);
            await Click(w,"[data-act=settings]");
            await Wait(w,"q('#modal').open");
            await Wait(w,"q('#modal').getBoundingClientRect().left>=q('#reader').getBoundingClientRect().left-1&&q('#modal').getBoundingClientRect().right<=q('#reader').getBoundingClientRect().right+1");
            await Click(w,"[data-act=dismiss]");
            var smaller=new DrawerPlan(new Rectangle(0,0,780,640),new Rectangle(150,40,480,530),432,332,6);
            if(smaller.Side!="inside"||smaller.Extent!=0)throw new Exception("窄屏布局不可用");
            Console.WriteLine("设置窗口、窄屏布局检查通过");
        }
    }
}
