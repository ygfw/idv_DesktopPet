using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

partial class Pet {
    DateTime day=DateTime.Today;
    DateTime month=DateTime.Today;
    string filter="日期";
    Reminder editing;
    StackPanel calendar,items,nav;
    TextBlock heading,status,feedback,dateCaption,editorTitle;
    TextBox taskText,stepText,timeText,search;
    Button submit,cancel,capture;
    ScrollViewer scroll;
    static readonly Brush Mist=new SolidColorBrush(Color.FromRgb(237,234,248));
    static readonly Brush Fog=new SolidColorBrush(Color.FromRgb(248,247,252));
    static readonly Brush Muted=new SolidColorBrush(Color.FromRgb(96,92,118));
    static TextBox Input(int length) {
        return new TextBox {Template=FieldTemplate,MaxLength=length,Padding=new Thickness(8),Margin=new Thickness(0,3,5,7),
            BorderBrush=LineBrush,FontSize=15,Foreground=Ink,Background=Brushes.White};
    }
    static Border Card(UIElement child,Brush color) {
        return new Border {Background=color,CornerRadius=new CornerRadius(12),Padding=new Thickness(16),
            Margin=new Thickness(0,0,0,12),Child=child};
    }
    static TextBlock Note(string text) {
        var label=Label(text,13);label.Foreground=Muted;return label;
    }
    static void DockChild(DockPanel panel,UIElement child,Dock side) {
        DockPanel.SetDock(child,side);panel.Children.Add(child);
    }
    public void Plan() {
        if(planner!=null){planner.Activate();return;}
        day=month=DateTime.Today;
        filter="日期";
        editing=null;
        var area=SystemParameters.WorkArea;
        double width=Math.Min(area.Width,Math.Max(640,Math.Round(area.Width*.445)));
        planner=new Window {Title=Brand.Name+" · 我的待办",Owner=this,WindowStyle=WindowStyle.None,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual,
            Left=area.Left,Top=area.Top,Height=area.Height,Width=width,FontSize=14,
            FontFamily=new FontFamily("Microsoft YaHei UI"),Background=Fog,Foreground=Ink};
        planner.Closed+=(s,e)=>{planner=null;editing=null;};
        planner.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape) {if(editing!=null) ResetInput();else planner.Close();e.Handled=true;}
            if(e.Key==Key.F && Keyboard.Modifiers==ModifierKeys.Control){search.Focus();e.Handled=true;}
        };
        var layout=new DockPanel{Background=Fog};
        planner.Content=layout;
        var rail=new StackPanel {Margin=new Thickness(15,22,15,12)};
        var side=new ScrollViewer {Width=Math.Min(286,width*.34),Background=Mist,Content=rail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        DockChild(layout,side,Dock.Left);
        var brand=WorkshopTitle("我的待办","选择日期，安排下一步");
        brand.Margin=new Thickness(-15,-22,-15,0);
        rail.Children.Add(brand);
        calendar=new StackPanel {Margin=new Thickness(0,18,0,14)};
        rail.Children.Add(calendar);
        nav=new StackPanel();
        rail.Children.Add(nav);
        rail.Children.Add(Note("搜索任务或下一步   Ctrl + F"));
        search=Input(100);
        search.TextChanged+=(s,e)=>{RenderList();scroll.ScrollToTop();};
        rail.Children.Add(search);
        chatToggle=new CheckBox{Template=SwitchTemplate,Content="偶尔说句话",IsChecked=memory.Chat,Margin=new Thickness(0,16,0,8)};
        chatToggle.Click+=(s,e)=>{if(memory.Chat!=chatToggle.IsChecked)ToggleChat();};
        rail.Children.Add(chatToggle);
        rail.Children.Add(ButtonFor("工作跟踪",()=>Track(),false));
        rail.Children.Add(ButtonFor("和卢卡聊天",TalkAI,true));
        rail.Children.Add(ButtonFor("对话设置",DialogueSettings,false));
        var body=new DockPanel {Margin=new Thickness(width<740?12:24,20,width<740?12:24,12)};
        layout.Children.Add(body);
        var top=new DockPanel();
        DockChild(top,ButtonFor("关闭  ×",()=>planner.Close(),false),Dock.Right);
        heading=Label("",22);heading.FontWeight=FontWeights.Bold;
        top.Children.Add(heading);
        DockChild(body,top,Dock.Top);
        status=Note("");
        DockChild(body,status,Dock.Top);
        var compose=new StackPanel();
        editorTitle=Label("记下任务或想法",16);
        compose.Children.Add(editorTitle);
        taskText=Input(100);
        taskText.KeyDown+=(s,e)=>{
            if(e.Key==Key.Enter) {Commit(editing==null && Keyboard.Modifiers!=ModifierKeys.Control);e.Handled=true;}
        };
        compose.Children.Add(taskText);
        compose.Children.Add(Note("下一步（选填）  比如，打开文档写一个标题"));
        stepText=Input(340);compose.Children.Add(stepText);
        var dates=new WrapPanel();
        dateCaption=Label("",14);dateCaption.Width=96;
        dates.Children.Add(dateCaption);
        timeText=Input(5);timeText.Width=73;
        dates.Children.Add(timeText);
        dates.Children.Add(ButtonFor("10 分钟后",()=>Offset(10),false));
        dates.Children.Add(ButtonFor("明天上午",()=>{SelectDay(DateTime.Today.AddDays(1));timeText.Text="09:00";},false));
        compose.Children.Add(dates);
        var buttons=new WrapPanel();
        submit=ButtonFor("定时提醒",()=>Commit(false),true);
        capture=ButtonFor("存入想法箱 ↵",()=>Commit(true),false);
        cancel=ButtonFor("取消编辑",ResetInput,false);
        cancel.Visibility=Visibility.Collapsed;
        buttons.Children.Add(submit);buttons.Children.Add(capture);buttons.Children.Add(cancel);
        compose.Children.Add(buttons);
        feedback=Note("");compose.Children.Add(feedback);
        var content=new StackPanel();
        var editor=Card(compose,Brushes.White);
        if(area.Height<720)content.Children.Add(editor);else DockChild(body,editor,Dock.Top);
        items=new StackPanel();content.Children.Add(items);
        scroll=new ScrollViewer {Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        body.Children.Add(scroll);
        timeText.Text=DateTime.Now.AddMinutes(10).ToString("HH:mm");
        if(DateTime.Now.AddMinutes(10).Date!=day)timeText.Text="23:59";
        RefreshPlan();
        planner.Show();planner.Activate();taskText.Focus();
    }
    void SelectDay(DateTime selected) {
        month=day=selected.Date;filter="日期";search.Clear();RefreshPlan();scroll.ScrollToTop();
    }
    void Offset(int minutes) {
        var next=DateTime.Now.AddMinutes(minutes);
        SelectDay(next);timeText.Text=next.ToString("HH:mm");
    }
    void RenderCalendar() {
        calendar.Children.Clear();
        var bar=new DockPanel();
        var back=ButtonFor("‹",()=>{month=month.AddMonths(-1);RenderCalendar();},false);
        var forward=ButtonFor("›",()=>{month=month.AddMonths(1);RenderCalendar();},false);
        back.IsEnabled=month.Year>1;forward.IsEnabled=month.Year<9999;
        DockChild(bar,back,Dock.Left);DockChild(bar,forward,Dock.Right);
        var title=Label(month.ToString("yyyy 年 M 月"),14);
        title.TextAlignment=TextAlignment.Center;title.VerticalAlignment=VerticalAlignment.Center;
        bar.Children.Add(title);
        calendar.Children.Add(bar);
        var grid=new UniformGrid {Columns=7,Rows=7,Margin=new Thickness(0,6,0,6)};
        calendar.Children.Add(grid);
        foreach(char c in "一二三四五六日"){
            var name=Note(c.ToString());name.TextAlignment=TextAlignment.Center;grid.Children.Add(name);
        }
        var first=new DateTime(month.Year,month.Month,1);
        first=first.AddDays(-(((int)first.DayOfWeek+6)%7));
        var counts=memory.Tasks.Where(r=>!r.Idea&&!r.Completed.HasValue).ToLookup(r=>r.Due.ToLocalTime().Date);
        for(int i=0;i<42;i++) {
            var date=first.AddDays(i);
            var cell=ButtonFor(date.Day.ToString(),()=>SelectDay(date),date==day);
            cell.Padding=new Thickness(0);cell.Margin=new Thickness(1);cell.Height=32;
            cell.FontSize=13;
            if(date!=day) {
                cell.Background=date==DateTime.Today?Brushes.White:Brushes.Transparent;
                cell.Foreground=date.Month==month.Month?Ink:Brushes.DarkGray;
            }
            int n=counts[date].Count()+(date==DateTime.Today?memory.Tasks.Count(x=>x.Carry(date)):0);
            if(n>0) {
                cell.FontWeight=FontWeights.Bold;
                cell.BorderThickness=new Thickness(0,0,0,3);
                cell.BorderBrush=Teal;
            }
            cell.ToolTip=date.ToString("yyyy-MM-dd")+"   "+n+" 件待办";
            grid.Children.Add(cell);
        }
        calendar.Children.Add(ButtonFor("回到今天",()=>SelectDay(DateTime.Today),false));
    }
    bool Match(Reminder r,string mode) {
        if(mode=="日期")return r.OnDay(day,DateTime.Today);
        if(mode=="已完成")return r.Completed.HasValue;
        if(r.Completed.HasValue)return false;
        if(mode=="想法箱")return r.Idea;
        if(r.Idea)return false;
        if(mode=="待改期")return r.Alert<DateTime.UtcNow;

        return true;
    }
    void RefreshPlan() {
        if(planner==null)return;
        dateCaption.Text=day.ToString("MM 月 dd 日");
        RenderCalendar();
        nav.Children.Clear();
        foreach(var value in new[]{"日期","全部待办","待改期","想法箱","已完成"}) {
            string mode=value;
            string name=mode=="日期"?day.ToString("M 月 d 日"):mode;
            var button=ButtonFor(name+"    "+memory.Tasks.Count(r=>Match(r,mode)),()=>{
                filter=mode;search.Clear();RefreshPlan();scroll.ScrollToTop();
            },filter==mode);
            button.HorizontalContentAlignment=HorizontalAlignment.Left;
            nav.Children.Add(button);
        }
        RenderList();
    }
    void RenderList() {
        items.Children.Clear();
        string query=search.Text.Trim();
        heading.Text=query!=""?"搜索结果":filter=="日期"?day.ToString("M 月 d 日  ddd",System.Globalization.CultureInfo.GetCultureInfo("zh-CN")):filter;
        var matches=memory.Tasks.Where(r=>query.Length>0?
            (r.Text+" "+r.Step+" "+String.Join(" ",r.Log.Select(x=>x.Text+" "+x.Target))).IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0:Match(r,filter))
            .OrderByDescending(r=>r.FocusUntil.HasValue).ThenBy(r=>r.Completed.HasValue?-r.Completed.Value.Ticks:r.Due.Ticks).ToList();
        UpdateStatus();
        if(matches.Count==0)items.Children.Add(Note(query!=""?"没有找到，换个词试试。":filter=="日期"?"这天还没有安排。点左边的日期就可以换一天。":"这里暂时是空的。"));
        if(query==""&&filter=="日期"&&day==DateTime.Today) {
            int inherited=matches.Count(x=>x.Carry(day));
            if(inherited>0)items.Children.Add(Note("之前未完成 "+inherited+" 项    今天安排 "+(matches.Count-inherited)+" 项"));
        }
        foreach(var entry in matches) {
            var r=entry;
            var block=new StackPanel();
            bool late=!r.Idea&&!r.Completed.HasValue&&r.Alert<DateTime.UtcNow;
            var stamp=Note(r.Completed.HasValue?"完成于 "+r.Completed.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm"):
                r.Idea?"未安排":(late?"可以重新安排   ":"提醒   ")+When(r));
            bool past=query==""&&filter=="日期"&&day<DateTime.Today;
            if(past)stamp.Text="历史记录 · "+stamp.Text;
            if(late)stamp.Foreground=Brushes.Sienna;
            if(!past&&r.Carry(DateTime.Today))stamp.Text="跨天待办  ·  "+When(r);
            block.Children.Add(stamp);
            if(r.OriginalDue.HasValue)block.Children.Add(Note("最初计划  "+r.OriginalDue.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm")));
            if(r.Snooze.HasValue)block.Children.Add(Note("稍后继续   "+r.Snooze.Value.ToLocalTime().ToString("MM-dd HH:mm")));
            var text=Label(r.Text,18);text.FontWeight=FontWeights.SemiBold;block.Children.Add(text);
            if(!String.IsNullOrWhiteSpace(r.Step))block.Children.Add(Note("下一步    "+r.Step));
            var row=new WrapPanel();
            row.Children.Add(ButtonFor("成果 "+r.Log.Count,()=>Journal(r.Text,r.Log,past),false));
            if(past){block.Children.Add(row);items.Children.Add(Card(block,Brushes.White));continue;}
            if(r.Completed.HasValue)row.Children.Add(ButtonFor("撤销完成",()=>{r.Completed=null;Save();RefreshPlan();},false));
            if(!r.Completed.HasValue) {
                if(!r.Idea) {
                    if(r.FocusUntil.HasValue)row.Children.Add(ButtonFor("结束专注",()=>{r.FocusUntil=null;Save();Dismiss(r);RefreshPlan();},true));
                    else row.Children.Add(ButtonFor("先做 3 分钟",()=>Focus(r),true));
                }
                row.Children.Add(ButtonFor("完成",()=>Finish(r),false));
                row.Children.Add(ButtonFor(r.Idea?"安排时间":"编辑 / 改期",()=>Edit(r),r.Idea));
                if(late)row.Children.Add(ButtonFor("延后 30 分钟",()=>{
                    r.FocusUntil=null;r.Snooze=DateTime.UtcNow.AddMinutes(30);Save();Dismiss(r);SelectDay(DateTime.Today);
                },false));
            }
            row.Children.Add(ButtonFor("删除",()=>{
                if(MessageBox.Show(planner,"删除这条记录？\n"+r.Text,Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                if(editing==r)ResetInput();
                memory.Tasks.Remove(r);Save();Dismiss(r);RefreshPlan();
            },false));
            block.Children.Add(row);
            items.Children.Add(Card(block,r.FocusUntil.HasValue?Mist:Brushes.White));
        }
    }
    void UpdateStatus() {
        if(planner==null)return;
        var focus=memory.Tasks.FirstOrDefault(r=>r.FocusUntil.HasValue);
        if(focus!=null) {
            var seconds=Math.Max(0,(int)Math.Ceiling((focus.FocusUntil.Value-DateTime.UtcNow).TotalSeconds));
            status.Text=String.Format("专注  {0:00}:{1:00}    {2}",seconds/60,seconds%60,focus.Text);
            status.TextWrapping=TextWrapping.NoWrap;status.TextTrimming=TextTrimming.CharacterEllipsis;
        } else status.Text="待完成 "+memory.Tasks.Count(r=>!r.Idea&&!r.Completed.HasValue)+"     已完成 "+memory.Tasks.Count(r=>r.Completed.HasValue)+"     互动 "+memory.Interactions;
    }
    void Focus(Reminder r) {
        Play(Motion.Idle);
        if(notice!=null && active!=r)notice.Close();
        foreach(var task in memory.Tasks)task.FocusUntil=null;
        r.Snooze=null;
        r.FocusUntil=DateTime.UtcNow.AddMinutes(3);
        Save();Dismiss(r);RefreshPlan();
        if(memory.Chat)Say(String.IsNullOrWhiteSpace(r.Step)?"先试三分钟，做一点也算。":r.Step);
    }
    void Edit(Reminder r) {
        editing=r;
        taskText.Text=r.Text;stepText.Text=r.Step??"";
        var local=r.Idea||r.Due<=DateTime.UtcNow?DateTime.Now.AddMinutes(10):r.Due.ToLocalTime();
        SelectDay(local);
        timeText.Text=local.ToString("HH:mm");
        editorTitle.Text="编辑待办 · 点日历改期";
        submit.Content="保存安排";capture.Content="转到想法箱";cancel.Visibility=Visibility.Visible;
        feedback.Text="";taskText.Focus();
    }
    void ResetInput() {
        editing=null;taskText.Clear();stepText.Clear();feedback.Text="";
        editorTitle.Text="记下任务或想法";submit.Content="定时提醒";capture.Content="存入想法箱 ↵";
        cancel.Visibility=Visibility.Collapsed;taskText.Focus();
    }
    void Commit(bool idea) {
        if(taskText.Text.Trim()==""){feedback.Text="先写下想做的事。";return;}
        var due=DateTime.UtcNow;
        if(!idea) {
            DateTime value;
            if(!DateTime.TryParseExact(timeText.Text.Trim(),new[]{"H:mm","HH:mm"},System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,out value)) {feedback.Text="请按 20:30 这样的格式填时间。";return;}
            due=day.Add(value.TimeOfDay).ToUniversalTime();
            if(due<DateTime.UtcNow.AddMinutes(-1)) {feedback.Text="这个时间已经过去了，可以点「10 分钟后」。";return;}
        }
        var r=editing??new Reminder();
        if(editing==null)memory.Tasks.Add(r);
        if(editing!=null&&!r.Idea&&r.Due!=due&&!r.OriginalDue.HasValue)r.OriginalDue=r.Due;
        r.Text=taskText.Text.Trim();r.Step=stepText.Text.Trim();r.Idea=idea;r.Due=due;r.FocusUntil=null;r.Snooze=null;
        Save();Dismiss(r);ResetInput();search.Clear();
        filter=idea?"想法箱":"日期";
        feedback.Text=idea?"已收进想法箱，可以接着记。":"已安排  "+When(r);
        RefreshPlan();scroll.ScrollToTop();CheckDue();
    }
}
