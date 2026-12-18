using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static ReadingImage SampleText(string text,int pixels,string family,bool dark,int margin){
            var lines=text.Split('\n');
            var flags=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
            using(var font=new Font(family,pixels,FontStyle.Regular,GraphicsUnit.Pixel)){
                int row=font.Height+6;
                int width=lines.Max(line=>TextRenderer.MeasureText(line,font,Size.Empty,flags).Width)+margin*2;
                using(var page=new Bitmap(width,lines.Length*row+margin*2))
                using(var graphics=Graphics.FromImage(page)){
                    var ink=dark?Color.FromArgb(221,229,232):Color.FromArgb(25,35,43);
                    var bg=dark?Color.FromArgb(27,34,36):Color.FromArgb(252,251,247);
                    graphics.Clear(bg);
                    for(int j=0;j<lines.Length;j++)
                        TextRenderer.DrawText(graphics,lines[j],font,new Point(margin,margin+j*row),ink,bg,flags);
                    return ReadingImage.Encode(page);
                }
            }
        }

        static int EditDistance(string a,string b){
            var costs=Enumerable.Range(0,b.Length+1).ToArray();
            for(int i=1;i<=a.Length;i++){
                int diagonal=costs[0];
                costs[0]=i;
                for(int j=1;j<=b.Length;j++){
                    int last=costs[j];
                    costs[j]=Math.Min(Math.Min(costs[j]+1,costs[j-1]+1),diagonal+(a[i-1]==b[j-1]?0:1));
                    diagonal=last;
                }
            }
            return costs[b.Length];
        }
        static string WithoutSpaces(string s){return String.Concat(s.Where(c=>!Char.IsWhiteSpace(c)));}
        static async Task CheckAccuracy(){
            string[] examples={
                "在阅读论文时，请先明确作者使用的假设和适用范围。",
                "资产负债表、利润表和现金流量表需要结合起来看。",
                "本次采样时间为 2026-12-18，采样频率为 50 Hz。",
                "Accuracy depends on the quality of the input.",
                "人工智能（AI）与计算机辅助设计 CAD",
                "比较 0.008、3.14159 和 98.75% 的书写方式。",
                "在电磁仿真中，材料的选择会影响结果。\n请核对单位、网格和边界条件。",
                "初始条件给出起点的状态。\n边界条件描述边界上的约束。\n两者都需要检查。"
            };
            int count=0,symbols=0,raw=0,basic=0,advanced=0,rawBasic=0,rawAdvanced=0;
            var timer=new Stopwatch();
            using(var service=new Service(root,dir)){
                foreach(int px in new[]{12,15,18})foreach(var text in examples){
                    var image=SampleText(text,px,px==12?"SimSun":"Microsoft YaHei UI",px==15,px==12?6:14);
                    string system=await ReadingImage.ReadText(image.data);
                    timer.Start();
                    var result=(System.Collections.Generic.Dictionary<string,object>)await service.Recognize(image);
                    timer.Stop();
                    var enhanced=(string)result["text"];
                    count++;
                    raw+=text.Length;
                    symbols+=WithoutSpaces(text).Length;
                    basic+=EditDistance(WithoutSpaces(text),WithoutSpaces(system));
                    advanced+=EditDistance(WithoutSpaces(text),WithoutSpaces(enhanced));
                    rawBasic+=EditDistance(text,system);
                    rawAdvanced+=EditDistance(text,enhanced);
                    Console.WriteLine("样本 {0}，字号 {1}，系统与增强编辑距离 {2} / {3}",count,px,EditDistance(text,system),EditDistance(text,enhanced));
                }
                Console.WriteLine("样本 {0}，全部字符 {1}，系统 {2}，增强 {3}，非空白字符 {4}，系统 {5}，增强 {6}，增强总耗时 {7} ms",count,raw,rawBasic,rawAdvanced,symbols,basic,advanced,timer.ElapsedMilliseconds);
                var longPage=SampleText(String.Join("\n",Enumerable.Range(1,100).Select(n=>"第 "+n.ToString("D3")+" 行  请选择需要阅读的内容。")),18,"Microsoft YaHei UI",false,12);
                var rows=(System.Collections.Generic.Dictionary<string,object>)await service.Recognize(longPage);
                var lines=((string)rows["text"]).Split('\n');
                Console.WriteLine("长图 100 行，返回 {0} 行",lines.Length);
                if(lines.Length!=100||!lines.First().Contains("001")||!lines.Last().Contains("100"))throw new Exception("长图首尾或行数不符合原文");
            }
            if(advanced>=basic||rawAdvanced>=rawBasic)throw new Exception("请复查系统与增强取字的对照结果");
        }
    }
}
