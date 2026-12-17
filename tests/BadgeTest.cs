using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window, int message, int button, int point);
        [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process,int flag);
        static void VerifyBadgeImage(Bitmap image) {
            int n=image.Width,soft=0,white=0,jade=0,amber=0;
            if(image.GetPixel(0,0).A!=0||image.GetPixel(n-1,n-1).A!=0)throw new Exception("图标边角不透明");
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                Color c=image.GetPixel(x,y);
                if(c.A>0 && c.A<255)soft++;
                if(c.A>250 && c.R>220 && c.G>220 && c.B>205)white++;
                if(c.A>250 && c.G>c.R+50 && c.B>c.R+40)jade++;
                if(c.A>250 && c.R>230 && c.G>130 && c.B<145)amber++;
            }
            if(soft<n||white<n*n/10||jade<n*n/4||amber<3)throw new Exception("透明过渡或图标色彩不完整");
        }
        static async Task CheckBadge(ReaderWindow w){
            await Until(()=>Task.FromResult(w.IsMini&&w.Badge.Visible&&!w.Visible),5,"以悬浮图标启动");
            if(w.Browser!=null)throw new Exception("浮窗启动时分配了阅读控件");
            w.Badge.Location=new Point(w.Badge.Left-10,w.Badge.Top);
            w.Reveal();
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动图标测试");
            await Wait(w,"q('img.mark').complete&&q('img.mark').naturalWidth>0");
            using(var art=new BadgeArt(dir)){
                foreach(var size in new[]{64,80,96,112,128,144,160,192}){
                    using(var normal=art.Render(size,false,false)){
                        VerifyBadgeImage(normal);
                        if(size==112)normal.Save(Path.Combine(root,"badge-175.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    using(var hover=art.Render(size,true,false))VerifyBadgeImage(hover);
                    using(var down=art.Render(size,true,true))VerifyBadgeImage(down);
                }
            }
            Console.WriteLine("8 种缩放比例、3 种按钮状态、窗口标题图标通过");
            await Js(w,"q('#source').value='句读浮窗操作测试';q('#source').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            var initial=w.Bounds;
            await Click(w,"[data-act=mini]");
            await Until(()=>Task.FromResult(w.Badge.Visible&&w.IsMini),5,"显示浮窗");
            if(w.Visible||!w.Badge.TopMost||w.Badge.Region!=null||(GetWindowLong(w.Badge.Handle,-20)&0x80000)==0)
                throw new Exception("浮窗没有启用透明合成");
            var button=w.Badge;
            int xy=(button.Width/2)*65537;
            Console.WriteLine("桌面按钮画布 "+button.Width+" × "+button.Height);
            var process=Process.GetCurrentProcess();
            var initialObjects=GetGuiResources(process.Handle,0);
            for(int k=0;k<50;k++){
                SendMessage(button.Handle,0x02a1,0,xy);
                SendMessage(button.Handle,0x02a3,0,xy);
            }
            if(GetGuiResources(process.Handle,0)-initialObjects>7)throw new Exception("重复交互后 GDI 对象数量异常");
            SendMessage(button.Handle,0x201,1,xy);
            SendMessage(button.Handle,0x202,0,xy);
            await Until(()=>Task.FromResult(w.Visible&&!button.Visible),5,"单击展开");
            if(w.Bounds!=initial)throw new Exception("收起后窗口位置变化");
            await Wait(w,"q('#source').value==='句读浮窗操作测试'");
            await Click(w,"[data-act=mini]");
            await Until(()=>Task.FromResult(w.Badge.Visible&&w.IsMini),5,"再次收起");
            var from=w.Badge.Location;
            var dragPoint=((button.Height/2+24)<<16)|((button.Width/2-34)&0xffff);
            SendMessage(button.Handle,0x201,1,xy);
            SendMessage(button.Handle,0x200,1,dragPoint);
            SendMessage(button.Handle,0x202,0,xy);
            if(!w.IsMini||button.Location!=new Point(from.X-34,from.Y+24))
                throw new Exception("拖动后状态异常 "+from+" -> "+button.Location+"，收起 "+w.IsMini);
            var target=w.Badge.AnchorPoint;
            await Until(()=>Task.FromResult(w.Browser==null),18,"释放阅读界面");
            w.Reveal();
            await Until(()=>Task.FromResult(w.FlushOnClose&&w.Ready),20,"重新载入");
            await Wait(w,"q('#source').value==='句读浮窗操作测试'");
            if(w.Right!=target.X||w.Top!=target.Y)throw new Exception("恢复后未保留浮窗位置");
            Console.WriteLine("原生图标合成、点击展开、窗口定位、释放后恢复草稿通过");
        }
    }
}
