using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Pet {
    static TextBox Number(int value) {
        var box=Input(3);
        box.Width=56;box.Text=value.ToString();
        return box;
    }
    void DialogueSettings() {
        if(dialogue!=null){dialogue.Activate();return;}
        var panel=new StackPanel();
        dialogue=PanelWindow(Brand.Name+" · 对话设置",472,panel);
        var area=Area(CurrentScreen());
        dialogue.WindowStartupLocation=WindowStartupLocation.Manual;
        dialogue.Left=area.Left+(area.Width-dialogue.Width)/2;
        dialogue.Top=area.Top+Math.Max(0,(area.Height-560)/2);
        dialogue.Closed+=(s,e)=>{dialogue=null;enabled=null;};
        var heading=Label(Brand.Name+"会说些什么？",21);
        heading.FontWeight=FontWeights.SemiBold;
        panel.Children.Add(heading);
        enabled=new CheckBox {Content="开启随机闲聊",IsChecked=memory.Chat,Margin=new Thickness(0,7,0,10)};
        panel.Children.Add(enabled);
        panel.Children.Add(Note("每行一句，随机抽取。把光标放在某一行即可预览气泡。"));
        var editor=Input(24000);
        editor.AcceptsReturn=true;
        editor.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        editor.Height=Math.Max(85,Math.Min(210,area.Height-365));
        editor.TextWrapping=TextWrapping.Wrap;
        editor.Text=String.Join(Environment.NewLine,lines);
        panel.Children.Add(editor);
        var timing=Row();
        var min=Number(memory.MinMinutes);
        var max=Number(memory.MaxMinutes);
        var duration=Number(memory.Seconds);
        timing.Children.Add(Label("间隔  ",14));timing.Children.Add(min);
        timing.Children.Add(Label("至  ",14));timing.Children.Add(max);
        timing.Children.Add(Label("分钟      停留  ",14));timing.Children.Add(duration);
        timing.Children.Add(Label("秒",14));panel.Children.Add(timing);
        panel.Children.Add(Note("两端填相同数字可固定间隔。专注时暂停闲聊。"));
        var feedback=Note("");feedback.Foreground=Brushes.Sienna;
        panel.Children.Add(feedback);
        var actions=Row();
        actions.Children.Add(ButtonFor("保存",()=>{
            int low,high,seconds;
            var choices=ParseLines(editor.Text);
            if(choices.Length==0||choices.Any(line=>line.Length>120)) {
                feedback.Text="请至少保留一句话，每句最多 120 个字符。";return;
            }
            if(!int.TryParse(min.Text,out low)||!int.TryParse(max.Text,out high)||low<1||high<low||high>360) {
                feedback.Text="间隔请填 1 到 360 分钟，左边的数字要小于或等于右边。";return;
            }
            if(!int.TryParse(duration.Text,out seconds)||seconds<2||seconds>60) {
                feedback.Text="气泡停留时间请填 2 到 60 秒。";return;
            }
            memory.Chat=enabled.IsChecked==true;
            memory.ChatText=String.Join("\n",choices);
            memory.MinMinutes=low;memory.MaxMinutes=high;memory.Seconds=seconds;
            HideChat();SyncToggle();LoadDialogue();
            nextChat=clock.Elapsed.TotalSeconds+random.Next(low*60,high*60+1);
            Save();dialogue.Close();
        },true));
        actions.Children.Add(ButtonFor("预览气泡",()=>{
            int seconds;
            var parts=editor.Text.Split('\n');
            int current=editor.Text.Take(editor.CaretIndex).Count(c=>c=='\n');
            string line=parts[current].Trim();
            if(line==""||line.Length>120){feedback.Text="把光标放在要预览的句子里，每句最多 120 个字符。";return;}
            if(notice!=null){feedback.Text="处理完当前待办提醒后就能预览。";return;}
            if(!int.TryParse(duration.Text,out seconds)||seconds<2||seconds>60)seconds=8;
            feedback.Text="";Say(line,seconds);
            if(chat!=null)chat.Topmost=true;
        },false));
        actions.Children.Add(ButtonFor("恢复默认",()=>{
            editor.Text=String.Join(Environment.NewLine,defaults);
            min.Text="12";max.Text="20";duration.Text="8";
            feedback.Text="点击保存后生效。";
        },false));
        actions.Children.Add(ButtonFor("取消",()=>dialogue.Close(),false));
        panel.Children.Add(actions);
        dialogue.Show();editor.Focus();
    }
}
