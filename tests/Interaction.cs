using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task<Rectangle> CheckPopupBounds(ReaderWindow w,string trigger,string popup){
            var test="const box=q('"+popup+"'),r=box.getBoundingClientRect();return [r.left,r.top,r.right,r.bottom,box.scrollWidth-box.clientWidth].map(v=>Math.round(v*devicePixelRatio));";
            var values=Service.Json.Deserialize<int[]>(await Js(w,test));
            var p=w.Browser.PointToScreen(new Point(values[0],values[1]));
            var rect=new Rectangle(p.X,p.Y,values[2]-values[0],values[3]-values[1]);
            // WebView2 还包含侧栏预留空间，使用窗口客户区与正文的交集检查可见边界。
            var visible=Rectangle.Intersect(w.ReadingBounds,w.RectangleToScreen(w.ClientRectangle));
            if(rect.Width<=0||rect.Height<=0||!visible.Contains(rect)||values[4]>1)
                throw new Exception(trigger+" 超出可见正文 "+visible+" 弹窗 "+rect);
            if(trigger=="#field"){
                var readable=await Js(w,"const d=q('#chooser'),r=d.getBoundingClientRect(),rows=[...d.querySelectorAll('[data-option]')];"+
                    "return d.open&&rows.length>=9&&rows.every(row=>{const b=row.getBoundingClientRect();"+
                    "return b.width>0&&b.height>0&&b.left>=r.left&&b.right<=r.right&&row.scrollWidth<=row.clientWidth+1;});");
                if(readable!="true")throw new Exception("领域选项超出面板或被横向裁切");
            }
            return rect;
        }
        static async Task CheckPopup(ReaderWindow w,string trigger,string popup){
            await Click(w,trigger);
            await Wait(w,"q('"+popup+"').open");
            await Task.Delay(310);
            var rect=await CheckPopupBounds(w,trigger,popup);
            Console.WriteLine(trigger+" "+w.Side+" "+w.ReadingBounds+" 弹窗 "+rect);
            await Click(w,popup=="#chooser"?"#chooser [data-close]":"#task [data-act=dismiss]");
            await Wait(w,"!q('"+popup+"').open");
        }
        static async Task CheckDomainTransition(ReaderWindow w,bool opening){
            var trigger=opening?"#subject":"#lens [data-act=close]";
            await Js(w,"click('"+trigger+"');click('#field');return q('#chooser').open;");
            var start=System.Diagnostics.Stopwatch.StartNew();
            int samples=0;
            do{
                await CheckPopupBounds(w,"#field","#chooser");
                samples++;
                await Task.Delay(16);
            }while(start.ElapsedMilliseconds<450);
            await AwaitSide(w,opening);
            var rect=await CheckPopupBounds(w,"#field","#chooser");
            Console.WriteLine("侧栏 "+w.Side+(opening?" 展开":" 收起")+"，检查 "+samples+" 次，领域面板左右间距 "+
                (rect.Left-w.ReadingBounds.Left)+" / "+(w.ReadingBounds.Right-rect.Right));
            await Click(w,"#chooser [data-close]");
            await Wait(w,"!q('#chooser').open");
        }
        static async Task DragEdge(ReaderWindow w,string side,int dx,int dy){
            var data=await Js(w,"const box=q('#window-edges [data-edge="+side+"]').getBoundingClientRect();return [Math.round(box.x+box.width/2),Math.round(box.y+box.height/2)];");
            var xy=Service.Json.Deserialize<int[]>(data);
            foreach(string type in new[]{"mousePressed","mouseMoved","mouseReleased"}){
                var action=new {type,button="left",buttons=type=="mouseReleased"?0:1,clickCount=1,
                    x=xy[0]+(type=="mousePressed"?0:dx),y=xy[1]+(type=="mousePressed"?0:dy)};
                await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Service.Json.Serialize(action));
            }
            await Task.Delay(320);
        }
        static async Task CheckSizing(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动窗口");
            var area=Screen.FromControl(w).WorkingArea;
            await CheckPopup(w,"#field","#chooser");
            await CheckPopup(w,"#skill","#chooser");
            if(w.Side!="inside"){
                await CheckDomainTransition(w,true);
                await CheckPopup(w,"#field","#chooser");
                await CheckPopup(w,"#skill","#chooser");
                await CheckDomainTransition(w,false);
            }
            var origin=w.ReadingBounds;
            await DragEdge(w,"nw",75,55);
            var small=w.ReadingBounds;
            if(small.Width>=origin.Width||small.Height>=origin.Height||small.Bottom!=origin.Bottom||small.Right!=origin.Right)
                throw new Exception("左上角拖动无效 "+origin+" -> "+small);
            await AssertReadingBounds(w,small);
            await CheckPopup(w,"#field","#chooser");
            await CheckPopup(w,"#skill","#chooser");
            await CheckPopup(w,"#capture-sources","#modal");
            w.BeginMove();
            w.MoveReading(area.Left-small.Left,area.Top+30-small.Top,true);
            await Task.Delay(350);
            await CheckPopup(w,"#field","#chooser");
            await CheckPopup(w,"#skill","#chooser");
            await CheckPopup(w,"#bar [data-act=settings]","#modal");
            if(w.Side!="inside"){
                await CheckDomainTransition(w,true);
                await CheckPopup(w,"#field","#chooser");
                await CheckPopup(w,"#skill","#chooser");
                await CheckDomainTransition(w,false);
            }
            var before=w.ReadingBounds;
            await DragEdge(w,"se",-180,-180);
            var minimum=w.ReadingBounds;
            if(minimum.Width>=before.Width||minimum.Height>=before.Height||minimum.Location!=before.Location)throw new Exception("右下角缩放异常 "+before+" -> "+minimum);
            await CheckPopup(w,"#field","#chooser");
            await CheckPopup(w,"#skill","#chooser");
            await CheckPopup(w,"#capture-sources","#modal");
            await Wait(w,"q('#bar').scrollWidth<=q('#bar').clientWidth&&q('#capture').scrollWidth<=q('#capture').clientWidth");
            w.BeginMove();w.MoveReading(170,100,true);
            await Task.Delay(340);
            foreach(var edge in new[]{"se","n","w","e","s","ne","sw","nw"}){
                var from=w.ReadingBounds;
                int dx=edge.Contains("w")?-12:edge.Contains("e")?12:0;
                int dy=edge.Contains("n")?-12:edge.Contains("s")?12:0;
                await DragEdge(w,edge,dx,dy);
                if(dx!=0&&w.ReadingBounds.Width<=from.Width||dy!=0&&w.ReadingBounds.Height<=from.Height)
                    throw new Exception("拖动无效 "+edge+" "+from+" -> "+w.ReadingBounds);
                await AssertReadingBounds(w,w.ReadingBounds);
            }
            var custom=w.ReadingBounds;
            await Click(w,"[data-act=mini]");
            await Until(()=>Task.FromResult(w.IsMini),6,"收起阅读窗");
            w.Reveal();
            await Until(()=>Task.FromResult(w.Ready&&w.Visible),20,"还原阅读窗");
            await AssertReadingBounds(w,custom);
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='true'");
            await Click(w,"[data-act=maximize]");
            await Wait(w,"document.documentElement.dataset.expanded==='false'");
            await Task.Delay(400);
            await AssertReadingBounds(w,custom);
            using(var stored=new Service(root,dir)){
                var prefs=Service.Json.Deserialize<Preferences>(stored.Read("preferences"));
                if(prefs.width<352||prefs.height<396)throw new Exception("没有保存窗口尺寸");
            }
            w.RestoreReadingSize();
            if(w.ReadingBounds.Size!=origin.Size)throw new Exception("未恢复默认尺寸");
            Console.WriteLine("四边、四角、最小尺寸、尺寸保存、最大化与悬浮按钮恢复通过");
        }
        static async Task CheckInteraction(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"读取旧测试记录");
            await Wait(w,"q('#answer [data-act=read-original]')");
            await Click(w,"#answer [data-act=read-original]");
            await Wait(w,"q('#answer .word')");
            await Click(w,"#answer .word");
            await Wait(w,"!q('#meaning').hidden&&q('#answer .quote')&&q('#answer .marked')&&q('#meaning .meaning-text')&&q('#answer').clientHeight>100");
            await Click(w,"#answer .marked");
            await Wait(w,"q('#meaning').hidden&&q('#answer .quote')");
            await Click(w,"#answer .word");
            await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent","{\"type\":\"keyDown\",\"key\":\"Escape\",\"code\":\"Escape\",\"windowsVirtualKeyCode\":27}");
            await Wait(w,"q('#meaning').hidden&&q('#answer .quote')");
            await Click(w,"#more");
            await Wait(w,"!q('#more-menu').hidden&&q('#ask-sources').offsetWidth>0");
            await Click(w,"#ask-sources");
            await Wait(w,"q('#modal').open&&q('#more-menu').hidden");
            await Click(w,"#task [data-act=dismiss]");
            await Click(w,"#answer .word");
            await Js(w,"const field=q('#draft');field.value='这个词在原文里指什么？';field.dispatchEvent(new Event('input',{bubbles:true}));click('#send');return true;");
            await Wait(w,"!q('#activity').hidden&&!q('#draft').value&&q('#dock').offsetHeight&&q('#answer').offsetHeight&&q('#meaning').offsetHeight&&q('#answer #sent-question').textContent==='这个词在原文里指什么？'");
            await Wait(w,"!q('#partial').hidden&&q('#partial').textContent.length>0",120);
            await Click(w,"[data-act=stop]");
            await Until(async()=>await Js(w,"return q('#activity').hidden && q('#draft').value==='这个词在原文里指什么？' && !q('#meaning').hidden;")=="true",10,"停止并恢复草稿");
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Click(w,"#answer .word");
            await Wait(w,"q('#draft').value==='这个词在原文里指什么？'");
            await Click(w,"#send");
            await Wait(w,"q('#activity').hidden&&!q('#draft').value&&q('#answer>h2').textContent.includes('这个词在原文里指什么')&&q('#answer .previous-answer .quote')&&!q('#meaning').offsetWidth",145);
            Console.WriteLine("词义与原句并读、再次点词、Esc、更多菜单、生成中清空、取消恢复与重新发送通过");
        }
    }
}
