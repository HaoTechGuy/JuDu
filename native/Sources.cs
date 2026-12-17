using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace JuDu {
    internal static class Sources {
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
        public static void Open(string text){
            Process.Start(new ProcessStartInfo(Address(text).AbsoluteUri){UseShellExecute=true});
        }
    }
}
