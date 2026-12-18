using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static ReadingImage PublicDocument(string text){
            using(var label=new Label{Text=text,Size=new Size(860,136),TextAlign=ContentAlignment.MiddleCenter,BackColor=Color.White,ForeColor=Color.Black})
            using(var font=new Font("Microsoft YaHei UI",26))
            using(var bitmap=new Bitmap(label.Width,label.Height)){
                label.Font=font;
                label.DrawToBitmap(bitmap,label.ClientRectangle);
                return ReadingImage.Encode(bitmap);
            }
        }
        static async Task CheckPicture(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动读图测试");
            await Click(w,"#bar [data-act=settings]");
            await Wait(w,localOnly?"q('#vision-id').value===''":"q('#vision-id').value==='judu-vision'");
            await Click(w,"#task [data-act=dismiss]");
            await Js(w,"const field=q('#source');field.value='阅读材料';field.dispatchEvent(new Event('input',{bubbles:true}));return true;");
            var image=PublicDocument("训练时，优化器根据梯度调整模型参数。");
            w.DeliverPicture(image);
            await Wait(w,"q('#snip-image')?.naturalWidth===860&&q('#image-text')?.value.includes('梯度')&&!q('#task [type=submit]').disabled",25);
            await Wait(w,"q('#image-state').textContent.includes('增强取字')");
            await Js(w,"const input=q('#image-text');input.value+='（已校对）';input.dispatchEvent(new Event('input',{bubbles:true}));return true;");
            await Click(w,"#system-ocr");
            await Wait(w,"q('#image-state').textContent.includes('Windows 取字')&&q('#image-text').value.includes('梯度')&&!q('#image-text').value.includes('已校对')",25);
            await Click(w,"#local-ocr");
            await Wait(w,"q('#image-state').textContent.includes('增强取字')&&q('#image-text').value.includes('已校对')");
            await MeasureContrast(w,"截图预览");
            await Click(w,"#snip-preview");
            await Wait(w,"q('#snip-preview').classList.contains('enlarged')");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#source').value.startsWith('阅读材料\\n')&&q('#source').value.includes('梯度')");
            Console.WriteLine("增强和 Windows 本机取字、图片预览及独立修改通过");
            await Task.Delay(650);
            var draft=w.Storage.Current();
            if(draft==null||draft.Contains(image.data.Substring(0,64)))throw new Exception("图片不应写入阅读记录");
            if(localOnly)return;
            await Click(w,"[data-act=mini]");
            await Until(()=>Task.FromResult(w.IsMini),7,"等待收起");
            await Until(()=>Task.FromResult(w.Browser==null),22,"空闲释放");
            var digits=PublicDocument("CODE    5724");
            w.DeliverPicture(digits);
            await Until(()=>Task.FromResult(w.Ready&&w.Visible),22,"从悬浮状态接收图片");
            await Wait(w,"q('#snip-image')?.naturalWidth>0&&!q('#vision-read').disabled",20);
            await Js(w,"q('#vision-question').value='Return only the four digit number in this image.';click('#vision-read');return true;");
            await Wait(w,"q('#image-state').textContent.includes('模型读图')&&!q('#image-text').readOnly",135);
            var result=await Js(w,"return q('#image-text').value.slice(0,120);");
            Console.WriteLine("本机视觉模型输出 "+result);
            if(!result.Contains("5724"))throw new Exception("模型没有正确读出数字");
            await Click(w,"#local-ocr");
            await Wait(w,"q('#local-ocr').getAttribute('aria-pressed')==='true'");
            await Click(w,"#vision-read");
            await Wait(w,"q('#image-state').textContent.includes('本次结果')&&q('#image-text').value.includes('5724')");
            await Click(w,"#task [data-act=dismiss]");
            await Wait(w,"!q('#modal').open&&!q('#snip-image')&&q('#source').value.includes('梯度')&&!q('#source').value.includes('5724')");
            Console.WriteLine("悬浮恢复、模型读图、重新查看本机文字和取消通过");
        }

        static async Task CheckImageDraft(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"打开问答历史");
            await Wait(w,"!q('#dock').hidden");
            await Js(w,"const input=q('#draft');input.value='请解释这段话';input.dispatchEvent(new Event('input',{bubbles:true}));return true;");
            var image=PublicDocument("训练时，优化器根据梯度调整模型参数。");
            var clip=new DataObject();
            clip.SetData("PNG",new MemoryStream(Convert.FromBase64String(image.data)));
            w.DeliverPicture((ReadingImage)w.PasteMaterial(clip,true));
            await Wait(w,"q('#image-text')?.value.includes('梯度')&&q('#task [type=submit]').textContent==='加入追问'",25);
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&q('#draft').value.startsWith('请解释这段话\\n')&&q('#draft').value.includes('梯度')");
            await Task.Delay(250);
            var second=new DataObject();
            using(var bytes=new MemoryStream(Convert.FromBase64String(image.data))){
                second.SetImage(Image.FromStream(bytes));
                w.DeliverPicture((ReadingImage)w.PasteMaterial(second,true));
            }
            await Wait(w,"q('#image-text')?.value.includes('梯度')&&!q('#task [type=submit]').disabled",25);
            await Click(w,"[data-target=capture]");
            await Click(w,"#task [type=submit]");
            await Wait(w,"!q('#modal').open&&!q('#capture').hidden&&q('#source').value.includes('梯度')");
            await Click(w,"[data-act=cancel-pick]");
            await Wait(w,"q('#capture').hidden&&q('#draft').value.includes('请解释这段话')");
            Console.WriteLine("PNG 和位图读取、追加追问、切换新原文及保留草稿通过");
        }
        static int Coords(Point p){return (p.Y<<16)|(p.X&65535);}
        static async Task CheckRegion(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动选区测试");
            var bounds=new Rectangle(-500,-300,1500,900);
            if(ScreenRegion.SelectionBetween(new Point(100,200),new Point(-250,-30),bounds)!=new Rectangle(-250,-30,350,230))throw new Exception("反向选区异常");
            using(var sheet=new Form{Text="句读公开例句测试",FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.CenterScreen,
                Size=new Size(850,134),ShowInTaskbar=false,TopMost=true,BackColor=Color.White})
            using(var font=new Font("Microsoft YaHei UI",24))
            using(var timer=new Timer{Interval=280}){
                sheet.Controls.Add(new Label{Dock=DockStyle.Fill,Font=font,ForeColor=Color.Black,BackColor=Color.White,TextAlign=ContentAlignment.MiddleCenter,
                    Text="训练时，优化器根据梯度调整模型参数。"});
                sheet.Show();
                sheet.Refresh();
                bool cancel=true;
                timer.Tick+=(sender,e)=>{
                    var overlay=Application.OpenForms.OfType<ScreenRegion>().FirstOrDefault();
                    if(overlay==null||!overlay.Visible)return;
                    timer.Stop();
                    if(cancel){SendMessage(overlay.Handle,0x100,27,0);return;}
                    var a=overlay.PointToClient(sheet.PointToScreen(new Point(8,8)));
                    var b=overlay.PointToClient(sheet.PointToScreen(new Point(sheet.ClientSize.Width-8,sheet.ClientSize.Height-8)));
                    SendMessage(overlay.Handle,0x201,1,Coords(b));
                    SendMessage(overlay.Handle,0x200,1,Coords(a));
                    SendMessage(overlay.Handle,0x202,0,Coords(a));
                };
                timer.Start();
                await Click(w,"#take-snip");
                await Until(()=>Task.FromResult(!timer.Enabled&&w.Visible),10,"取消选区并返回");
                await Wait(w,"!q('#modal').open&&!q('#source').value");
                cancel=false;
                timer.Start();
                SendMessage(w.Handle,0x312,3,0);
                await Until(()=>Task.FromResult(!timer.Enabled&&w.Visible),10,"从快捷键完成选区");
                await Wait(w,"q('#snip-image')?.naturalWidth>0&&q('#image-text')?.value.includes('梯度')",25);
                await Click(w,"#task [data-act=dismiss]");
                Console.WriteLine("区域选择、取消、快捷键、反向拖动、Windows 取字和关闭预览通过");
            }
        }
    }
}
