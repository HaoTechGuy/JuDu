using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace JuDu {
    internal sealed class ReaderCover:Panel {
        readonly Bitmap logo;
        readonly Font body;
        readonly Button reload,hide;
        bool error;
        public ReaderCover(string dir,Action retry,Action tray,Color paper,Color ink){
            Name="ReaderCover";
            AccessibleName="正在打开句读";
            Dock=DockStyle.Fill;
            BackColor=paper;
            ForeColor=ink;
            DoubleBuffered=true;
            ResizeRedraw=true;
            logo=new Bitmap(Path.Combine(dir,"brand","judu.png"));
            body=new Font("Microsoft YaHei UI",10);
            reload=new Button{Text="重新加载",Visible=false,AutoSize=true,Font=body};
            hide=new Button{Text="隐藏到托盘",Visible=false,AutoSize=true,Font=body};
            foreach(var button in new[]{reload,hide}){
                button.FlatStyle=FlatStyle.Flat;
                button.UseVisualStyleBackColor=false;
            }
            reload.Click+=(s,e)=>retry();
            hide.Click+=(s,e)=>tray();
            Controls.AddRange(new Control[]{reload,hide});
        }
        public void Begin(){
            error=false;
            AccessibleName="正在恢复阅读";
            reload.Visible=hide.Visible=false;
            Visible=true;
            BringToFront();
            Refresh();
        }
        public void Failed(){
            error=true;
            AccessibleName="阅读界面未能加载";
            reload.Visible=hide.Visible=true;
            reload.Location=new Point(Width/2-reload.Width-6,Height/2+50);
            hide.Location=new Point(Width/2+6,Height/2+50);
            Show();
            BringToFront();
            Refresh();
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            int edge=(int)Math.Round(46*e.Graphics.DpiX/96.0);
            int bottom=ClientSize.Height/2;
            e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
            e.Graphics.DrawImage(logo,(Width-edge)/2,bottom-edge,edge,edge);
            var text=error?"阅读界面未能加载":"正在恢复阅读…";
            TextRenderer.DrawText(e.Graphics,text,body,new Rectangle(0,bottom+9,Width,body.Height+6),
                ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        }
        protected override void Dispose(bool disposing){
            if(disposing){logo.Dispose();body.Dispose();}
            base.Dispose(disposing);
        }
    }
}
