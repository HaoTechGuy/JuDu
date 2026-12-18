using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace JuDu {
    internal static partial class DesktopTest {
        static int CheckResourceSpeed(){
            foreach(var name in new[]{"assets","ocr"}){
                var folder=name=="assets"?"runtime":"ocr";
                var archive=name+".zip";
                var path=Boot.ExtractFiles(root,archive,folder);
                var samples=new long[7];
                var watch=new Stopwatch();
                for(int i=0;i<samples.Length;i++){
                    watch.Restart();
                    Boot.ExtractFiles(root,archive,folder);
                    samples[i]=watch.ElapsedMilliseconds;
                }
                Array.Sort(samples);
                Console.WriteLine(name+" 复用资源校验用时（毫秒） "+String.Join(", ",samples));
                var file=Path.Combine(path,name=="assets"?"reader.mjs":"ocr.cjs");
                var before=File.ReadAllBytes(file);
                using(var local=File.OpenWrite(file))local.WriteByte((byte)(before[0]^1));
                Boot.ExtractFiles(root,archive,folder);
                if(!System.Linq.Enumerable.SequenceEqual(before,File.ReadAllBytes(file)))throw new Exception("资源内容未恢复");
            }
            return 0;
        }
        static async Task CheckReadingSpeed(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"打开公开阅读记录");
            await Wait(w,"q('#answer [data-act=read-original]')");
            await Click(w,"#answer [data-act=read-original]");
            await Wait(w,"q('#answer .word')");
            await Click(w,"#answer .word");
            await Wait(w,"!q('#meaning').hidden");
            await Click(w,"#meaning [data-act=dismiss-term]");
            await Task.Delay(650);
            for(int i=0;i<3;i++){
                var result=await Js(w,"const a=q('#answer .quote'),logo=q('#bar svg'),samples=[];"+
                    "for(let j=0;j<24;j++){const start=performance.now();click('#answer .word');"+
                    "if(!q('#meaning').offsetHeight||!q('#answer .marked'))return false;"+
                    "click('#meaning [data-act=dismiss-term]');if(q('#meaning').offsetHeight||!q('#answer').clientHeight)return false;"+
                    "samples.push(performance.now()-start)}samples.sort((a,b)=>a-b);"+
                    "return {medianMs:samples[12].toFixed(2),p95Ms:samples[22].toFixed(2),keptQuote:a===q('#answer .quote'),keptIcon:logo===q('#bar svg')};");
                if(result=="false")throw new Exception("术语展开没有完成");
                Console.WriteLine("点词和返回原文 "+result);
                await Task.Delay(600);
            }
        }
    }
}
