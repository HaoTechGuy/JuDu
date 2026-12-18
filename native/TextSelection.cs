using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Interop.UIAutomationClient;

namespace JuDu {
    internal sealed partial class ReaderWindow {
        [DllImport("user32.dll")] static extern bool IsChild(IntPtr parent,IntPtr child);
        const TextPatternRangeEndpoint RangeStart=TextPatternRangeEndpoint.TextPatternRangeEndpoint_Start;
        const TextPatternRangeEndpoint RangeEnd=TextPatternRangeEndpoint.TextPatternRangeEndpoint_End;

        internal static string Selection(IntPtr handle,IntPtr foreground=default(IntPtr)){
            IUIAutomation automation=new CUIAutomation8();
            var focus=handle==IntPtr.Zero?automation.GetFocusedElement():automation.ElementFromHandle(handle);
            if(focus==null)return "";
            var node=focus;
            var walker=automation.RawViewWalker;
            IUIAutomationTextPattern provider=null;
            bool inWindow=foreground==IntPtr.Zero;
            // 浏览器里焦点可能在超链接或文字子节点，选区由上层文档提供。
            for(int depth=0;node!=null&&depth<40;depth++){
                if(node.CurrentIsPassword!=0)return "";
                IntPtr owner=node.CurrentNativeWindowHandle;
                if(!inWindow&&owner!=IntPtr.Zero){
                    if(owner!=foreground&&!IsChild(foreground,owner))return "";
                    inWindow=true;
                }
                if(provider==null)provider=node.GetCurrentPattern(10014) as IUIAutomationTextPattern;
                if(inWindow&&provider!=null)break;
                if(owner==foreground&&foreground!=IntPtr.Zero)break;
                node=walker.GetParentElement(node);
            }
            if(!inWindow||provider==null)return "";
            var result=SelectedText(provider.GetSelection());
            if(foreground!=IntPtr.Zero&&handle==IntPtr.Zero){
                var after=automation.GetFocusedElement();
                if(after==null||automation.CompareElements(focus,after)==0)return "";
            }
            return result;
        }
        static string TextOf(IUIAutomationTextRange range){
            var value=range.GetText(6001);
            if(value.Length>6000)throw new InvalidOperationException("选区超过 6000 字，请选择较短的内容。");
            return value.Replace("\r\n","\n").Replace('\r','\n');
        }
        static string SelectedText(IUIAutomationTextRangeArray ranges){
            if(ranges==null||ranges.Length==0)return "";
            if(ranges.Length==1)return TextOf(ranges.GetElement(0));
            var list=new List<IUIAutomationTextRange>();
            for(int i=0;i<ranges.Length;i++){
                var part=ranges.GetElement(i);
                if(part.CompareEndpoints(RangeStart,part,RangeEnd)<0)list.Add(part);
            }
            list.Sort((a,b)=>a.CompareEndpoints(RangeStart,b,RangeStart));
            var text=new StringBuilder();
            IUIAutomationTextRange previous=null;
            foreach(var item in list){
                var part=item.Clone();
                bool separate=false;
                if(previous!=null){
                    if(part.CompareEndpoints(RangeEnd,previous,RangeEnd)<=0)continue;
                    var gap=part.CompareEndpoints(RangeStart,previous,RangeEnd);
                    if(gap<0)part.MoveEndpointByRange(RangeStart,previous,RangeEnd);
                    separate=gap>0;
                }
                var chunk=TextOf(part);
                if(separate&&text.Length>0&&text[text.Length-1]!='\n'&&!chunk.StartsWith("\n"))text.Append('\n');
                text.Append(chunk);
                if(text.Length>6000)throw new InvalidOperationException("选区超过 6000 字，请选择较短的内容。");
                previous=part;
            }
            return text.ToString();
        }
    }
}
