using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("句读")]
[assembly: AssemblyProduct("句读桌面阅读器")]
[assembly: AssemblyVersion("1.8.0.0")]
[assembly: AssemblyFileVersion("1.8.0.0")]
[assembly: AssemblyInformationalVersion("1.8.0")]
namespace JuDu {
    internal static class Boot {
        static string Digest(HashAlgorithm hash,Stream data){
            return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");
        }
        static bool Matches(string path,string expected,HashAlgorithm hash){
            if(!File.Exists(path))return false;
            using(var disk=File.OpenRead(path))return Digest(hash,disk)==expected;
        }
        internal static string ExtractFiles(string root,string archive,string folder) {
            var assembly=Assembly.GetExecutingAssembly();
            using(var manifest=assembly.GetManifestResourceStream(archive+".json"))
            using(var hash=new SHA256Cng()) {
                string id=Digest(hash,manifest).Substring(0,20);
                manifest.Position=0;
                Dictionary<string,string> hashes;
                using(var reader=new StreamReader(manifest))
                    hashes=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());
                string dir=Path.Combine(root,folder,id);
                using(var zip=new ZipArchive(assembly.GetManifestResourceStream(archive),ZipArchiveMode.Read)) {
                    foreach(var entry in zip.Entries) {
                        if(String.IsNullOrEmpty(entry.Name))continue;
                        var path=Path.GetFullPath(Path.Combine(dir,entry.FullName));
                        if(!path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                        string expected=hashes[entry.FullName];
                        if(Matches(path,expected,hash))continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        entry.ExtractToFile(path,true);
                        if(!Matches(path,expected,hash))throw new InvalidDataException("本机组件校验失败 "+entry.Name);
                    }
                }
                return dir;
            }
        }
        public static string Extract(string root){
            string dir=ExtractFiles(root,"assets.zip","runtime");
            AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
                string name=new AssemblyName(e.Name).Name;
                if(name!="Microsoft.Web.WebView2.Core" && name!="Microsoft.Web.WebView2.WinForms")return null;
                return Assembly.LoadFrom(Path.Combine(dir,name+".dll"));
            };
            return dir;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Run(string root,string dir,EventWaitHandle wake) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            CoreWebView2Environment.SetLoaderDllFolderPath(dir);
            bool startAsBadge=Array.IndexOf(Environment.GetCommandLineArgs(),"--mini")>=0;
            bool startInTray=Array.IndexOf(Environment.GetCommandLineArgs(),"--tray")>=0;
            using(var window=new ReaderWindow(root,dir,startAsBadge,startInTray)) {
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"--maximized")>=0)
                    window.Shown+=(s,e)=>window.BeginInvoke((Action)(()=>window.WindowState=FormWindowState.Maximized));
                var listener=ThreadPool.RegisterWaitForSingleObject(wake,(state,timeout)=>{
                    if(window.IsHandleCreated && !window.IsDisposed)window.BeginInvoke((Action)window.Reveal);
                },null,-1,false);
                Application.Run(window);
                listener.Unregister(null);
            }
        }
        [STAThread]
        static void Main() {
            bool owner;
            using(var mutex=new Mutex(true,@"Local\JuDuReader-9b4136",out owner))
            using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\JuDuReader-Wake-9b4136")) {
                if(!owner){
                    EventWaitHandle active;
                    if(EventWaitHandle.TryOpenExisting(@"Local\JuDuReader-v2",out active)){
                        active.Dispose();
                        wake.Set();
                    }else MessageBox.Show("旧版句读正在运行。请在旧版窗口右上角点击关闭，再打开新版。阅读记录会在首次启动时自动迁移。","句读");
                    return;
                }
                string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"JuDuReader");
                try {using(var mark=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\JuDuReader-v2"))Run(root,Extract(root),wake);}
                catch(Exception e){MessageBox.Show(e.GetBaseException().Message,"句读启动失败",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            }
        }
    }
}
