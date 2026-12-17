using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace JuDu {
    internal sealed class ReadingImage {
        public string id {get;private set;}
        public string data {get;private set;}
        public int width {get;private set;}
        public int height {get;private set;}
        const int MaxBytes=8*1024*1024,MaxEdge=2560;

        public static ReadingImage Encode(Image original){
            if(original==null)throw new ArgumentException("无法读取图片，请复制图片后重试。");
            if((long)original.Width*original.Height>64000000)throw new ArgumentException("图片尺寸过大，请截取需要的部分。");
            var factor=Math.Min(1.0,MaxEdge/(double)Math.Max(original.Width,original.Height));
            int w=Math.Max(1,(int)Math.Round(factor*original.Width));
            int h=Math.Max(1,(int)Math.Round(factor*original.Height));
            using(var bitmap=new Bitmap(w,h,PixelFormat.Format24bppRgb))
            using(var stream=new MemoryStream()){
                using(var g=Graphics.FromImage(bitmap)){
                    g.Clear(Color.White);
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(original,new Rectangle(0,0,w,h),0,0,original.Width,original.Height,GraphicsUnit.Pixel);
                }
                bitmap.Save(stream,ImageFormat.Png);
                if(stream.Length>MaxBytes)throw new ArgumentException("图片超过 8 MiB，请重新截取较小的区域。");
                return new ReadingImage{id=Guid.NewGuid().ToString("N"),width=w,height=h,data=Convert.ToBase64String(stream.GetBuffer(),0,(int)stream.Length)};
            }
        }

        public static async Task<string> ReadText(string data){
            if(String.IsNullOrEmpty(data)||data.Length>11184812)throw new ArgumentException("图片数据无效或过大。");
            var engine=OcrEngine.TryCreateFromUserProfileLanguages();
            if(engine==null)throw new InvalidOperationException("请在 Windows 语言设置中安装文字识别组件。");
            using(var stream=new MemoryStream(Convert.FromBase64String(data),false))
            using(var input=stream.AsRandomAccessStream()){
                var decoder=await BitmapDecoder.CreateAsync(input);
                if(decoder.PixelWidth>MaxEdge||decoder.PixelHeight>MaxEdge)throw new InvalidOperationException("图片分辨率过高，请重新选择区域。");
                using(var bitmap=await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore)){
                    var text=await engine.RecognizeAsync(bitmap);
                    return String.Join("\n",text.Lines.Select(line=>JoinWords(line.Text))).Trim();
                }
            }
        }
        static string JoinWords(string line){
            return Regex.Replace(line,@"(?<=[\u3400-\u9fff\u3000-\u303f\uff00-\uffef]) +(?=[\u3400-\u9fff\u3000-\u303f\uff00-\uffef])","");
        }
    }
}
