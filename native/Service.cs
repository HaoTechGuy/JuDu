using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Security.Cryptography;

namespace JuDu {
    internal class Options {
        public const string Lab="https://token.pjlab.org.cn/v1";
        public string provider {get;set;}
        public string url {get;set;}
        public string model {get;set;}
        public string vision {get;set;}
        public bool env {get;set;}
        public bool json {get;set;}
        public bool schema {get;set;}
        public string token {get;set;}
        public bool erase {get;set;}
        public Options() {
            provider="deepinfer";url=Lab;model="deepseek-v4.1-flash";
            env=HasEnv("DEEPINFER_API_KEY");json=true;
        }
        public static bool HasEnv(string key){return !String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key));}
        public object View(){return new {provider,url,model,vision,env,json,schema,hasKey=!String.IsNullOrEmpty(token),hasEnv=HasEnv("DEEPSEEK_API_KEY"),hasLab=HasEnv("DEEPINFER_API_KEY")};}
        public Options Prepare(Options previous,bool listing=false,bool saving=false) {
            url=(url??"").Trim().TrimEnd('/');
            model=(model??"").Trim();
            vision=(vision??"").Trim();
            if(vision.Length>160)throw new ArgumentException("请检查图片模型名称。");
            token=(token??"").Trim();
            if(url.EndsWith("/chat/completions",StringComparison.Ordinal))url=url.Substring(0,url.Length-"/chat/completions".Length);
            Uri u;
            if(!Uri.TryCreate(url,UriKind.Absolute,out u)||!String.IsNullOrEmpty(u.Query+u.UserInfo+u.Fragment)||
               !(u.Scheme=="https"||(u.Scheme=="http" && u.IsLoopback)))
                throw new ArgumentException("请填写 HTTPS 地址或本机 HTTP 地址。");
            if(u.Host=="token.pjlab.org.cn" && u.AbsolutePath.IndexOf("/portal/",StringComparison.OrdinalIgnoreCase)>=0)
                throw new ArgumentException("这是密钥管理网页。请填写 DeepInfer 接入说明中的 Base URL。");
            if(env && !(url==Lab||url=="https://api.deepseek.com"||url=="https://api.deepseek.com/v1"))throw new ArgumentException("请为自定义接口填写独立的密钥。");
            bool same=provider==previous.provider&&url==previous.url;
            bool clear=saving&&same&&erase&&!env;
            if(erase&&!clear)throw new ArgumentException("清除密钥时请直接保存设置。");
            if(env||clear)token="";
            if(!env&&!clear&&same&&String.IsNullOrEmpty(token))token=previous.token;
            if(!listing && String.IsNullOrWhiteSpace(model))throw new ArgumentException("请填写模型名称。");
            string variable=url==Lab?"DEEPINFER_API_KEY":"DEEPSEEK_API_KEY";
            if(env&&!HasEnv(variable))throw new ArgumentException("没有读取到 "+variable+"，请检查环境变量。");
            if(!clear&&!env&&!u.IsLoopback&&String.IsNullOrEmpty(token))throw new ArgumentException("请填写此接口的 API Key。");
            erase=false;
            return this;
        }
    }
    internal class Request {
        public int id {get;set;}
        public int epoch {get;set;}
        public int position {get;set;}
        public int dx {get;set;}
        public int dy {get;set;}
        public string op {get;set;}
        public string[] bindings {get;set;}
        public string text {get;set;}
        public string name {get;set;}
        public bool flag {get;set;}
        public Options config {get;set;}
        public object job {get;set;}
    }
    internal class Reply {
        public string error {get;set;}
        public object value {get;set;}
        public object progress {get;set;}
    }
    internal sealed class Service : IDisposable {
        public static readonly JavaScriptSerializer Json=new JavaScriptSerializer {MaxJsonLength=64000000,RecursionLimit=128};
        private static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
        readonly string data, worker, searchWorker;
        readonly Lazy<Task<string>> recognition;
        public Options Config;
        public SearchPreferences SearchConfig {get;private set;}
        public readonly Vault Storage;
        Process running;
        bool canceled,preparing,searching;
        public Service(string root,string dir){
            data=Path.Combine(root,"data");
            Directory.CreateDirectory(data);
            Storage=new Vault(root);
            worker=Path.Combine(dir,"reader.mjs");
            searchWorker=Path.Combine(dir,"search.mjs");
            recognition=new Lazy<Task<string>>(()=>Task.Run(()=>Path.Combine(Boot.ExtractFiles(root,"ocr.zip","ocr"),"ocr.cjs")));
            var saved=Read("settings-v2")??Read("settings");
            Config=saved==null?new Options():Json.Deserialize<Options>(saved);
            var search=Read("web-search-v1");
            SearchConfig=search==null?new SearchPreferences():Json.Deserialize<SearchPreferences>(search);
        }
        public string Read(string name) {
            var path=Path.Combine(data,name+".dat");
            if(!File.Exists(path))return null;
            return Utf8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser));
        }
        public void Save(string name,string content) {
            var path=Path.Combine(data,name+".dat");
            var bytes=ProtectedData.Protect(Utf8.GetBytes(content),null,DataProtectionScope.CurrentUser);
            Vault.Atomic(path,bytes);
        }
        public void Configure(Options o) {
            o.Prepare(Config,saving:true);
            Save("settings-v2",Json.Serialize(o));
            Config=o;
        }
        public void Cancel(){
            if(preparing)canceled=true;
            if(running!=null&&!running.HasExited){canceled=true;running.Kill();}
        }
        public bool Busy {get{return running!=null||preparing;}}
        public event Action<object> Progress;
        async Task<Reply> ReadOutput(StreamReader output){
            Reply result=null;
            string line;
            while((line=await output.ReadLineAsync())!=null){
                if(canceled)continue;
                var part=Json.Deserialize<Reply>(line);
                if(part.progress==null)result=part;
                else if(Progress!=null)Progress(part.progress);
            }
            return result;
        }
        public Task<object> Ask(object job,Options config) {
            var input=Utf8.GetBytes(Json.Serialize(new {job,config=new {@base=config.url,config.model,config.vision,config.env,config.json,config.schema,config.token}}));
            return Execute(worker,input,config);
        }
        public object ConfigureSearch(string provider,string token,bool clear){
            var next=SearchConfig.Change(provider,token,clear);
            Save("web-search-v1",Json.Serialize(next));
            SearchConfig=next;
            return next.View();
        }
        public async Task<object> SearchWeb(string input){
            if(String.IsNullOrWhiteSpace(input)||input.Length>100)throw new ArgumentException("请填写 100 个字符以内的搜索词。");
            if(Busy)throw new InvalidOperationException("请等待当前请求结束。");
            searching=true;
            try{
                var config=SearchConfig;
                var request=Utf8.GetBytes(Json.Serialize(new {query=input.Trim(),provider=config.provider,token=config.SelectedKey()}));
                var result=await Execute(searchWorker,request,null);
                return Sources.WebResults(result,config.provider);
            }finally{searching=false;}
        }
        public void CancelSearch(){if(searching)Cancel();}
        public async Task<object> Recognize(ReadingImage image){
            if(Busy)throw new InvalidOperationException("请等待当前请求结束。");
            preparing=true;
            canceled=false;
            string script;
            try{script=await recognition.Value;}
            finally{preparing=false;}
            if(canceled)throw new OperationCanceledException("已取消本机识别。");
            return await Execute(script,image.OriginalPixels,null);
        }
        async Task<object> Execute(string script,byte[] input,Options config) {
            if(Busy)throw new InvalidOperationException("请等待当前请求结束。");
#if INCLUDED_NODE
            string node=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"engine","node.exe");
            if(!File.Exists(node))throw new FileNotFoundException("应用运行组件缺失，请使用安装包修复。");
#else
            string node=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"nodejs","node.exe");
            if(!File.Exists(node))throw new FileNotFoundException("便携版需要 Node.js 24.5 以上版本，也可以使用自带运行组件的安装包。");
#endif
            bool web=script==searchWorker;
            bool ocr=config==null&&!web;
            var start=new ProcessStartInfo(node,(ocr?"":"--use-env-proxy --use-system-ca ")+"\""+script+"\""){
                WorkingDirectory=Path.GetDirectoryName(script),UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Utf8,StandardErrorEncoding=Utf8
            };
            start.EnvironmentVariables.Clear();
            var allowed=ocr?new[]{"SYSTEMROOT","WINDIR","TEMP","TMP"}:
                new[]{"SYSTEMROOT","WINDIR","TEMP","TMP","LOCALAPPDATA","USERPROFILE","HTTPS_PROXY","HTTP_PROXY","NO_PROXY","NODE_EXTRA_CA_CERTS"};
            foreach(string key in allowed){
                var val=Environment.GetEnvironmentVariable(key);
                if(!String.IsNullOrEmpty(val))start.EnvironmentVariables[key]=val;
            }
            if(config!=null&&config.env) {
                var name=config.url==Options.Lab?"DEEPINFER_API_KEY":"DEEPSEEK_API_KEY";
                start.EnvironmentVariables[name]=Environment.GetEnvironmentVariable(name);
            }
            canceled=false;
            using(var process=Process.Start(start)){
                running=process;
                try {
                    var output=ReadOutput(process.StandardOutput);
                    var errors=process.StandardError.ReadToEndAsync();
                    await process.StandardInput.BaseStream.WriteAsync(input,0,input.Length);
                    process.StandardInput.BaseStream.Close();
                    if(await Task.WhenAny(output,Task.Delay(web?25000:ocr?45000:135000))!=output) {
                        Cancel();
                        if(web)throw new TimeoutException("网页搜索超时，请稍后重试。");
                        if(ocr)throw new TimeoutException("本机识别超时，请缩小截图范围。");
                        throw new TimeoutException("等待模型超过 135 秒，已停止本次请求。原文和问题已保留。");
                    }
                    var reply=await output;
                    await errors;
                    await Task.Run(()=>process.WaitForExit());
                    if(canceled)throw new OperationCanceledException("已停止本次请求。");
                    if(web&&reply==null)throw new InvalidOperationException("网页搜索组件没有返回结果。");
                    if(ocr&&(reply==null||process.ExitCode!=0))throw new InvalidOperationException("增强取字失败，请检查安装是否完整，或选择 Windows 取字。");
                    if(reply==null)throw new InvalidOperationException("Pi 未返回内容，请检查运行环境。");
                    if(!String.IsNullOrEmpty(reply.error))throw new InvalidOperationException(reply.error);
                    return reply.value;
                } finally {
                    if(!process.HasExited)process.Kill();
                    running=null;
                }
            }
        }
        public void Dispose(){Cancel();}
    }
}
