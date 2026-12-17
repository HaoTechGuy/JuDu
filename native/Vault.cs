using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Linq;
using System.Windows.Forms;

namespace JuDu {
    // 每个归档主题单独存储，当前主题、目录和快速变化的输入分别提交。
    internal sealed class Vault {
        internal readonly string Root;
        internal int Snapshots {get;private set;}
        internal int Journals {get;private set;}
        internal long BytesWritten {get;private set;}
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        const int Limit=48*1024*1024;
        public Vault(string root){
            Root=Path.Combine(root,"data","v2");
            Directory.CreateDirectory(Path.Combine(Root,"topics"));
        }
        string Part(string key){return Path.Combine(Root,key+".dat");}
        static byte[] Pack(string text){
            var raw=Utf8.GetBytes(text);
            if(raw.Length>Limit)throw new InvalidDataException("当前主题超过 48 MB，请导出历史并新建主题。");
            using(var mem=new MemoryStream()) {
                using(var zip=new GZipStream(mem,CompressionLevel.Fastest,true))zip.Write(raw,0,raw.Length);
                return ProtectedData.Protect(mem.ToArray(),null,DataProtectionScope.CurrentUser);
            }
        }
        static string ReadFile(string path){
            if(!File.Exists(path))return null;
            if(new FileInfo(path).Length>Limit+1024*1024)throw new InvalidDataException("本机文件超出允许的大小。");
            var bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
            using(var mem=new MemoryStream(bytes))
            using(var zip=new GZipStream(mem,CompressionMode.Decompress))
            using(var output=new MemoryStream()){
                byte[] buffer=new byte[32768];
                int n;
                while((n=zip.Read(buffer,0,buffer.Length))>0){
                    if(output.Length+n>Limit)throw new InvalidDataException("本机文件解压后超过允许的大小。");
                    output.Write(buffer,0,n);
                }
                return Utf8.GetString(output.ToArray());
            }
        }
        public static void Atomic(string path,byte[] data,string backup=null) {
            var pending=path+"."+Guid.NewGuid().ToString("N")+".new";
            using(var stream=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                stream.Write(data,0,data.Length);
                stream.Flush(true);
            }
            if(File.Exists(path))File.Replace(pending,path,backup);
            else File.Move(pending,path);
        }
        public string Current(){return ReadFile(Part("workspace"));}
        public string Journal(){return ReadFile(Part("input"));}
        public void PreserveInput(){
            var file=Part("input");
            if(File.Exists(file))File.Move(file,Part("input-preserved-"+Guid.NewGuid().ToString("N")));
        }
        public string Previous(){return ReadFile(Part("previous"));}
        public bool HasPrevious {get{return File.Exists(Part("previous"));}}
        public bool HasWorkspace {get{return File.Exists(Part("workspace"));}}
        public void Recover(){
            var text=Previous();
            if(text==null)throw new InvalidOperationException("没有可用的历史副本。");
            Atomic(Part("workspace"),Pack(text));
            if(File.Exists(Part("input")))File.Delete(Part("input"));
        }
        public void Commit(string text,bool input){
            var bytes=Pack(text);
            Atomic(Part(input?"input":"workspace"),bytes,input?null:Part("previous"));
            BytesWritten+=bytes.Length;
            if(input)Journals++;else Snapshots++;
        }
        public string Archive(string text){
            string id=Guid.NewGuid().ToString("N");
            Atomic(Part("topics\\"+id),Pack(text));
            return id;
        }
        public string LoadTopic(string id){
            var key=Guid.ParseExact(id,"N").ToString("N");
            string text=ReadFile(Part("topics\\"+key));
            if(text==null)throw new FileNotFoundException("本机找不到这份主题记录。");
            return text;
        }
        // 只清理当前目录和上一次完整目录均不再引用的主题。
        public void Collect(){
            var live=Current();
            if(live==null)return;
            var older=Previous()??String.Empty;
            foreach(string file in Directory.EnumerateFiles(Path.Combine(Root,"topics"),"*.dat")){
                var key=Path.GetFileNameWithoutExtension(file);
                Guid parsed;
                if(Guid.TryParseExact(key,"N",out parsed)&&!live.Contains(key)&&!older.Contains(key))File.Delete(file);
            }
        }
        public bool Export(IWin32Window owner,string title,string text){
            var safe=String.Concat(title.Where(ch=>!Path.GetInvalidFileNameChars().Contains(ch))).Trim();
            using(var dialog=new SaveFileDialog()){
                dialog.FileName="句读-"+(safe.Length>45?safe.Substring(0,45):safe)+".md";
                dialog.Filter="Markdown 文件 (*.md)|*.md";
                dialog.DefaultExt="md";
                dialog.OverwritePrompt=true;
                dialog.RestoreDirectory=true;
                if(dialog.ShowDialog(owner)!=DialogResult.OK)return false;
                Atomic(dialog.FileName,Utf8.GetBytes(text));
                return true;
            }
        }
    }
}
