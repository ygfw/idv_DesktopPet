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
        var win=conversation=PanelWindow("卢卡 · 智能助手",490,panel);
        var cancelAI=new CancellationTokenSource();
        var history=new List<string>();
        var mode=new ComboBox{ItemsSource=new[]{"自由对话","创建并拆解待办"},SelectedIndex=0,Padding=new Thickness(6)};
        panel.Children.Add(mode);
        var output=Input(0);
        output.IsReadOnly=true;output.Height=195;output.TextWrapping=TextWrapping.Wrap;
        output.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        panel.Children.Add(output);
        var prompt=Input(800);
        prompt.TextWrapping=TextWrapping.Wrap;prompt.MaxHeight=85;
        panel.Children.Add(prompt);
        var hint=Label("发送给 DeepSeek。对话附带最近三轮，关窗清空。",13);
        panel.Children.Add(hint);
        var buttons=Row();panel.Children.Add(buttons);
        var note=Input(500);note.Text=memory.AINote??"";note.TextWrapping=TextWrapping.Wrap;note.MaxHeight=85;
        var notes=new StackPanel();
        notes.Children.Add(Label("仅保存在本机。勾选下方选项才随自由对话发送。清空后点击保存即可删除。",13));
        notes.Children.Add(note);
        var share=new CheckBox{Content="本次窗口的自由对话附带已保存记忆",Margin=new Thickness(0,6,0,6)};
        notes.Children.Add(share);
        notes.Children.Add(ButtonFor("保存记忆",()=>{
            memory.AINote=note.Text.Trim();Save();
            history.Clear();output.Clear();
            hint.Text="已更新本机记忆，当前对话已清空。";
        },false));
        panel.Children.Add(new Expander{Header="长期记忆 · 只记下你填写的偏好",Content=notes,Margin=new Thickness(0,10,0,0)});
        share.Unchecked+=(s,e)=>{history.Clear();output.Clear();};
        LucaReply draft=null;
        var apply=ButtonFor("填入待办编辑器",()=>{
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
            if(message.Length==0)return;
            bool task=mode.SelectedIndex==1;
            apply.Visibility=Visibility.Collapsed;
            buttons.IsEnabled=mode.IsEnabled=notes.IsEnabled=prompt.IsEnabled=false;
            hint.Text="卢卡正在思考…";
            try {
                var reply=task?await RequestAI("把要求拆成1至5步。返回 title（80字内）、steps（每步60字内的字符串数组）、due（本地时间 yyyy-MM-dd HH:mm，未指定则空字符串）。",
                    new {message,now=DateTime.Now.ToString("yyyy-MM-dd HH:mm dddd")},cancelAI.Token):
                    await RequestAI("用 line 字段回答，最多300字。",new {message,history,preference=share.IsChecked==true?memory.AINote:null},cancelAI.Token);
                if(cancelAI.IsCancellationRequested)return;
                if(task) {
                    if(!reply.GoodTask())throw new FormatException();
                    draft=reply;
                    output.Text=reply.title+"  "+reply.due+"\n• "+String.Join("\n• ",reply.steps);
                    apply.Visibility=Visibility.Visible;
                    hint.Text="草稿尚未保存，请填入编辑器核对。";
                } else {
                    if(String.IsNullOrWhiteSpace(reply.line)||reply.line.Length>1200)throw new FormatException();
                    history.Add("我："+message+"\n卢卡："+reply.line);
                    if(history.Count>3)history.RemoveAt(0);
                    output.Text=String.Join("\n\n",history);output.ScrollToEnd();
                    hint.Text="只保留最近三轮，关窗后清空。";
                }
                prompt.Clear();
            } catch(FileNotFoundException){hint.Text="请先在智能设置保存 DeepSeek 密钥。";}
            catch(Exception){hint.Text="请求失败或格式无效，请检查智能设置后重试。";}
            finally{buttons.IsEnabled=mode.IsEnabled=notes.IsEnabled=prompt.IsEnabled=true;prompt.Focus();}
        },true);
        buttons.Children.Add(send);buttons.Children.Add(apply);
        mode.SelectionChanged+=(s,e)=>{
            apply.Visibility=Visibility.Collapsed;
            output.Text=mode.SelectedIndex==1?"":String.Join("\n\n",history);
            hint.Text=mode.SelectedIndex==1?"例如：明晚八点整理物理错题。仅发送输入和本地时间。":"发送给 DeepSeek，附带最近三轮。";
        };
        prompt.KeyDown+=(s,e)=>{if(e.Key==Key.Enter&&send.IsEnabled){e.Handled=true;send.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}};
        win.Closed+=(s,e)=>{cancelAI.Cancel();cancelAI.Dispose();conversation=null;};
        win.Show();prompt.Focus();
    }
}
