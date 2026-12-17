using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]

partial class Pet : Window {
    readonly Store store;
    readonly Memory memory;
    Actor actor;
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
    readonly ContextMenu menu=new ContextMenu{Background=Paper,Foreground=Ink,FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14,Padding=new Thickness(6),BorderBrush=LineBrush};
    Window planner,notice;
    Reminder active;
    Point down,origin;
    bool held,dragging;
    double waveEnd,nodEnd,nextCheck,gaze,stretchEnd;
    DateTime quietUntil;
    readonly Random random=new Random();
    static readonly Brush Ink=new SolidColorBrush(Color.FromRgb(42,39,62));
    static readonly Brush Teal=new SolidColorBrush(Color.FromRgb(101,80,183));
    static readonly Brush Paper=new SolidColorBrush(Color.FromRgb(248,247,252));

    [STAThread] static void Main() {
        bool first;
        using(var gate=new Mutex(true,Brand.Mutex,out first)) {
            if(!first) {
                MessageBox.Show(Brand.Name+"已在运行，双击托盘图标可以找回它。",Brand.Name);
                return;
            }
            try {
                var app=new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
                var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Brand.Folder);
                app.Run(new Pet(new Store(folder)));
            } catch(Exception ex) {
                MessageBox.Show(ex.Message,Brand.Name+" · 请检查程序或本机记忆文件");
            }
        }
    }
    public Pet(Store storage) {
        store=storage;
        memory=store.Load();
        if(memory.State==null)memory.State=new PetState();
        brain=new BehaviorBrain(memory.State,random);
        Title=Brand.Name;
        WindowStyle=WindowStyle.None;
        AllowsTransparency=true;
        Background=null;
        ResizeMode=ResizeMode.NoResize;
        Topmost=memory.OnTop;
#if LUCA_PREVIEW
        ShowInTaskbar=true;
#else
        ShowInTaskbar=false;
#endif
        ShowActivated=false;
        WindowStartupLocation=WindowStartupLocation.Manual;
        Mount(CreateActor());
        ResizePet(memory.Height);
#if LUCA_PREVIEW
        Left=(SystemParameters.WorkArea.Width-Width)/2;Top=(SystemParameters.WorkArea.Height-Height)/2;
#else
        RestorePosition();
#endif
        LoadDialogue();
        MouseLeftButtonDown+=(s,e)=>{
            held=true;
            down=Pointer();
            origin=new Point(Left,Top);
            CaptureMouse();
        };
        MouseMove+=(s,e)=>{
            if(!held) return;
            var pointer=Pointer();
            if((pointer-down).Length>4) dragging=true;
            if(dragging) DragTo(pointer,false);
        };
        MouseLeftButtonUp+=(s,e)=>{
            if(!held) return;
            if(dragging) DragTo(Pointer(),true);
            else Greet();
            bool moved=dragging;
            held=false;dragging=false;
            ReleaseMouseCapture();
            ReactAI(moved?"被拖动后放下":"被点击打招呼");
        };
        LostMouseCapture+=(s,e)=>{
            if(held&&dragging) DragTo(Pointer(),true);
            held=false;dragging=false;
        };
        MouseRightButtonUp+=(s,e)=>OpenMenu();
        tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        tray.Text=Brand.Name+" · 右键打开待办";
        tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Right) OpenMenu();};
        tray.BalloonTipClicked+=(s,e)=>{if(followBalloon)Track();else {Plan();if(editing==null)SelectDay(DateTime.Today);}};
        tray.DoubleClick+=(s,e)=>{SendTo(Forms.Screen.PrimaryScreen,true);Activate();Greet();};
        Loaded+=(s,e)=>{
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChanged;
            tray.Visible=true;
            waveEnd=2;
            timer.Interval=TimeSpan.FromMilliseconds(55);
            timer.Tick+=Tick;
            timer.Start();
        };
        Closed+=(s,e)=>{Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChanged;timer.Stop();tray.Dispose();Save();};
    }
    Point Pointer() {
        var p=Forms.Cursor.Position;
        return new Point(p.X*Units,p.Y*Units);
    }
    void ResizePet(int height) {
        Height=Math.Min(SystemParameters.WorkArea.Height,Math.Max(154,Math.Min(height,528)));
        Width=Height*18/22;
    }
    void Save() {
        try { store.Save(memory); }
        catch(Exception ex) { MessageBox.Show("未能保存记忆，请检查磁盘和目录权限。\n"+ex.Message,Title); }
    }
    void RememberPosition() {
        var screen=CurrentScreen();
        var area=Area(screen);
        memory.Display=screen.DeviceName;
        memory.OffsetX=Left-area.Left;memory.OffsetY=Top-area.Top;
        memory.Left=Left;memory.Top=Top;memory.Height=(int)Height;
        Save();
    }
    void Greet() {
        memory.Interactions++;
        memory.State.Interact(false);
        waveEnd=clock.Elapsed.TotalSeconds+2;
        Save();
    }
    static double Ease(double left,double duration) {
        return Math.Max(0,Math.Min(1,Math.Min(left,duration-left)*4));
    }
    Motion motion;
    double started;
    BehaviorBrain brain;
    Activity autonomous;
    double actionEnd;
    void StopAutonomy(double t) {
        if(autonomous!=Activity.Idle) {
            motion=Motion.Idle;
            stretchEnd=tiltEnd=0;
            autonomous=Activity.Idle;
        }
        brain.Pause(t);
    }
    void StartAutonomy(Activity a,double t) {
        if(a==Activity.Idle||a==Activity.Rest)return;
        switch(a) {
            case Activity.Stretch: actionEnd=stretchEnd=t+3;break;
            case Activity.Tilt: actionEnd=tiltEnd=t+2.5;break;
            default:
                switch(a) {
                    case Activity.Think: case Activity.Research: Play(Motion.Sit);break;
                    case Activity.Cheer: Play(Motion.Cheer);break;
                    case Activity.Dance: Play(Motion.Dance);break;
                    case Activity.Sway: Play(Motion.Sway);break;
                    case Activity.Bounce: Play(Motion.Bounce);break;
                    default:return;
                }
                actionEnd=started+Actor.Duration(motion);
                break;
        }
        autonomous=a;
    }
    void Play(Motion choice) {
        double now=clock.Elapsed.TotalSeconds;
        autoMood=false;motion=choice;
        started=now;
        autonomous=Activity.Idle;
        brain.Pause(now);
        waveEnd=stretchEnd=tiltEnd=nodEnd=0;
    }
    double stance,noticeStart;
    bool reacted,autoMood;
    internal static bool NeedsReaction(Reminder task,double seconds,bool played){
        return !played && seconds>=60 && task!=null && !task.Idea && !task.Completed.HasValue &&
            !task.FocusUntil.HasValue && task.Alert<=DateTime.UtcNow;
    }
    void AddMotions() {
        var submenu=new MenuItem {Header="动作",Icon="\uE768"};
        string[] names={"恢复待机","举手欢呼","盘腿思考","转身舞步","捧脸跳跃","左右摇摆","委屈哭泣","生气跺脚"};
        for(int i=0;i<names.Length;i++) {
            Motion choice=(Motion)i;
            var item=new MenuItem {Header=names[i]};
            item.Click+=(s,e)=>Play(choice);
            submenu.Items.Add(item);
        }
        submenu.Items.Add(new Separator());
        var pose=new MenuItem {Header="扭动站姿",IsChecked=memory.Wiggle};
        pose.Click+=(s,e)=>{memory.Wiggle=!memory.Wiggle;Save();};
        submenu.Items.Add(pose);
        var automatic=new MenuItem {Header="自主行为",IsChecked=memory.Autonomous};
        automatic.Click+=(s,e)=>{
            memory.Autonomous=!memory.Autonomous;
            StopAutonomy(clock.Elapsed.TotalSeconds);
            Save();
        };
        submenu.Items.Add(automatic);
        menu.Items.Add(submenu);
    }
    void Tick(object sender,EventArgs args) {
        double t=clock.Elapsed.TotalSeconds;
        bool check=t>=nextCheck;
        if(check) {
            nextCheck=t+1;
            WorkTick();
            CheckDue();
            CompanionTick(t);
            ReactAI(null);
        }
        if(t-started>=Actor.Duration(motion)||dragging||waveEnd>t||nodEnd>t)motion=Motion.Idle;
        var mouse=Pointer();
        double dx=(mouse.X-Left-Width*.5)/Height;
        double dy=(Top+Height*.17-mouse.Y)/Height;
        double near=Math.Max(0,Math.Min(1,(.72-Math.Sqrt(dx*dx+dy*dy))*4));
        if(check||autonomous!=Activity.Idle) {
            bool blocked=!memory.Autonomous||held||dragging||menu.IsOpen||pats.Active||t-pats.Last<1.6||
                planner!=null||notice!=null||conversation!=null||smart!=null||dialogue!=null||chat!=null||waveEnd>t||nodEnd>t||
                memory.Tasks.Any(r=>r.FocusUntil.HasValue);
            if(blocked||near>0)StopAutonomy(t);
            else if(autonomous!=Activity.Idle&&t>=actionEnd) {
                brain.Complete(autonomous,t);
                autonomous=Activity.Idle;
            }
            if(check) {
                int hour=DateTime.Now.Hour;
                var selected=brain.Tick(t,blocked||motion!=Motion.Idle||tiltEnd>t||stretchEnd>t,
                    near>0,hour>=23||hour<7);
                StartAutonomy(selected,t);
            }
        }
        if(notice!=null && motion==Motion.Idle && !held && !menu.IsOpen && !pats.Active && pats.Hop(t)>1.1 && NeedsReaction(active,t-noticeStart,reacted)){
            reacted=true;Play(random.Next(2)==0?Motion.Cry:Motion.Angry);autoMood=true;
        }
        bool emotional=motion==Motion.Cry||motion==Motion.Angry;
        bool available=(motion==Motion.Idle||emotional)&&!held&&!dragging&&!menu.IsOpen&&waveEnd<=t&&nodEnd<=t;
        bool touching=available&&actor.IsMouseOver&&actor.OnCrown(Mouse.GetPosition(actor).Y/Height);
        bool wasPatting=pats.Active;
        if(pats.Update(t,touching,dx,-dy,available)){
            if(emotional)Play(Motion.Idle);
            if(notice!=null)reacted=true;
            memory.State.Interact(false);
            memory.Interactions++;
            Save();
            brain.Pause(t);
            ReactAI("被摸头");
        }
        double hop=pats.Hop(t);
        if(wasPatting && hop==0){memory.Wiggle=!memory.Wiggle;Save();}
        hearts.Mood(motion,t-started);
        actor.Cursor=touching&&hop>=1.05?Palm.Hand:null;
        double joy=pats.Joy(t);
        hearts.Frame(t-pats.Last,pats.Side);
        if(motion!=Motion.Idle) {
            stance=0;
            actor.Pose(t,0,0,0,0,0,0,0,motion,t-started);
            return;
        }
        double wave=dragging?0:Ease(waveEnd-t,2);
        double stretch=dragging||wave>0||near>0?0:Ease(stretchEnd-t,3);
        if(dragging||wave>0||nodEnd>t) near=0;
        if(pats.Active||hop<1.05){near=0;stretch=0;}
        gaze+=.19*(near*Math.Tanh(dx*5)-gaze);
        pitch+=.19*(near*Math.Tanh(dy*6)-pitch);
        stance+=.22*((memory.Wiggle&&!pats.Active&&hop>1.05&&!dragging&&stretch==0&&wave==0?1:0)-stance);
        actor.Pose(t,wave,Ease(nodEnd-t,1.1),dragging?1:0,gaze+joy*pats.Look,stretch,pitch+joy*pats.Nuzzle,
            joy*pats.Lean+(near>0||dragging?0:Ease(tiltEnd-t,2.5)),hop:hop,wiggle:stance);
    }
    void AddItem(string title,string symbol,Action action,string detail=null) {
        var item=new MenuItem{Header=title,Icon=symbol,Tag=detail};
        item.Click+=(s,e)=>action();
        menu.Items.Add(item);
    }
    internal static Actor CreateActor() {return new Actor();}
    void PopulateMenu() {
        menu.Items.Clear();
        int due=memory.Tracking.Count(x=>x.DueAt(DateTime.UtcNow));
        int tasks=memory.Tasks.Count(r=>!r.Completed.HasValue&&!r.Idea);
        AddItem("和卢卡聊天","\uE8BD",TalkAI,"AI 待办");
        AddItem("我的待办","\uE73A",Plan,tasks==0?null:tasks+" 项");
        AddItem("工作跟踪","\uE916",()=>Track(),due==0?null:due+" 项到期");
        menu.Items.Add(new Separator());
        AddItem("打招呼","\uE899",Greet,memory.Interactions+" 次");
        AddMotions();
        AddItem(memory.Chat?"关闭闲聊":"开启闲聊","\uE8F2",ToggleChat);
        AddItem("对话设置","\uE8C8",DialogueSettings);
        AddItem("智能设置","\uE713",SmartSettings,"DeepSeek");
        menu.Items.Add(new Separator());
        AddDisplays();
        AddItem(Topmost?"取消置顶":"始终置顶","\uE718",()=>{memory.OnTop=Topmost=!Topmost;Save();});
        var sizes=new MenuItem{Header="桌宠大小",Icon="\uE740"};
        foreach(int h in new[]{176,264,374}) {
            int size=h;
            var option=new MenuItem{Header=size==176?"小号":size==264?"中号":"大号",IsChecked=Height==size};
            option.Click+=(s,e)=>{
                double bottom=Top+Height,center=Left+Width/2;
                ResizePet(size);Move(center-Width/2,bottom-Height);RememberPosition();
            };
            sizes.Items.Add(option);
        }
        menu.Items.Add(sizes);
        menu.Items.Add(new Separator());
        AddItem("退出","\uE7E8",Close);
        StylePopup(menu);
    }
    void OpenMenu() {
        if(menu.IsOpen)return;
        PopulateMenu();
        menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen=true;
    }

    static TextBlock Label(string text,double size) {
        return new TextBlock {Text=text,FontSize=size,Foreground=Ink,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,6)};
    }
    static Button ButtonFor(string title,Action action,bool primary) {
        var button=new Button {Content=title,Background=primary?Teal:Brushes.White,Foreground=primary?Brushes.White:Ink,
            Padding=new Thickness(12,6,12,6),Template=SoftButton,BorderBrush=primary?Teal:LineBrush,BorderThickness=new Thickness(1),Margin=new Thickness(0,4,7,4),Cursor=Cursors.Hand};
        button.Click+=(s,e)=>action();
        return button;
    }
    static StackPanel Row() { return new StackPanel {Orientation=Orientation.Horizontal}; }
    Window PanelWindow(string title,double width,StackPanel panel,string caption=null,string summary="") {
        var win=new Window {Title=title,Owner=this,Width=width+18,Background=Paper,Foreground=Ink,FontFamily=new FontFamily("Microsoft YaHei UI"),
            FontSize=14,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            MaxHeight=SystemParameters.WorkArea.Height-16,
            ShowInTaskbar=false};
        Frame(win,panel,caption??title,summary);
        return win;
    }
    static string When(Reminder r) {return r.Due.ToLocalTime().ToString("yyyy-MM-dd HH:mm");}
    void PositionNotice() { PlaceBubble(notice,false); }
    void Dismiss(Reminder r) {
        if(r==active && notice!=null) notice.Close();
    }
    void Finish(Reminder r) {
        r.FocusUntil=null;r.Snooze=null;
        r.Completed=DateTime.UtcNow;
        memory.State.Interact(true);
        Save();Dismiss(r);RefreshPlan();
        if(random.Next(3)==0)Play(Motion.Cheer);
        else {waveEnd=0;nodEnd=clock.Elapsed.TotalSeconds+1.1;}
    }
    public void CheckDue() {
        if(notice!=null || DateTime.UtcNow<quietUntil)return;
        var r=memory.Next(editing);
        if(r==null || r.Alert>DateTime.UtcNow)return;
        HideChat();
        active=r;noticeStart=clock.Elapsed.TotalSeconds;reacted=false;
        waveEnd=clock.Elapsed.TotalSeconds+2;
        var panel=new StackPanel();
        notice=PanelWindow(Brand.Name+"提醒",300,panel);
        notice.WindowStyle=WindowStyle.None;
        notice.ShowActivated=false;
        notice.ShowInTaskbar=false;
        notice.Topmost=true;
        notice.WindowStartupLocation=WindowStartupLocation.Manual;
        panel.Children.Add(Label(r.FocusUntil.HasValue?"这一轮结束了，接下来呢？":"待办提醒   ·   "+r.Alert.ToLocalTime().ToString("MM-dd HH:mm"),13));
        panel.Children.Add(Label(r.Text,19));
        if(!String.IsNullOrWhiteSpace(r.Step)) panel.Children.Add(Label("下一步  ·  "+r.Step,14));
        var quick=Row();
        quick.Children.Add(ButtonFor(r.FocusUntil.HasValue?"再做 3 分钟":"先做 3 分钟",()=>Focus(r),true));
        quick.Children.Add(ButtonFor("重新安排",()=>{Dismiss(r);Plan();Edit(r);},false));
        panel.Children.Add(quick);
        var buttons=Row();
        buttons.Children.Add(ButtonFor("完成",()=>Finish(r),true));
        buttons.Children.Add(ButtonFor("延后 10 分钟",()=>{
            r.Snooze=DateTime.UtcNow.AddMinutes(10);
            r.FocusUntil=null;
            Save();Dismiss(r);RefreshPlan();
        },false));
        panel.Children.Add(buttons);
        notice.Closed+=(s,e)=>{
            if(autoMood)Play(Motion.Idle);
            notice=null;active=null;
            if(!r.Completed.HasValue && r.Alert<=DateTime.UtcNow && memory.Tasks.Contains(r))
                quietUntil=DateTime.UtcNow.AddMinutes(1);
        };
        PositionNotice();
        notice.Show();PositionNotice();
    }
}

