using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JuDu {
    internal static partial class DesktopTest {
        static async Task CheckSettingsPage(ReaderWindow w,string name){
            await Task.Delay(320);
            const string page="const pane=q('.settings-page:not([hidden])'),footer=q('#task footer'),modal=q('#modal'),"+
                "box=el=>el.getBoundingClientRect(),p=box(pane),f=box(footer),tabs=box(q('#settings-tabs'));";
            var metrics=Service.Json.Deserialize<int[]>(await Js(w,page+
                "pane.scrollTop=0;return [box(q('#reader')).width,innerHeight,p.left+p.width/2,p.top+p.height/2,"+
                "p.top,p.bottom,f.top,pane.clientHeight,pane.scrollHeight,modal.scrollHeight-modal.clientHeight].map(Math.round);"));
            Console.WriteLine(name+" "+metrics[0]+" × "+metrics[1]+"，内容范围 "+metrics[4]+" 至 "+metrics[5]+
                "，按钮区起点 "+metrics[6]+"，可见高度 "+metrics[7]+"，内容高度 "+metrics[8]+"，外层溢出 "+metrics[9]);
            if(metrics[8]>metrics[7]+1){
                var wheel=new {type="mouseWheel",x=metrics[2],y=metrics[3],deltaX=0,deltaY=180};
                await w.Core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Service.Json.Serialize(wheel));
                await Wait(w,"q('.settings-page:not([hidden])').scrollTop>0",3);
            }
            var result=await Js(w,page+
                "if(p.bottom>f.top+1||tabs.bottom>p.top+1||p.height<65||box(modal).bottom>innerHeight+1||f.bottom>box(modal).bottom+1)return '区域重叠';"+
                "if(pane.scrollWidth>pane.clientWidth+1||modal.scrollHeight>modal.clientHeight+1)return '内容溢出';"+
                "const visible=el=>{const r=box(el);return el.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2))};"+
                "for(const el of pane.querySelectorAll('input,select,button,summary')){"+
                "if(el.closest('[hidden]')||(!el.matches('summary')&&el.closest('details:not([open])')))continue;"+
                "el.scrollIntoView({block:'nearest',behavior:'instant'});const r=box(el);"+
                "if(!r.height||r.top<p.top-1||r.bottom>p.bottom+1||!visible(el))return '控件被遮挡 '+(el.id||el.textContent.slice(0,20))+' '+r.top+' 至 '+r.bottom;}"+
                "pane.scrollTop=pane.scrollHeight;"+
                "if(modal.scrollTop||box(footer).top!==f.top||box(q('#settings-tabs')).top!==tabs.top)return '标题或按钮移动';"+
                "if([...footer.querySelectorAll('button')].some(el=>!visible(el)))return '底部按钮被遮挡';"+
                "if([...pane.children].some(el=>el.offsetHeight&&box(el).bottom>p.bottom+1))return '无法滚动到底';return true;");
            if(result!="true")throw new Exception(name+" "+result);
        }
        static async Task CheckSettingsLayout(ReaderWindow w){
            await Until(()=>Task.FromResult(w.Ready&&w.FlushOnClose),25,"启动设置测试");
            for(int stage=0;stage<3;stage++){
                if(stage==1)await DragEdge(w,"se",-200,-230);
                if(stage==2){w.WindowState=FormWindowState.Maximized;await Task.Delay(550);}
                await Click(w,"#bar [data-act=settings]");
                await Wait(w,"q('#modal').open&&q('#key')&&q('#format')");
                await CheckSettingsPage(w,"模型与外观");
                await Click(w,"#picture-setting summary");
                await Wait(w,"q('#picture-setting').open&&q('#vision-id').offsetHeight>0");
                await CheckSettingsPage(w,"图片模型");
                await Click(w,"#model-settings details:last-of-type summary");
                await Wait(w,"q('#licenses').closest('details').open&&q('#licenses').offsetHeight>0");
                await CheckSettingsPage(w,"关于句读");
                await Click(w,"[data-page=search]");
                await Wait(w,"!q('#search-settings').hidden&&q('#search-provider').value==='parallel'&&!q('#search-token').value&&q('#model-settings').disabled");
                await CheckSettingsPage(w,"网页搜索");
                await Click(w,"[data-page=keys]");
                await Wait(w,"!q('#key-settings').hidden&&!q('#check-keys').disabled");
                await CheckSettingsPage(w,"快捷键");
                await Click(w,"[data-page=models]");
                await Wait(w,"q('#picture-setting').open&&q('#key-settings').hidden");
                await CheckSettingsPage(w,"返回模型设置");
                await Click(w,"#task [data-act=dismiss]");
                await Wait(w,"!q('#modal').open");
                await Task.Delay(250);
            }
        }
    }
}
