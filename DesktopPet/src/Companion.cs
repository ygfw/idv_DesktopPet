using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Pet {
    Window chat;
    double pitch,tiltEnd,chatEnd,nextChat=180;
    int lastLine=-1;
    DateTime lastMinute;
    readonly string[] defaults={
        "我刚想到一个点子。你有新想法的话，也可以先放进想法箱。",
        "要不要站起来伸个懒腰？",
        "卡住了？试试把下一步写成一个动作。",
        "先打开要用的文件，剩下的等会儿再想。",
        "喝口水，顺便看看远处吧。",
        "做完一点就可以停一下。下次从哪里接着做？"
    };
    string[] lines;
    Window dialogue;
    CheckBox chatToggle,enabled;
    void LoadDialogue() {
        lines=ParseLines(memory.ChatText??"");
        if(lines.Length==0)lines=defaults;
        lastLine=-1;
        nextChat=clock.Elapsed.TotalSeconds+(memory.ChatText==null?180:random.Next(memory.MinMinutes*60,memory.MaxMinutes*60+1));
    }
    static string[] ParseLines(string text) {
        return text.Split('\n').Select(line=>line.Trim()).Where(line=>line.Length>0).Distinct().ToArray();
    }
    string PickLine() {
        int index=random.Next(lines.Length);
        if(lines.Length>1 && index==lastLine)index=(index+random.Next(1,lines.Length))%lines.Length;
        lastLine=index;
        return lines[index];
    }
    void SyncToggle() {
        if(chatToggle!=null)chatToggle.IsChecked=memory.Chat;
        if(enabled!=null)enabled.IsChecked=memory.Chat;
    }
    void ToggleChat() {
        memory.Chat=!memory.Chat;
        SyncToggle();
        Save();
        if(!memory.Chat)HideChat();
        else {LoadDialogue();Say(PickLine());}
    }
    void HideChat() {
        if(chat!=null)chat.Close();
    }
    void PlaceChat() { PlaceBubble(chat,true); }
    void Say(string line,int previewSeconds=0,bool tilt=true) {
        if((!memory.Chat&&previewSeconds==0)||notice!=null)return;
        HideChat();
        var text=Label(line,14);
        chat=new Window {Owner=this,Width=238,SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.None,
            AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
            ShowActivated=false,ShowInTaskbar=false,Topmost=Topmost,Focusable=false,
            Content=Card(text,Paper),FontFamily=new FontFamily("Microsoft YaHei UI")};
        chat.Closed+=(s,e)=>chat=null;
        chat.MouseLeftButtonDown+=(s,e)=>HideChat();
        chat.SizeChanged+=(s,e)=>PlaceChat();
        chatEnd=clock.Elapsed.TotalSeconds+(previewSeconds>0?previewSeconds:memory.Seconds);
        if(tilt)tiltEnd=clock.Elapsed.TotalSeconds+2.5;
        PlaceChat();chat.Show();PlaceChat();
    }
    void CompanionTick(double t) {
        if(chat!=null&&(t>=chatEnd||dragging))HideChat();
        var now=DateTime.Now;
        if(lastMinute.Minute!=now.Minute||lastMinute.Date!=now.Date){
            lastMinute=now;RefreshPlan();
        }
        UpdateStatus();
        if(held||menu.IsOpen||pats.Active||motion!=Motion.Idle||autonomous!=Activity.Idle||!memory.Chat||t<nextChat||dragging||notice!=null||planner!=null||conversation!=null||smart!=null||dialogue!=null||chat!=null||
            memory.Tasks.Any(r=>r.FocusUntil.HasValue))return;
        nextChat=t+random.Next(memory.MinMinutes*60,memory.MaxMinutes*60+1);
        Say(PickLine());
    }
}
