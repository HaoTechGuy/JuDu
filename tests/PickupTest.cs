using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static readonly string[] phrases={
            "  波传播时，场的方向怎样变化？  ",
            "第一行：方法\n第二行：实验条件\n第三行：结果",
            "    return loss * 0.25;",
            "混合排版 AI 与 CAD，数值为 3.14%。",
            ""
        };
        static int SelectionEditor(){
            using(var form=new Form{ShowInTaskbar=false,Opacity=0,Width=600,Height=500}){
                foreach(var phrase in phrases){
                    var box=new RichTextBox{Text="前面"+phrase+"后面",Height=65,Dock=DockStyle.Top,HideSelection=false};
                    form.Controls.Add(box);
                    box.Select(2,phrase.Length);
                }
                form.Shown+=(s,e)=>{
                    Console.WriteLine(form.Handle.ToInt64());
                    foreach(Control box in form.Controls)Console.WriteLine(box.Handle.ToInt64());
                    Console.Out.Flush();
                };
                using(var timer=new Timer{Interval=20000}){
                    timer.Tick+=(s,e)=>form.Close();
                    timer.Start();
                    Application.Run(form);
                }
            }
            return 0;
        }
        static int CheckSelections(){
            var info=new ProcessStartInfo(Application.ExecutablePath,"editor-selection"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true
            };
            using(var editor=Process.Start(info)){
                int errors=0;
                var owner=new IntPtr(long.Parse(editor.StandardOutput.ReadLine()));
                var previous=IntPtr.Zero;
                foreach(var expected in phrases){
                    var handle=new IntPtr(long.Parse(editor.StandardOutput.ReadLine()));
                    var actual=ReaderWindow.Selection(handle,owner);
                    if(previous!=IntPtr.Zero&&ReaderWindow.Selection(handle,previous)!="")throw new Exception("选区来自其他控件");
                    previous=handle;
                    if(actual!=expected)errors++;
                    Console.WriteLine("选中 {0} 字符，读取 {1} 字符，相同={2}",expected.Length,actual.Length,expected==actual);
                }
                if(!editor.HasExited)editor.Kill();
                return errors==0?0:1;
            }
        }
    }
}
