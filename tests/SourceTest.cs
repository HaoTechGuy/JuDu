using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr FindWindow(string name,string title);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
        [DllImport("user32.dll")]
        static extern IntPtr SendMessageTimeout(IntPtr handle,uint msg,IntPtr w,IntPtr l,uint flags,uint ms,out IntPtr reply);

        static void CheckTaskbar(IntPtr handle){
            IntPtr reply;
            if(handle==IntPtr.Zero||handle!=FindWindow("Shell_TrayWnd",null)||!IsWindowVisible(handle)||
                SendMessageTimeout(handle,0,IntPtr.Zero,IntPtr.Zero,2,900,out reply)==IntPtr.Zero)
                throw new Exception("Windows 任务栏不可见、已重建或未响应");
        }
        static async Task CheckDisclosure(ReaderWindow w,string container,string selector,string content){
            var taskbar=FindWindow("Shell_TrayWnd",null);
            CheckTaskbar(taskbar);
            var bounds=w.Bounds;
            var target=container+" "+selector;
            await Js(w,"const d=q('"+target+"'),s=d.querySelector('summary');"+
                "if(d.open)s.click();s.scrollIntoView({block:'end'});return true;");
            await Task.Delay(100);
            var point=Service.Json.Deserialize<int[]>(await Js(w,"const s=q('"+target+">summary'),r=s.getBoundingClientRect();"+
                "if(!s.contains(document.elementFromPoint(r.left+12,r.top+r.height/2)))return [];"+
                "return [r.left+12,r.top+r.height/2,q('"+container+"').scrollTop].map(Math.round);"));
            if(point.Length!=3)throw new Exception("无法点击材料标题");
            foreach(string type in new[]{"mousePressed","mouseReleased"}){
                var input=new {type,button="left",buttons=type=="mousePressed"?1:0,clickCount=1,x=point[0],y=point[1]};
                await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Service.Json.Serialize(input));
            }
            await Task.Delay(180);
            var rect=Service.Json.Deserialize<int[]>(await Js(w,"const box=q('"+container+"'),d=q('"+target+"'),p=[...d.querySelectorAll('"+content+"')].find(el=>el.offsetHeight);"+
                "if(!d.open||!p?.textContent.trim())return [];const b=box.getBoundingClientRect(),r=p.getBoundingClientRect();"+
                "return [b.top,b.bottom,r.top,r.bottom,box.scrollWidth-box.clientWidth,box.scrollTop].map(Math.round);"));
            CheckTaskbar(taskbar);
            Console.WriteLine(target+" 展开前滚动位置 "+point[2]+"，阅读区和材料范围、溢出宽度、展开后位置 "+String.Join(", ",rect));
            if(w.Bounds!=bounds||!Screen.FromControl(w).WorkingArea.Contains(w.RectangleToScreen(w.ClientRectangle)))
                throw new Exception("展开材料改变了窗口位置或超出工作区");
            if(rect.Length!=6||rect[4]>1||rect[2]<rect[0]-1||rect[2]+Math.Min(18,rect[3]-rect[2])>rect[1]||rect[3]<=rect[2])
                throw new Exception("没有显示材料正文的第一行");
            await Click(w,target+">summary");
            await Wait(w,"!q('"+target+"').open&&Math.abs(q('"+container+"').scrollTop-"+point[2]+")<=1");
            await Click(w,target+">summary");
            await Wait(w,"q('"+target+"').open");
            CheckTaskbar(taskbar);
        }
        static async Task CheckSources(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"打开阅读记录");
            await Wait(w,"q('#answer .evidence')&&q('#answer').clientHeight>0");
            await CheckDefaultTree(w);
            await CheckSourcePane(w,"#answer");
            var position=await Js(w,"return Math.round(q('#answer').scrollTop);");
            await Click(w,"#answer .evidence [data-act=preview]");
            await AwaitSide(w,true);
            await Wait(w,"q('#lens .review .evidence')");
            await CheckSourcePane(w,"#lens .review");
            await Click(w,"#lens [data-act=close]");
            await AwaitSide(w,false);
            await Wait(w,"Math.abs(q('#answer').scrollTop-"+position+")<=1");
            await DragEdge(w,"se",-180,-360);
            var area=Screen.FromControl(w).WorkingArea;
            w.BeginMove();
            w.MoveReading(area.Right-w.ReadingBounds.Right,area.Bottom-w.ReadingBounds.Bottom,true);
            await Task.Delay(350);
            await CheckSourcePane(w,"#answer");
            w.WindowState=FormWindowState.Maximized;
            await Task.Delay(600);
            await CheckSourcePane(w,"#answer");
        }
        static async Task CheckSourcePane(ReaderWindow w,string panel){
            await CheckDisclosure(w,panel,".evidence",".source-text,.source-preview,blockquote");
            await Wait(w,"q('"+panel+" .source-item')&&"+
                "(q('"+panel+" .evidence>summary').textContent.includes('仅有原文')===(q('"+panel+" .evidence').querySelectorAll('.source-item').length===1))&&"+
                "[...q('"+panel+" .evidence').querySelectorAll('[data-act=open-source]')].every(el=>el.textContent.includes('打开原网页'))");
            if(await Js(w,"return !!q('"+panel+" .source-item details');")=="true")
                await CheckDisclosure(w,panel,".source-item details","p");
        }
    }
}
