using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace JuDu {
    internal sealed class SearchPreferences {
        public string provider {get;set;}
        public string parallel {get;set;}
        public string exa {get;set;}
        public SearchPreferences(){provider="parallel";}
        public string SelectedKey(){
            if(provider=="parallel")return parallel;
            if(provider=="exa")return exa;
            throw new ArgumentException("无法识别网页搜索服务。");
        }
        public object View(){
            return new {provider,hasParallel=!String.IsNullOrEmpty(parallel),hasExa=!String.IsNullOrEmpty(exa)};
        }
        public SearchPreferences Change(string name,string key,bool clear){
            if(name!="parallel"&&name!="exa")throw new ArgumentException("请选择网页搜索服务。");
            var next=(SearchPreferences)MemberwiseClone();
            next.provider=name;
            string value=(key??"").Trim();
            if(value.Length>512||System.Text.RegularExpressions.Regex.IsMatch(value,@"[^\x21-\x7e]"))
                throw new ArgumentException("请检查搜索密钥中是否包含空格或无效字符。");
            if(!clear&&value.Length==0)return next;
            if(clear)value="";
            if(name=="parallel")next.parallel=value;
            else next.exa=value;
            return next;
        }
    }
    internal static class Sources {
        static readonly byte[] origin=Encoding.UTF8.GetBytes("JuDu.WebResult.1");
        internal sealed class WebResult {
            public string title {get;set;}
            public string text {get;set;}
            public string url {get;set;}
            public string date {get;set;}
            public string site {get;set;}
            public string kind {get;set;}
            public string ticket {get;set;}
            public string retrieved {get;set;}
        }
        static readonly HttpClient client=new HttpClient(new HttpClientHandler {
            AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false,
            AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate
        }){Timeout=TimeSpan.FromSeconds(18),MaxResponseContentBufferSize=1024*1024};

        public static async Task<string> Search(string provider,string input){
            if(String.IsNullOrWhiteSpace(input)||input.Length>100)throw new ArgumentException("请填写 100 个字符以内的关键词。");
            string query=Uri.EscapeDataString(input.Trim()),url;
            if(provider=="zh"||provider=="en"){
                url="https://"+provider+".wikipedia.org/w/rest.php/v1/search/page?limit=5&q="+query;
            }else if(provider=="paper"){
                url="https://api.crossref.org/works?rows=5&select=DOI,title,published,abstract&query.bibliographic="+query;
            }else throw new ArgumentException("无法识别资料服务。");
            using(var request=new HttpRequestMessage(HttpMethod.Get,url)){
                request.Headers.UserAgent.ParseAdd("JuDu/1.2 (+https://github.com/HaoTechGuy/JuDu)");
                using(var response=await client.SendAsync(request)){
                    if(!response.IsSuccessStatusCode)throw new InvalidOperationException("资料检索失败，HTTP "+(int)response.StatusCode+"。");
                    return await response.Content.ReadAsStringAsync();
                }
            }
        }

        public static Uri Address(string text){
            Uri url;
            if(!Uri.TryCreate(text,UriKind.Absolute,out url)||url.Scheme!="https"||!url.IsDefaultPort||
               !String.IsNullOrEmpty(url.UserInfo+url.Query+url.Fragment)||text.Contains("\\"))
                throw new ArgumentException("资料地址无效。");
            switch(url.Host){
                case "doi.org": case "zh.wikipedia.org": case "en.wikipedia.org": case "www.sec.gov":
                case "mathworld.wolfram.com": case "openstax.org": case "science.nasa.gov": case "www.comsol.com":
                case "www.investor.gov": case "developers.google.com": case "developer.mozilla.org":return url;
                default:throw new ArgumentException("该地址不属于资料服务。");
            }
        }
        static Uri WebAddress(string text){
            Uri url;
            if(String.IsNullOrWhiteSpace(text)||text.Length>2048||text.Contains("\\")||
               !Uri.TryCreate(text,UriKind.Absolute,out url)||url.Scheme!="https"||!url.IsDefaultPort||
               url.HostNameType!=UriHostNameType.Dns||url.IsLoopback||!url.Host.Contains(".")||
               !String.IsNullOrEmpty(url.UserInfo+url.Fragment))throw new ArgumentException("网页来源地址无效。");
            return url;
        }
        internal static WebResult[] WebResults(object value,string provider){
            var rows=Service.Json.ConvertToType<WebResult[]>(value);
            if(rows==null||rows.Length<1||rows.Length>5)throw new InvalidOperationException("网页搜索未返回可用资料。");
            foreach(var page in rows){
                var url=WebAddress(page.url);
                page.site=url.IdnHost;
                page.kind=(provider=="parallel"?"Parallel":"Exa")+" · 网页片段";
                page.retrieved=DateTime.UtcNow.ToString("o");
                page.ticket=Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(page.url),origin,DataProtectionScope.CurrentUser));
            }
            return rows;
        }
        internal static Uri VerifiedAddress(string text,string ticket){
            if(String.IsNullOrEmpty(ticket))return Address(text);
            var url=WebAddress(text);
            // 只有检索返回的原始链接可以从网页资料卡打开。
            var signed=ProtectedData.Unprotect(Convert.FromBase64String(ticket),origin,DataProtectionScope.CurrentUser);
            if(text!=Encoding.UTF8.GetString(signed))throw new ArgumentException("网页地址与搜索时的记录不符。");
            return url;
        }
        public static void Open(string text,string ticket){
            Process.Start(new ProcessStartInfo(VerifiedAddress(text,ticket).AbsoluteUri){UseShellExecute=true});
        }
    }
}
