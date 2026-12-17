using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task VerifyCoverage(ReaderWindow w,string stage){
            var client=w.ClientRectangle;
            var surface=w.Browser.Bounds;
            var dims=Service.Json.Deserialize<int[]>(await Js(w,
                "const rect=id=>{const r=q(id).getBoundingClientRect();return [r.left,r.right,r.height].map(x=>Math.round(x*devicePixelRatio))};return [...rect('#reader'),...rect('#lens')];"));
            var left=surface.Left+(dims[5]==0?dims[0]:Math.Min(dims[0],dims[3]));
            var right=surface.Left+Math.Max(dims[1],dims[4]);
            Console.WriteLine(stage+" 客户区 "+client.Width+" × "+client.Height+"，WebView "+surface+"，内容范围 "+left+" 到 "+right);
            if(surface!=client||Math.Abs(left)>1||Math.Abs(right-client.Width)>1||Math.Abs(dims[2]-client.Height)>1)
                throw new InvalidOperationException("窗口与内容宽度不一致");
        }
        static async Task CheckMaximized(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"打开测试窗口");
            var normal=w.Bounds;
            var area=Screen.FromControl(w).WorkingArea;
            w.WindowState=FormWindowState.Maximized;
            await Task.Delay(700);
            Console.WriteLine("工作区 "+area+"，最大化窗口 "+w.Bounds);
            await VerifyCoverage(w,"最大化");
            if(w.WindowState!=FormWindowState.Maximized||w.RectangleToScreen(w.ClientRectangle)!=area)
                throw new Exception("可见窗口与桌面工作区不一致 "+w.RectangleToScreen(w.ClientRectangle));
            await Wait(w,"q('#bar [data-act=maximize]').title.includes('还原')");
            if(await Js(w,"return !q('#answer').hidden;")=="true"){
                await Wait(w,"innerWidth<1060||q('#workspace-source .quote')?.getBoundingClientRect().width>200");
                await Wait(w,"q('#answer').getBoundingClientRect().width>300&&q('#answer').clientHeight>100");
                await Js(w,"q('#draft').value='最大化时的草稿';q('#draft').dispatchEvent(new Event('input',{bubbles:true}));return true;");
            }else{
                await Wait(w,"q('#source').getBoundingClientRect().width>300&&q('#source').getBoundingClientRect().left<innerWidth/3");
            }
            await Click(w,"#subject");
            await AwaitSide(w,true);
            await VerifyCoverage(w,"最大化打开主题");
            await Click(w,"#lens [data-act=close]");
            await AwaitSide(w,false);
            await VerifyCoverage(w,"最大化关闭主题");
            await Click(w,"[data-act=tray]");
            await Until(()=>Task.FromResult(w.IsTray&&!w.Visible),6,"最大化收起到托盘");
            w.Reveal();
            await Until(()=>Task.FromResult(w.Visible&&w.Ready),15,"最大化恢复");
            await VerifyCoverage(w,"托盘恢复");
            if(w.WindowState!=FormWindowState.Maximized)throw new Exception("托盘恢复未保持最大化");
            w.WindowState=FormWindowState.Normal;
            await Task.Delay(450);
            if(w.Bounds!=normal)throw new Exception("还原位置有变化 "+normal+" -> "+w.Bounds);
            await AssertReadingBounds(w,normal);
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='true'");
            await VerifyCoverage(w,"标题栏按钮最大化");
            await Click(w,"#subject");
            await AwaitSide(w,true);
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='false'");
            await Task.Delay(400);
            await AssertReadingBounds(w,normal);
            await Click(w,"#lens [data-act=close]");
            await AwaitSide(w,false);
            await AssertReadingBounds(w,normal);
            await Wait(w,"q('#answer').hidden||q('#draft').value==='最大化时的草稿'");
            await CheckEdge(w,area,true);
            await CheckEdge(w,area,false);
            w.Bounds=new Rectangle(area.Left,area.Top,area.Width/2,area.Height);
            await Wait(w,"document.documentElement.dataset.expanded==='true'");
            await VerifyCoverage(w,"系统分屏尺寸");
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='false'");
        }
        static async Task CheckEdge(ReaderWindow w,Rectangle area,bool left){
            int y=area.Top+(area.Height-w.Height)/2+16;
            int x=left?area.Left:area.Right-w.Width;
            int dx=x-w.Left+(left?-9:9),dy=y-w.Top;
            w.BeginMove();
            w.MoveReading(dx,dy,false);
            w.MoveReading(dx,dy,true);
            await Task.Delay(250);
            var home=w.Bounds;
            if(w.Left!=x||w.Top!=y)throw new Exception("贴边未保持高度 "+w.Bounds);
            await Click(w,"#subject");
            await AwaitSide(w,true);
            await AssertReadingBounds(w,home);
            await Click(w,"#lens [data-act=close]");
            await AwaitSide(w,false);
            await AssertReadingBounds(w,home);
            await Click(w,"[data-act=mini]");
            await Until(()=>Task.FromResult(w.Badge.Visible),5,"贴边收起");
            var badge=w.Badge;
            if(left?badge.Left!=area.Left:badge.Right!=area.Right)throw new Exception("悬浮按钮未在原侧 "+badge.Bounds);
            int point=badge.Width/2;
            int down=point*65537;
            int move=((point+36)<<16)|((point+(left?-31:31))&65535);
            SendMessage(badge.Handle,0x201,1,down);
            SendMessage(badge.Handle,0x200,1,move);
            SendMessage(badge.Handle,0x202,0,move);
            var marker=badge.Bounds;
            if(Math.Abs(marker.Top+marker.Height/2-(home.Top+home.Height/2+36))>2)throw new Exception("拖动悬浮按钮高度异常");
            for(int round=0;round<2;round++){
                w.Reveal();
                await Until(()=>Task.FromResult(w.Ready&&!HasCover(w)),10,"贴边展开");
                if(w.Left!=x||Math.Abs(w.Top-y-36)>2)throw new Exception("展开后贴边窗口位置异常 "+w.Bounds);
                await Click(w,"[data-act=mini]");
                await Until(()=>Task.FromResult(w.IsMini&&badge.Visible),6,"再次收起");
                if(badge.Bounds!=marker)throw new Exception("悬浮按钮贴边后移动 "+badge.Bounds);
            }
            w.Reveal();
            await Until(()=>Task.FromResult(w.Ready&&!HasCover(w)),10,"恢复");
            Console.WriteLine((left?"左侧":"右侧")+"贴边窗口和按钮重复展开通过 "+w.Bounds+" "+marker);
        }
    }
}
