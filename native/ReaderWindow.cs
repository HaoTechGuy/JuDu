using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace JuDu {
    internal sealed partial class ReaderWindow : Form {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        const string Page="https://judu.local/index.html";
        readonly string profile,folder;
        readonly Service service;
        readonly Preferences prefs;
        Shortcuts shortcuts;
        ShortcutRecorder recorder;
        internal Vault Storage {get{return service.Storage;}}
        internal WebView2 Browser;
        internal CoreWebView2 Core { get {return Browser==null?null:Browser.CoreWebView2;} }
        readonly Timer idle=new Timer {Interval=12000};
        readonly Timer guard=new Timer {Interval=16000};
        readonly ReaderCover cover;
        readonly ReaderMode launchMode;
        internal readonly TrayMenu Tray;
        ReaderMode mode=ReaderMode.Reading;
        ReaderMode lastPark=ReaderMode.Badge;
        Task sleep=Task.FromResult(true);
        Point anchor;
        int epoch;
        bool painted;
        bool mini {get{return mode!=ReaderMode.Reading;}}
        object queuedPickup;
        internal readonly FloatingBadge Badge;
        bool loaded,pinned=true,exiting,compact=true;
        DrawerPlan drawer;
        int position;
        internal Rectangle ReadingBounds {get{return drawer==null||fitClient?Bounds:drawer.Reader(Bounds);}}
        internal int SidePosition {get{return position;}}
        internal string Side {get{return fitClient?(ClientSize.Width>=Px(810)?"workspace":"inside"):drawer.Side;}}
        protected override CreateParams CreateParams {
            get {
                var cp=base.CreateParams;
                const int caption=0x00c00000,frame=0x00040000;
                cp.Style|=caption|frame|0x00010000;
                return cp;
            }
        }
        protected override void OnHandleCreated(EventArgs e){
            base.OnHandleCreated(e);
            WindowFrame.Apply(Handle,dark);
        }
        protected override void OnActivated(EventArgs e){
            base.OnActivated(e);
            WindowFrame.Tint(Handle,true,dark);
        }
        protected override void OnDeactivate(EventArgs e){
            if(recorder!=null)recorder.Stop();
            base.OnDeactivate(e);
            if(IsHandleCreated)WindowFrame.Tint(Handle,false,dark);
        }
        public bool PickupKey {get{return shortcuts!=null&&shortcuts.Pickup;}}
        public bool WindowKey {get{return shortcuts!=null&&shortcuts.Toggle;}}
        public bool FlushOnClose {get;set;}
        public bool IsMini {get{return mode==ReaderMode.Badge;}}
        public bool IsTray {get{return mode==ReaderMode.Tray;}}
        public bool Ready {get{return loaded && painted;}}
        public event Action<Exception> StartupFailed;
        int Px(int value){return (int)Math.Round(value*GetDpiForWindow(Handle)/96.0);}
        public ReaderWindow(string root,string dir,bool startAsBadge=false,bool startInTray=false,Options modelSettings=null) {
            launchMode=startInTray?ReaderMode.Tray:startAsBadge?ReaderMode.Badge:ReaderMode.Reading;
            service=new Service(root,dir);
            if(modelSettings!=null)service.Config=modelSettings;
            service.Progress+=progress=>{if(!mini)Send(new {op="progress",progress});};
            var saved=service.Read("preferences");
            prefs=saved==null?new Preferences():Service.Json.Deserialize<Preferences>(saved);
            ApplyPalette();
            Environment.SetEnvironmentVariable("WEBVIEW2_DEFAULT_BACKGROUND_COLOR",BackColor.ToArgb().ToString("X8"),EnvironmentVariableTarget.Process);
            profile=Path.Combine(root,"profile");
            folder=Path.Combine(dir,"web");
            Text="句读";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            TopMost=true;
            AutoScaleMode=AutoScaleMode.None;
            var screen=Screen.FromPoint(prefs.located?new Point(prefs.right-1,prefs.top+1):Cursor.Position).WorkingArea;
            Bounds=new Rectangle(screen.Right-510,screen.Top+36,480,600);
            idle.Tick+=(s,e)=>ReleaseReader();
            guard.Tick+=(s,e)=>ShowError();
            cover=new ReaderCover(dir,Retry,()=>Park(ReaderMode.Tray,false),BackColor,ForeColor);
            Controls.Add(cover);
            Badge=new FloatingBadge(dir,Reveal,()=>RequestPark(ReaderMode.Tray),Close,p=>{
                anchor=ExpandAtBadge(p);
                prefs.badgeRight=p.X;prefs.badgeTop=p.Y;prefs.badgePlaced=true;
                service.Save("preferences",Service.Json.Serialize(prefs));
            });
            Tray=new TrayMenu(Icon,Reveal,()=>RequestPark(ReaderMode.Badge),()=>RequestPark(ReaderMode.Tray),Close);
            Tray.State(mode);
        }
        object Presentation(){
            return new {side=Side,height=ClientSize.Height,main=fitClient?ClientSize.Width:drawer.ReaderWidth,
                extent=fitClient?0:drawer.Extent,rounded=WindowFrame.Rounded,expanded=fitClient,maximized=zoomed};
        }
        // 动画期间只平移已有浏览器表面，正文不必逐帧换行或重新绘制。
        void PlaceSurface(){
            if(Browser!=null&&drawer!=null){
                var target=fitClient?ClientRectangle:drawer.Viewport(ClientSize);
                if(Browser.Bounds!=target)Browser.Bounds=target;
            }
        }
        protected override void OnClientSizeChanged(EventArgs e){
            base.OnClientSizeChanged(e);
            if(!arranging&&drawer!=null&&!exiting&&IsHandleCreated)SyncWindowMode();
            PlaceSurface();
        }
        void Slide(int next){
            if(exiting||drawer==null||next==position)return;
            var reading=ReadingBounds;
            position=Math.Max(0,Math.Min(10000,next));
            if(!fitClient)Arrange(reading);
        }
        void Fit(bool initial,Point? anchor=null) {
            if(fitClient&&!initial){PlaceSurface();return;}
            var reading=ReadingBounds;
            var screen=anchor.HasValue?Screen.FromPoint(new Point(anchor.Value.X-1,anchor.Value.Y+1)).WorkingArea:
                Screen.FromRectangle(reading).WorkingArea;
            var size=ReadingSize(screen);
            int w=size.Width,h=size.Height;
            int x=initial?screen.Right-w-Px(24):reading.Right-w;
            int y=initial?screen.Top+(screen.Height-h)/2:reading.Top;
            if(initial&&prefs.located){x=prefs.right-w;y=prefs.top;}
            if(anchor.HasValue){x=anchor.Value.X-w;y=anchor.Value.Y;}
            PlaceReading(screen,new Rectangle(x,y,w,h));
        }
        void SavePosition(){
            if(mini||fitClient||arranging)return;
            var reading=ReadingBounds;
            prefs.right=reading.Right;prefs.top=reading.Top;prefs.located=true;
            service.Save("preferences",Service.Json.Serialize(prefs));
        }
        protected override void OnResizeEnd(EventArgs e){
            base.OnResizeEnd(e);
            if(loaded&&!mini&&!fitClient&&!arranging&&!sizing){Fit(false);SavePosition();}
        }
        protected override async void OnShown(EventArgs e) {
            base.OnShown(e);
            Fit(true);
            shortcuts=new Shortcuts(Handle,prefs);
            recorder=new ShortcutRecorder(data=>{
                if(!loaded||exiting)return;
                Send(data);
                if(!recorder.Listening&&recorder.Focused&&GetForegroundWindow()==Handle)Browser.Focus();
            });
            Controls.Add(recorder);
            recorder.SendToBack();
            if(launchMode!=ReaderMode.Reading){
                Park(launchMode,false);
                return;
            }
            Cover();
            await StartReader();
        }
        void Cover(){
            ApplyPalette();
            epoch++;
            painted=false;
            guard.Stop();
            cover.Begin();
            guard.Start();
        }
        void ShowError(){
            guard.Stop();
            if(!mini&&!exiting){
                epoch++;
                painted=false;
                cover.Failed();
            }
        }
        async void Retry(){
            if(exiting||mini)return;
            Cover();
            DropBrowser();
            await StartReader();
        }
        void RequestFrame(){
            if(mini||exiting||Core==null)return;
            if(queuedPickup!=null&&loaded){Send(queuedPickup);queuedPickup=null;}
            Send(new {op="prepare-frame",epoch});
        }
        void RevealFrame(int ticket){
            if(mini||exiting||ticket!=epoch||Core==null||Core.IsSuspended)return;
            guard.Stop();
            painted=true;
            cover.Hide();
            Browser.Focus();
        }
        async Task StartReader(){
            try {
                var web=new WebView2{Dock=DockStyle.None,AllowExternalDrop=false,BackColor=BackColor,DefaultBackgroundColor=BackColor};
                Browser=web;
                PlaceSurface();
                Controls.Add(web);
                web.SendToBack();
                cover.BringToFront();
                var env=await CoreWebView2Environment.CreateAsync(null,profile,null);
                if(exiting||Browser!=web)return;
                await web.EnsureCoreWebView2Async(env);
                if(exiting||Browser!=web)return;
                Core.Profile.PreferredColorScheme=ColorScheme(prefs.theme);
                var settings=Core.Settings;
                settings.AreDevToolsEnabled=false;
                settings.AreBrowserAcceleratorKeysEnabled=false;
                settings.IsZoomControlEnabled=false;
                settings.IsStatusBarEnabled=false;
                settings.IsSwipeNavigationEnabled=false;
                settings.AreDefaultContextMenusEnabled=false;
                settings.IsNonClientRegionSupportEnabled=false;
                settings.IsGeneralAutofillEnabled=false;
                settings.IsPasswordAutosaveEnabled=false;
                Core.SetVirtualHostNameToFolderMapping("judu.local",folder,CoreWebView2HostResourceAccessKind.Deny);
                Core.NavigationStarting+=(s,args)=>{
                    args.Cancel=args.Uri!=Page;
                    if(!args.Cancel&&Browser==web){
                        recorder.Stop();
                        if(picture!=null&&queuedPickup==null)ReleasePicture(picture.id);
                        loaded=FlushOnClose=false;
                        if(!mini)Cover();
                    }
                };
                Core.NavigationCompleted+=(s,args)=>{if(!args.IsSuccess&&Browser==web)ShowError();};
                Core.NewWindowRequested+=(s,args)=>{args.Handled=true;};
                Core.PermissionRequested+=(s,args)=>{args.State=CoreWebView2PermissionState.Deny;};
                Core.WebMessageReceived+=Receive;
                Core.ProcessFailed+=(s,args)=>{
                    if(exiting||Browser!=web)return;
                    if(args.ProcessFailedKind!=CoreWebView2ProcessFailedKind.RenderProcessExited&&
                       args.ProcessFailedKind!=CoreWebView2ProcessFailedKind.BrowserProcessExited)return;
                    loaded=FlushOnClose=false;
                    if(mini)BeginInvoke((Action)(()=>{if(Browser==web)DropBrowser();}));
                    else ShowError();
                };
                Core.Navigate(Page);
            } catch(Exception err){
                if(exiting)return;
                if(StartupFailed!=null)StartupFailed(err);
                ShowError();
            }
        }
        void ReleaseReader(){
            if(!mini||exiting){idle.Stop();return;}
            if(service.Busy||!sleep.IsCompleted||!loaded)return;
            idle.Stop();
            DropBrowser();
            Slide(0);
        }
        void DropBrowser(){
            loaded=FlushOnClose=painted=false;
            var previous=Browser;
            if(previous==null)return;
            if(Core!=null)Core.WebMessageReceived-=Receive;
            Browser=null;
            Controls.Remove(previous);
            previous.Dispose();
        }
        public async void Reveal(){
            if(exiting)return;
            idle.Stop();
            if(mini){
                if(IsMini&&prefs.badgePlaced)anchor=ExpandAtBadge(Badge.AnchorPoint);
                mode=ReaderMode.Reading;
                Tray.State(mode);
                Badge.Hide();
                Cover();
                int ticket=epoch;
                Fit(false,anchor);
                TopMost=pinned;
                Show();
                cover.Refresh();
                if(Browser==null){
                    await StartReader();
                }else{
                    try{await sleep;}
                    catch(InvalidOperationException){
                        if(ticket==epoch&&!mini&&!exiting)ShowError();
                        return;
                    }
                    if(exiting||mini||ticket!=epoch||Browser==null)return;
                    if(Core!=null && Core.IsSuspended)Core.Resume();
                    if(Core!=null)Core.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Normal;
                    Browser.Visible=true;
                    if(loaded)RequestFrame();
                }
            }
            if(exiting||mini)return;
            if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
            TopMost=pinned;
            Activate();
            SetForegroundWindow(Handle);
            if(Browser!=null&&painted)Browser.Focus();
        }
        void RequestPark(ReaderMode target){
            if(exiting||mode==target)return;
            if(mini||!FlushOnClose){Park(target,false);return;}
            Send(new {op="collapse",tray=target==ReaderMode.Tray});
        }
        internal void Park(ReaderMode target,bool allowRelease){
            if(exiting||mode==target)return;
            var wasHidden=mini;
            if(!wasHidden){
                if(loaded)SavePosition();
                anchor=new Point(ReadingBounds.Right,ReadingBounds.Top);
            }
            lastPark=mode=target;
            Tray.State(mode);
            if(IsMini)Badge.Present(BadgeAnchor(),WindowKey?prefs.toggle:"");
            else Badge.Hide();
            if(wasHidden)return;
            guard.Stop();
            epoch++;
            painted=false;
            // 先通知 WebView2 隐藏自身，父窗口隐藏后控件的可见性事件可能不再触发。
            if(Browser!=null)Browser.Visible=false;
            Hide();
            if(Core==null)return;
            Core.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Low;
            if(allowRelease)StartSleep();
        }
        void StartSleep(){
            if(mini&&!exiting&&!service.Busy&&loaded&&Core!=null&&sleep.IsCompleted&&!idle.Enabled){
                sleep=Core.TrySuspendAsync();
                idle.Start();
            }
        }
        void Send(object data){
            if(!exiting && Core!=null)Core.PostWebMessageAsJson(Service.Json.Serialize(data));
        }
        async void Receive(object sender,CoreWebView2WebMessageReceivedEventArgs e){
            if(e.Source!=Page||sender!=Core)return;
            var r=Service.Json.Deserialize<Request>(e.WebMessageAsJson);
            object value=null;
            try {
                switch(r.op) {
                    case "load":
                        var current=await Task.Run(()=>Storage.Current());
                        value=new {workspace=current,state=current==null?service.Read("library"):null,
                            plan=Presentation(),prefs,config=service.Config.View(),search=service.SearchConfig.View(),pickup=PickupKey,toggle=WindowKey,snip=shortcuts.Snip,
                            skills=service.Read("skills-v1"),readerProfile=service.Read("reading-profile-v1")};
                        break;
                    case "input-state":value=await Task.Run(()=>Storage.Journal());break;
                    case "preserve-input":Storage.PreserveInput();break;
                    case "ready":
                        loaded=FlushOnClose=true;
                        TellPage();
                        RequestFrame();
                        break;
                    case "frame":RevealFrame(r.epoch);return;
                    case "startup-error":RequestFrame();break;
                    case "previous":value=Storage.Previous();break;
                    case "hasPrevious":value=Storage.HasPrevious;break;
                    case "recover":Storage.Recover();break;
                    case "save":
                        await Task.Run(()=>{Storage.Commit(r.text,false);if(r.flag)Storage.Collect();});break;
                    case "journal":await Task.Run(()=>Storage.Commit(r.text,true));break;
                    case "archive":value=await Task.Run(()=>Storage.Archive(r.text));break;
                    case "fetch-topic":value=await Task.Run(()=>Storage.LoadTopic(r.text));break;
                    case "export":value=Storage.Export(this,r.name,r.text);break;
                    case "record-shortcut":
                        if(r.flag)recorder.Start(r.epoch);
                        else recorder.Stop();
                        break;
                    case "check-shortcuts":
                        value=shortcuts.Check(r.bindings,null);
                        break;
                    case "shortcut":
                        var errors=shortcuts.Check(r.bindings,next=>service.Save("preferences",Service.Json.Serialize(next)));
                        value=new {errors,prefs,pickup=PickupKey,toggle=WindowKey,snip=shortcuts.Snip};
                        break;
                    case "theme":
                        var scheme=ColorScheme(r.name);
                        prefs.theme=r.name;
                        service.Save("preferences",Service.Json.Serialize(prefs));
                        ApplyPalette();
                        Core.Profile.PreferredColorScheme=scheme;
                        value=prefs.theme;
                        break;
                    case "appearance-changed":ApplyPalette();break;
                    case "settings":service.Configure(r.config);value=service.Config.View();break;
                    case "save-profile":
                        if(String.IsNullOrEmpty(r.text)||r.text.Length>2000000)throw new ArgumentException("阅读画像过大，请清理不再使用的词条。");
                        service.Save("reading-profile-v1",r.text);
                        break;
                    case "save-skills":
                        if(String.IsNullOrEmpty(r.text)||r.text.Length>256000)throw new ArgumentException("Skill 内容过长。");
                        service.Save("skills-v1",r.text);
                        break;
                    case "lookup":value=await Sources.Search(r.name,r.text);break;
                    case "web-search":value=await service.SearchWeb(r.text);break;
                    case "search-settings":value=service.ConfigureSearch(r.name,r.text,r.flag);break;
                    case "stop-search":service.CancelSearch();break;
                    case "open-source":Sources.Open(r.text,r.name);break;
                    case "test":value=await service.Ask(new {kind="test"},r.config.Prepare(service.Config));break;
                    case "models":value=await service.Ask(new {kind="models"},r.config.Prepare(service.Config,true));break;
                    case "keys":
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://token.pjlab.org.cn/portal/user/keys"){UseShellExecute=true});
                        break;
                    case "ask":value=await service.Ask(r.job,service.Config);break;
                    case "cancel":service.Cancel();break;
                    case "slide":Slide(r.position);return;
                    case "maximize":ToggleMaximize();break;
                    case "drag-start":BeginMove();return;
                    case "drag":MoveReading(r.dx,r.dy,false);return;
                    case "drag-end":MoveReading(r.dx,r.dy,true);return;
                    case "size-start":BeginSizing(r.name);return;
                    case "size":ResizeReading(r.dx,r.dy,false);return;
                    case "size-end":ResizeReading(r.dx,r.dy,true);return;
                    case "size-default":RestoreReadingSize();return;
                    case "compact":if(compact!=r.flag){compact=r.flag;if(!mini)Fit(false);}break;
                    case "pin":TopMost=pinned=r.flag;break;
                    case "mini":Park(ReaderMode.Badge,r.flag);break;
                    case "tray":Park(ReaderMode.Tray,r.flag);break;
                    case "settled":StartSleep();return;
                    case "exit":FlushOnClose=false;Close();return;
                    case "paste":value=PasteMaterial(Clipboard.GetDataObject(),r.flag);break;
                    case "snip":value=picture=await SelectArea();break;
                    case "ocr":value=await ReadPicture(r.name,null,true);break;
                    case "system-ocr":
                        string encoded=CurrentPicture(r.name).data;
                        value=await Task.Run(()=>ReadingImage.ReadText(encoded));
                        break;
                    case "vision":value=await ReadPicture(r.name,r.text,false);break;
                    case "drop-image":ReleasePicture(r.name);break;
                    case "copy":Clipboard.SetText(r.text);break;
                    default:throw new InvalidOperationException("未知操作。");
                }
                Send(new {id=r.id,value});
            } catch(Exception err) {
                var reason=err.GetBaseException();
                Send(new {id=r.id,error=reason.Message,canceled=reason is OperationCanceledException});
            }
        }
        int pickupTicket;
        async void Pickup(){
            if(!loaded&&!mini)return;
            int ticket=++pickupTicket;
            var app=GetForegroundWindow();
            if(app==Handle&&!mini){Send(new {op="capture",inside=true});return;}
            if(app==IntPtr.Zero)return;
            var read=Task.Run(()=>Selection(IntPtr.Zero,app));
            string result="";
            string error=null;
            try{
                if(await Task.WhenAny(read,Task.Delay(2000))!=read)throw new TimeoutException("读取选区超时。");
                result=await read;
                if(result.Length>6000)throw new InvalidOperationException("选区超过 6000 字，请选择较短的内容。");
                if(String.IsNullOrWhiteSpace(result))throw new InvalidOperationException("没有读取到选区，请复制后粘贴，或使用截图取字。");
            }catch(Exception ex){error=ex.GetBaseException().Message;result="";}
            if(exiting||ticket!=pickupTicket||GetForegroundWindow()!=app)return;
            var payload=new {op="capture",text=result,error};
            if(mini||!painted)queuedPickup=payload;
            else Send(payload);
            Reveal();
        }
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x83){SetClientArea(m);m.Result=IntPtr.Zero;return;}
            if(m.Msg==0xA3&&m.WParam.ToInt32()==2){ToggleMaximize();m.Result=IntPtr.Zero;return;}
            if(m.Msg==0x84){
                base.WndProc(ref m);
                int hit=m.Result.ToInt32();
                if(hit>=10&&hit<=17)m.Result=new IntPtr(1);
                return;
            }
            if(m.Msg==0x312){
                if(snipping||shortcuts==null||recorder.Listening)return;
                int action=shortcuts.ActionFor(m.WParam.ToInt32());
                if(action==1)Pickup();
                if(action==2){if(mini||GetForegroundWindow()!=Handle)Reveal();else RequestPark(lastPark);}
                if(action==3)SnipShortcut();
                return;
            }
            base.WndProc(ref m);
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(!exiting&&FlushOnClose&&e.CloseReason==CloseReason.UserClosing){
                e.Cancel=true;
                if(mini){
                    idle.Stop();
                    if(Core.IsSuspended)Core.Resume();
                }
                Send(new {op="flush"});
                return;
            }
            base.OnFormClosing(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e) {
            exiting=true;
            if(recorder!=null)recorder.Stop();
            Tray.Dispose();
            guard.Dispose();
            idle.Dispose();
            Badge.Dispose();
            if(shortcuts!=null)shortcuts.Dispose();
            service.Dispose();
            base.OnFormClosed(e);
        }
    }
}
