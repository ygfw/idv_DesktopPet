using System.Windows.Media;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

partial class Pet {
    Window conversation;
    int generation;
    bool reacting;
    double nextReaction,nextThought=180;
    async Task<LucaReply> RequestAI(string instruction,object input,CancellationToken token) {
        var vault=new KeyStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Brand.Folder));
        if(!vault.Exists)throw new FileNotFoundException();
        return await LucaAI.Ask(vault.Read(),instruction,input,token,
            new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
    }
    bool QuietAI() {
        return !memory.Chat||held||dragging||menu.IsOpen||conversation!=null||smart!=null||
            dialogue!=null||planner!=null||notice!=null||chat!=null||memory.Tasks.Any(r=>r.FocusUntil.HasValue);
    }
    async void ReactAI(string trigger) {
        bool thought=trigger==null;
        double now=clock.Elapsed.TotalSeconds;
        int hour=DateTime.Now.Hour;
        if(reacting||QuietAI()||motion!=Motion.Idle||autonomous!=Activity.Idle)return;
        if(thought) {
            if(!memory.AIThought||!memory.Autonomous||now<nextThought||hour<7||hour>=23||pats.Active)return;
            nextThought=now+1800;
        } else {
            if(!memory.AITouch||now<nextReaction)return;
            nextReaction=now+45;
        }
        int stamp=++generation;
        reacting=true;
        try {
            var reply=await RequestAI(thought?
                "根据六项属性选择 action 为 Idle、Tilt 或 Stretch，line 是一句不超过40字的研究随想。":
                "根据互动事件返回 line，一句不超过40字的即兴回应。",
                new {trigger=trigger??"自主思考",state=memory.State},CancellationToken.None);
            if(stamp!=generation||QuietAI()||clock.Elapsed.TotalSeconds-now>12||motion!=Motion.Idle||
                autonomous!=Activity.Idle||String.IsNullOrWhiteSpace(reply.line)||reply.line.Length>60)return;
            if(thought) {
                if(!memory.AIThought||!memory.Autonomous||pats.Active)return;
                var a=reply.action=="Tilt"?Activity.Tilt:reply.action=="Stretch"?Activity.Stretch:Activity.Idle;
                if(a==Activity.Stretch)stretchEnd=clock.Elapsed.TotalSeconds+3;
                if(a==Activity.Tilt)tiltEnd=clock.Elapsed.TotalSeconds+2.5;
            } else if(!memory.AITouch)return;
            Say(reply.line,0,!thought);
        } catch(Exception) { /* Offline animation remains active. */ }
        finally {reacting=false;}
    }
    void TalkAI() {
        if(conversation!=null){conversation.Activate();return;}
        generation++;
        var panel=new StackPanel();
        var win=conversation=PanelWindow("卢卡 · 智能助手",510,panel);
        var cancelAI=new CancellationTokenSource();
        var history=new List<string>();
        panel.Children.Add(WorkshopTitle("卢卡的实验手记","和卢卡聊聊，或把想法拆成几个小步骤"));
        bool taskMode=false;
        var tabs=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=2};
        var chatTab=ButtonFor("自由对话",()=>{},true);
        var taskTab=ButtonFor("拆解待办",()=>{},false);
        tabs.Children.Add(chatTab);tabs.Children.Add(taskTab);panel.Children.Add(tabs);
        var stream=new StackPanel{Margin=new Thickness(0,5,10,5)};
        var output=new ScrollViewer{Height=Math.Min(245,SystemParameters.WorkArea.Height*.33),
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=stream};
        panel.Children.Add(output);
        var compose=new DockPanel();
        var buttons=Row();DockChild(compose,buttons,Dock.Right);
        var prompt=Input(800);
        prompt.TextWrapping=TextWrapping.Wrap;prompt.MaxHeight=85;prompt.MinHeight=40;
        prompt.VerticalContentAlignment=VerticalAlignment.Center;
        prompt.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        prompt.Margin=new Thickness(0,4,8,4);
        compose.Children.Add(prompt);panel.Children.Add(compose);
        var hint=Note("发给 DeepSeek，附带最近三轮对话。关闭窗口后清空。");
        panel.Children.Add(hint);
        Action welcome=()=>{
            stream.Children.Clear();
            if(taskMode)ShowMessage(stream,"告诉我任务和时间，我来拟一份草稿。",false);
            else ShowMessage(stream,"我刚把电路接好。今天想聊点什么？",false);
            var examples=taskMode?new[]{"明晚八点整理物理错题","周六上午十点准备读书分享"}:
                new[]{"你最近在研究什么？","给我一个有趣的物理小实验"};
            var caption=Note("点选示例填入输入框");caption.Margin=new Thickness(0,16,0,5);
            stream.Children.Add(caption);
            foreach(var example in examples) {
                var sample=example;
                var pick=ButtonFor(sample,()=>{prompt.Text=sample;prompt.Focus();prompt.CaretIndex=prompt.Text.Length;},false);
                pick.HorizontalAlignment=HorizontalAlignment.Left;
                stream.Children.Add(pick);
            }
        };
        welcome();
        var note=Input(500);note.Text=memory.AINote??"";note.TextWrapping=TextWrapping.Wrap;note.MaxHeight=85;
        var notes=new StackPanel();
        notes.Children.Add(Label("仅保存在本机。勾选下方选项才随自由对话发送。清空后点击保存即可删除。",13));
        notes.Children.Add(note);
        var share=new CheckBox{Content="本次窗口的自由对话附带已保存记忆",Margin=new Thickness(0,6,0,6)};
        notes.Children.Add(share);
        notes.Children.Add(ButtonFor("保存记忆",()=>{
            memory.AINote=note.Text.Trim();Save();
            history.Clear();welcome();
            hint.Text="已更新本机记忆，当前对话已清空。";
        },false));
        panel.Children.Add(new Expander{Header="长期记忆 · 只记下你填写的偏好",Content=notes,Margin=new Thickness(0,10,0,0)});
        share.Unchecked+=(s,e)=>{history.Clear();welcome();};
        LucaReply draft=null;
        var apply=ButtonFor("填入待办",()=>{
            if(draft==null)return;
            if(planner==null)Plan();
            if(editing!=null||taskText.Text.Trim()!=""||stepText.Text.Trim()!=""){
                hint.Text="请先处理待办编辑器中的内容。";return;
            }
            taskText.Text=draft.title;
            stepText.Text=String.Join(" → ",draft.steps);
            DateTime when;
            if(DateTime.TryParseExact(draft.due,"yyyy-MM-dd HH:mm",System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,out when)&&when>DateTime.Now) {
                SelectDay(when);timeText.Text=when.ToString("HH:mm");
            } else timeText.Clear();
            feedback.Text="请核对日期、时间和步骤，再点定时提醒或存入想法箱。";
            planner.Activate();
        },false);
        apply.Visibility=Visibility.Collapsed;
        var send=ButtonFor("发送",async ()=>{
            string message=prompt.Text.Trim();
            if(message.Length==0){hint.Text="请先输入内容，或点选一条示例。";prompt.Focus();return;}
            bool task=taskMode;
            apply.Visibility=Visibility.Collapsed;
            buttons.IsEnabled=tabs.IsEnabled=notes.IsEnabled=prompt.IsEnabled=false;
            hint.Text="卢卡正在思考…";
            try {
                var reply=task?await RequestAI("把要求拆成1至5步。返回 title（80字内）、steps（每步60字内的字符串数组）、due（本地时间 yyyy-MM-dd HH:mm，未指定则空字符串）。",
                    new {message,now=DateTime.Now.ToString("yyyy-MM-dd HH:mm dddd")},cancelAI.Token):
                    await RequestAI("用 line 字段回答，最多300字。",new {message,history,preference=share.IsChecked==true?memory.AINote:null},cancelAI.Token);
                if(cancelAI.IsCancellationRequested)return;
                if(task) {
                    if(!reply.GoodTask())throw new FormatException();
                    draft=reply;
                    stream.Children.Clear();
                    ShowMessage(stream,reply.title+"  "+reply.due+"\n\n• "+String.Join("\n• ",reply.steps),false);
                    output.ScrollToTop();
                    apply.Visibility=Visibility.Visible;
                    hint.Text="草稿尚未保存，请填入编辑器核对。";
                } else {
                    if(String.IsNullOrWhiteSpace(reply.line)||reply.line.Length>1200)throw new FormatException();
                    history.Add("我："+message+"\n卢卡："+reply.line);
                    if(history.Count>3)history.RemoveAt(0);
                    if(history.Count==1)stream.Children.Clear();
                    ShowMessage(stream,message,true);ShowMessage(stream,reply.line,false);
                    while(stream.Children.Count>6)stream.Children.RemoveAt(0);
                    output.ScrollToEnd();
                    hint.Text="只保留最近三轮，关窗后清空。";
                }
                prompt.Clear();
            } catch(FileNotFoundException){hint.Text="请先在智能设置保存 DeepSeek 密钥。";}
            catch(Exception){hint.Text="请求失败或格式无效，请检查智能设置后重试。";}
            finally{buttons.IsEnabled=tabs.IsEnabled=notes.IsEnabled=prompt.IsEnabled=true;prompt.Focus();}
        },true);
        prompt.ToolTip="Enter 发送，Shift + Enter 换行";
        buttons.Children.Add(send);buttons.Children.Add(apply);
        var savedChat=new List<UIElement>();
        string chatInput="",taskInput="";
        Action<bool> switchMode=task=>{
            if(taskMode==task)return;
            if(task) {
                chatInput=prompt.Text;prompt.Text=taskInput;
                savedChat.Clear();
                foreach(UIElement child in stream.Children)savedChat.Add(child);
            } else {taskInput=prompt.Text;prompt.Text=chatInput;}
            taskMode=task;
            chatTab.Background=task?Brushes.White:Teal;taskTab.Background=task?Teal:Brushes.White;
            chatTab.Foreground=task?Ink:Brushes.White;taskTab.Foreground=task?Brushes.White:Ink;
            send.Content=task?"生成草稿":"发送";
            apply.Visibility=task&&draft!=null?Visibility.Visible:Visibility.Collapsed;
            welcome();
            if(!task&&history.Count>0) {
                stream.Children.Clear();
                foreach(var item in savedChat)stream.Children.Add(item);
                output.ScrollToEnd();
            }
            if(task&&draft!=null) {
                stream.Children.Clear();
                ShowMessage(stream,draft.title+"  "+draft.due+"\n\n• "+String.Join("\n• ",draft.steps),false);
            }
            hint.Text=task?"仅发送输入和本地时间。草稿需确认后保存。":"发给 DeepSeek，附带最近三轮对话。";
            prompt.Focus();
        };
        chatTab.Click+=(s,e)=>switchMode(false);
        taskTab.Click+=(s,e)=>switchMode(true);
        prompt.PreviewKeyDown+=(s,e)=>{
            if(e.Key!=Key.Enter||!send.IsEnabled)return;
            e.Handled=true;
            if(Keyboard.Modifiers==ModifierKeys.Shift) {
                int index=prompt.SelectionStart;prompt.SelectedText="\r\n";prompt.CaretIndex=Math.Min(prompt.Text.Length,index+2);
            } else send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        win.Closed+=(s,e)=>{cancelAI.Cancel();cancelAI.Dispose();conversation=null;};
        win.Show();prompt.Focus();
    }
}
