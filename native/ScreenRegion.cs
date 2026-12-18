using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal sealed class ScreenRegion : Form {
        const int MinEdge=8;
        readonly Font tipFont=new Font("Microsoft YaHei UI",11);
        readonly Rectangle display;
        Point start;
        bool dragging,finished;
        public Rectangle Selection {get;private set;}

        public ScreenRegion(){
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;
            Bounds=SystemInformation.VirtualScreen;
            var screen=Screen.FromPoint(Cursor.Position).WorkingArea;
            display=new Rectangle(screen.X-Left,screen.Y-Top,screen.Width,screen.Height);
            TopMost=true;
            KeyPreview=true;
            Cursor=Cursors.Cross;
            BackColor=Color.FromArgb(8,23,24);
            TransparencyKey=Color.Fuchsia;
            Opacity=.42;
            DoubleBuffered=true;
            AccessibleName="截图，拖动选择区域，Esc 取消";
        }
        protected override void OnShown(EventArgs e){
            base.OnShown(e);
            Activate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Right){Complete(false);return;}
            if(e.Button!=MouseButtons.Left)return;
            start=e.Location;
            dragging=Capture=true;
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(!dragging)return;
            Selection=SelectionBetween(start,e.Location,ClientRectangle);
            Invalidate();
        }
        internal static Rectangle SelectionBetween(Point a,Point b,Rectangle limit){
            return Rectangle.Intersect(limit,Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)));
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(!dragging||e.Button!=MouseButtons.Left)return;
            Selection=SelectionBetween(start,e.Location,ClientRectangle);
            Complete(Selection.Width>=MinEdge&&Selection.Height>=MinEdge);
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(e.KeyCode==Keys.Escape){e.Handled=true;Complete(false);return;}
            base.OnKeyDown(e);
        }
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            if(Visible&&!finished)Complete(false);
        }
        void Complete(bool success){
            if(finished)return;
            finished=true;
            dragging=Capture=false;
            if(success)Selection=RectangleToScreen(Selection);
            DialogResult=success?DialogResult.OK:DialogResult.Cancel;
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            if(dragging){
                e.Graphics.FillRectangle(Brushes.Fuchsia,Selection);
                using(var border=new Pen(Color.Aquamarine,3))e.Graphics.DrawRectangle(border,Selection);
            }
            string text=dragging?Selection.Width+" × "+Selection.Height+"    松开鼠标完成":"拖动选择截图区域    ·    Esc 或右键取消";
            var size=TextRenderer.MeasureText(text,tipFont);
            int x=dragging?Selection.Left:display.X+(display.Width-size.Width)/2;
            int y=dragging?Selection.Top-size.Height-26:display.Top+32;
            if(y<0&&dragging)y=Selection.Bottom+6;
            var tip=new Rectangle(Math.Max(0,Math.Min(x,Width-size.Width-26)),Math.Max(0,Math.Min(y,Height-size.Height-16)),size.Width+24,size.Height+14);
            e.Graphics.FillRectangle(Brushes.Black,tip);
            TextRenderer.DrawText(e.Graphics,text,tipFont,tip,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        protected override void Dispose(bool disposing){
            if(disposing)tipFont.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed partial class ReaderWindow {
        [DllImport("dwmapi.dll")] static extern int DwmFlush();
        bool snipping;
        ReadingImage picture;
        string visionJob;

        internal static ReadingImage CaptureArea(Rectangle area){
            if(area.Width<1||area.Height<1||(long)area.Width*area.Height>24000000)
                throw new ArgumentException("请选择小于 2400 万像素的区域。");
            using(var image=new Bitmap(area.Width,area.Height,PixelFormat.Format24bppRgb)){
                using(var g=Graphics.FromImage(image))g.CopyFromScreen(area.Location,Point.Empty,area.Size,CopyPixelOperation.SourceCopy);
                return ReadingImage.Encode(image);
            }
        }
        async Task<ReadingImage> SelectArea(){
            if(snipping||service.Busy||exiting||picture!=null)throw new InvalidOperationException("请先完成当前操作。");
            snipping=true;
            var wasReading=!mini;
            var wasBadge=IsMini;
            idle.Stop();
            try{
                if(wasReading)Hide();
                if(wasBadge)Badge.Hide();
                Rectangle area;
                using(var selection=new ScreenRegion()){
                    if(selection.ShowDialog()!=DialogResult.OK)return null;
                    area=selection.Selection;
                }
                // 遮罩和句读都退出屏幕后，仅读取用户选定的像素区域。
                Marshal.ThrowExceptionForHR(DwmFlush());
                return await Task.Run(()=>CaptureArea(area));
            }finally{
                snipping=false;
                if(!exiting){
                    if(wasReading){Show();Activate();}
                    else{
                        if(wasBadge&&IsMini)Badge.Present(BadgeAnchor(),WindowKey?prefs.toggle:"");
                        StartSleep();
                    }
                }
            }
        }
        internal void DeliverPicture(ReadingImage image){
            if(image==null||exiting)return;
            picture=image;
            var payload=new {op="picture",image};
            if(mini||!painted)queuedPickup=payload;
            else Send(payload);
            Reveal();
        }
        async void SnipShortcut(){
            if(snipping||exiting)return;
            if(!mini){
                if(loaded&&painted)Send(new {op="snip-request"});
                return;
            }
            if(service.Busy||picture!=null){Reveal();return;}
            try{DeliverPicture(await SelectArea());}
            catch(Exception error){
                queuedPickup=new {op="snip-error",error=error.GetBaseException().Message};
                Reveal();
            }
        }
        ReadingImage CurrentPicture(string id){
            if(picture==null||picture.id!=id)throw new InvalidOperationException("本次截图已关闭。");
            return picture;
        }
        internal object PasteMaterial(IDataObject clipboard,bool imageOnly){
            if(clipboard==null)throw new InvalidOperationException("请先复制文字或图片。");
            if(!imageOnly&&clipboard.GetDataPresent(DataFormats.UnicodeText))return clipboard.GetData(DataFormats.UnicodeText);
            if(clipboard.GetDataPresent("PNG")){
                using(var bytes=clipboard.GetData("PNG") as Stream){
                    if(bytes==null||bytes.Length>32*1024*1024)throw new InvalidOperationException("请选择较小的 PNG 图片。");
                    bytes.Position=0;
                    using(var image=Image.FromStream(bytes))return picture=ReadingImage.Encode(image);
                }
            }
            if(!clipboard.GetDataPresent(DataFormats.Bitmap))throw new InvalidOperationException("请先复制文字或图片。");
            using(var image=clipboard.GetData(DataFormats.Bitmap) as Image)return picture=ReadingImage.Encode(image);
        }
        async Task<object> ReadPicture(string id,string question,bool local){
            var image=CurrentPicture(id);
            if(visionJob!=null||service.Busy)throw new InvalidOperationException("请等待当前请求结束。");
            visionJob=id;
            try{
                if(local)return await service.Recognize(image);
                return await service.Ask(new{kind="vision",data=image.data,question},service.Config);
            }finally{visionJob=null;}
        }
        void ReleasePicture(string id){
            if(visionJob==id)service.Cancel();
            if(picture!=null&&picture.id==id)picture=null;
        }
    }
}
