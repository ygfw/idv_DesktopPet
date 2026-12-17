using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;

partial class Pet {
    DateTime digestAfter;
    bool followBalloon;
    Window tracking;
    Action drawTracking;
    DateTime workDay=DateTime.Today;
    void WorkTick() {
        var now=DateTime.UtcNow;
        if(workDay!=DateTime.Today) {
            if(planner!=null&&day==workDay&&editing==null&&filter=="日期"&&taskText.Text=="")SelectDay(DateTime.Today);
            workDay=DateTime.Today;
        }
        if(drawTracking!=null)drawTracking();
        if(notice!=null||memory.Tasks.Any(r=>r.FocusUntil.HasValue))return;
        var due=memory.Tracking.Where(x=>x.DueAt(now)&&!x.Notified).ToList();
        if(due.Count>0) {
            foreach(var x in due)x.Notified=true;
            Save();
            digestAfter=now.AddMinutes(1);
            followBalloon=true;
            tray.ShowBalloonTip(8000,"工作跟踪",due.Count+" 项工作到了跟进时间，点击查看。",System.Windows.Forms.ToolTipIcon.Info);
            return;
        }
        if(now>digestAfter&&memory.LastDigest!=workDay&&DateTime.Now.Hour>=7&&DateTime.Now.Hour<23) {
            memory.LastDigest=workDay;
            int count=memory.Tasks.Count(r=>r.Carry(workDay));
            Save();
            if(count>0)followBalloon=false;
            if(count>0)tray.ShowBalloonTip(8000,"今日待办","还有 "+count+" 件之前的任务，点击查看。",System.Windows.Forms.ToolTipIcon.Info);
        }
    }
    void Journal(string title,List<ResultEntry> log,bool readOnly) {
        var panel=new StackPanel();
        var win=PanelWindow("工作成果",480,panel,"工作成果",title);
        var list=new StackPanel();
        panel.Children.Add(new ScrollViewer{Content=list,MaxHeight=260,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var body=Input(2000);body.AcceptsReturn=true;body.TextWrapping=TextWrapping.Wrap;body.Height=85;
        body.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        var target=Input(1024);
        ResultEntry editingEntry=null;
        Action refresh=null;
        refresh=()=>{
            list.Children.Clear();
            if(log.Count==0)list.Children.Add(Note("还没有记录。"));
            foreach(var entry in log.OrderByDescending(x=>x.At)) {
                var e=entry;
                var card=new StackPanel();
                card.Children.Add(Note(e.At.ToLocalTime().ToString("yyyy-MM-dd HH:mm")));
                card.Children.Add(Label(e.Text,15));
                if(!String.IsNullOrEmpty(e.Target)){
                    card.Children.Add(Note(e.Target));
                    card.Children.Add(ButtonFor("打开附件",()=>{
                        try {
                            Uri uri;
                            if(Uri.TryCreate(e.Target,UriKind.Absolute,out uri)&&(uri.Scheme=="https"||uri.Scheme=="http"))
                                System.Diagnostics.Process.Start(uri.AbsoluteUri);
                            else if(System.IO.File.Exists(e.Target)&&System.IO.Path.IsPathRooted(e.Target))
                                System.Diagnostics.Process.Start("explorer.exe","/select,\""+e.Target+"\"");
                            else MessageBox.Show(win,"未找到文件或网址无效。");
                        }catch(Exception){MessageBox.Show(win,"无法打开附件。");}
                    },false));
                }
                if(!readOnly) {
                    var row=Row();
                    row.Children.Add(ButtonFor("编辑",()=>{editingEntry=e;body.Text=e.Text;target.Text=e.Target;},false));
                    row.Children.Add(ButtonFor("删除",()=>{
                        if(MessageBox.Show(win,"删除这条成果？","成果",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                        if(editingEntry==e){editingEntry=null;body.Clear();target.Clear();}
                        log.Remove(e);Save();refresh();RefreshPlan();
                    },false));
                    card.Children.Add(row);
                }
                list.Children.Add(Card(card,Brushes.White));
            }
        };
        refresh();
        if(!readOnly) {
            panel.Children.Add(Label("进展或结果",15));panel.Children.Add(body);
            panel.Children.Add(Note("网址或本机文件路径（可选）"));panel.Children.Add(target);
            var bar=Row();panel.Children.Add(bar);
            bar.Children.Add(ButtonFor("选文件",()=>{
                var dlg=new Microsoft.Win32.OpenFileDialog();
                if(dlg.ShowDialog(win)==true)target.Text=dlg.FileName;
            },false));
            bar.Children.Add(ButtonFor("保存记录",()=>{
                if(String.IsNullOrWhiteSpace(body.Text)&&String.IsNullOrWhiteSpace(target.Text))return;
                var item=editingEntry??new ResultEntry{At=DateTime.UtcNow};
                item.Text=body.Text.Trim();item.Target=target.Text.Trim();
                if(editingEntry==null)log.Add(item);
                editingEntry=null;body.Clear();target.Clear();Save();refresh();RefreshPlan();
            },true));
            bar.Children.Add(ButtonFor("AI 总结",async ()=>{
                if(log.Count==0||body.Text.Length!=0||editingEntry!=null){MessageBox.Show(win,"需要已有记录和空白输入框。");return;}
                if(MessageBox.Show(win,"将最近 10 条记录正文发给 DeepSeek，附件字段不会发送。继续？","总结预览",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                try {
                    var reply=await RequestAI("用 line 字段总结工作成果，不推测未完成事项。",new {notes=log.OrderByDescending(x=>x.At).Take(10).Select(x=>x.Text).ToArray()},CancellationToken.None);
                    if(win.IsVisible&&body.Text==""&&editingEntry==null)body.Text=reply.line??"";
                }catch(Exception){if(win.IsVisible)MessageBox.Show(win,"请检查 DeepSeek 连接。");}
            },false));
        }
        win.ShowDialog();
    }
    static string ElapsedText(TimeSpan span) {
        return ((int)span.TotalHours)+" 小时 "+span.Minutes+" 分";
    }
    void Track() {
        if(tracking!=null){tracking.Activate();return;}
        var panel=new StackPanel();
        var win=tracking=PanelWindow("工作跟踪",470,panel);
        win.Topmost=true;
        var content=panel;
        var person=Input(40);var work=Input(100);var minutes=Input(5);minutes.Text="120";
        var form=new StackPanel();
        var box=Card(form,Brushes.White);
        box.BorderBrush=LineBrush;box.BorderThickness=new Thickness(1);
        content.Children.Add(box);
        var heading=Label("新建跟踪",16);heading.FontWeight=FontWeights.SemiBold;form.Children.Add(heading);
        form.Children.Add(Note("工作内容"));
        work.Margin=new Thickness(0,0,0,2);
        form.Children.Add(work);
        form.Children.Add(Note("试试 AI 填写：小林负责数据标注，每两小时跟进"));
        var fields=new DockPanel();
        var intervalField=new StackPanel{Width=154};
        intervalField.Children.Add(Note("跟进间隔（分钟）"));
        minutes.Margin=new Thickness(0,0,0,6);minutes.ToolTip="1 至 10080 分钟";
        intervalField.Children.Add(minutes);DockChild(fields,intervalField,Dock.Right);
        var who=new StackPanel{Margin=new Thickness(0,0,14,0)};
        who.Children.Add(Note("我找谁"));
        var contact=new DockPanel();
        var self=ButtonFor("我自己",()=>{person.Text="我自己";work.Focus();},false);
        self.Margin=new Thickness(6,0,0,6);self.Padding=new Thickness(9,4,9,4);
        DockChild(contact,self,Dock.Right);
        person.Margin=minutes.Margin;contact.Children.Add(person);who.Children.Add(contact);
        person.TextChanged+=(s,e)=>{
            bool me=person.Text.Trim()=="我自己";
            self.Background=me?Teal:Brushes.White;
            self.Foreground=me?Brushes.White:Teal;
        };
        fields.Children.Add(who);form.Children.Add(fields);
        var actions=new WrapPanel{Margin=new Thickness(0,6,0,0)};form.Children.Add(actions);
        var list=new StackPanel();content.Children.Add(list);
        var times=new Dictionary<FollowUp,TextBlock>();
        var archive=new CheckBox{Template=SwitchTemplate,Content="查看已完成",Margin=new Thickness(0,8,0,12)};
        var strip=new DockPanel();
        archive.Content="已归档";DockChild(strip,archive,Dock.Right);
        var group=Label("进行中",16);group.FontWeight=FontWeights.Bold;strip.Children.Add(group);
        content.Children.Insert(1,strip);
        drawTracking=()=>{
            var now=DateTime.UtcNow;
            win.Title=memory.Tracking.Count(x=>!x.Finished.HasValue)+" 项跟踪中     /     "+memory.Tracking.Count(x=>x.DueAt(now))+" 项待跟进";
            foreach(var pair in times) {
                var x=pair.Key;
                pair.Value.Foreground=x.DueAt(now)?Brushes.Firebrick:Muted;
                pair.Value.Text="用时 "+ElapsedText((x.Finished??x.Paused??now)-x.Started)+"   ·   "+
                    (x.Finished.HasValue?"已完成":x.Paused.HasValue?"已暂停":x.DueAt(now)?"该跟进了":"剩 "+Math.Ceiling((x.Next-now).TotalMinutes)+" 分钟");
            }
        };
        FollowUp replacing=null;
        var begin=ButtonFor("＋  开始跟踪",()=>{},true);
        var cancel=ButtonFor("取消更换",()=>{replacing=null;begin.Content="＋  开始跟踪";person.Clear();work.Clear();},false);
        cancel.Visibility=Visibility.Collapsed;
        cancel.Click+=(s,e)=>cancel.Visibility=Visibility.Collapsed;
        Action render=null;
        render=()=>{
            group.Text=archive.IsChecked==true?"已归档":"进行中";
            times.Clear();list.Children.Clear();
            foreach(var entry in memory.Tracking.Where(z=>z.Finished.HasValue==(archive.IsChecked==true)).OrderBy(z=>z.Next)) {
                var x=entry;
                var card=new StackPanel();card.Children.Add(Label(x.Person+"   /   "+x.Work,16));
                times[x]=Note("");card.Children.Add(times[x]);
                var row=new WrapPanel();card.Children.Add(row);
                if(!x.Finished.HasValue) {
                    if(!x.Paused.HasValue)row.Children.Add(ButtonFor("已跟进",()=>{x.Follow(DateTime.UtcNow);Save();render();},true));
                    row.Children.Add(ButtonFor(x.Paused.HasValue?"继续":"暂停",()=>{
                        if(x.Paused.HasValue)x.Resume(DateTime.UtcNow);else x.Paused=DateTime.UtcNow;
                        Save();render();
                    },false));
                    row.Children.Add(ButtonFor("换任务",()=>{
                        replacing=x;person.Text=x.Person;work.Clear();minutes.Text=x.Minutes.ToString();
                        begin.Content="归档并重新计时";cancel.Visibility=Visibility.Visible;work.Focus();
                    },false));
                    row.Children.Add(ButtonFor("完成",()=>{x.Finished=x.Paused??DateTime.UtcNow;Save();render();},false));
                }
                row.Children.Add(ButtonFor("进展",()=>Journal(x.Person+"  "+x.Work,x.Log,false),false));
                list.Children.Add(Card(card,Brushes.White));
            }
            if(times.Count==0)list.Children.Add(Note(archive.IsChecked==true?"还没有归档记录。":"暂无跟踪项，创建后会在这里显示倒计时。"));
            drawTracking();
        };
        archive.Click+=(s,e)=>render();
        actions.Children.Add(begin);actions.Children.Add(cancel);
        begin.Click+=(s,e)=>{
            int interval;
            if(person.Text.Trim()==""||work.Text.Trim()==""||!int.TryParse(minutes.Text,out interval)||interval<1||interval>10080){
                MessageBox.Show(win,"请填写要找的人或选择「我自己」，并检查工作内容和跟进间隔。");return;}
            var now=DateTime.UtcNow;
            if(replacing!=null) {
                if(!replacing.Finished.HasValue)replacing.Finished=replacing.Paused??now;
                replacing=null;begin.Content="＋  开始跟踪";cancel.Visibility=Visibility.Collapsed;
            }
            memory.Tracking.Add(new FollowUp{Person=person.Text.Trim(),Work=work.Text.Trim(),Started=now,Minutes=interval,Next=now.AddMinutes(interval)});
            work.Clear();archive.IsChecked=false;Save();render();
        };
        actions.Children.Add(ButtonFor("AI 填写",async ()=>{
            string input=work.Text;
            if(input.Trim()==""||MessageBox.Show(win,"仅将工作内容框中的文字发给 DeepSeek，解析要找的人、任务和间隔。继续？","预览",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            actions.IsEnabled=form.IsEnabled=false;
            try {
                var r=await RequestAI("提取 person 负责人、title 工作内容、minutes 跟进间隔整数分钟。未提供的字段留空或为0。",new {input},CancellationToken.None);
                if(!String.IsNullOrWhiteSpace(r.person))person.Text=r.person;
                if(!String.IsNullOrWhiteSpace(r.title))work.Text=r.title;
                if(r.minutes>0&&r.minutes<=10080)minutes.Text=r.minutes.ToString();
            } catch(Exception){if(win.IsVisible)MessageBox.Show(win,"解析失败，请检查连接或手动填写。");}
            finally{form.IsEnabled=actions.IsEnabled=true;}
        },false));
        render();win.Closed+=(s,e)=>{tracking=null;drawTracking=null;};win.Show();
    }
}
