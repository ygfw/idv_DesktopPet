using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

partial class Pet {
    Window smart;
    void SmartSettings() {
        if(smart!=null){smart.Activate();return;}
        generation++;
        var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Brand.Folder);
        var vault=new KeyStore(folder);
        var panel=new StackPanel();
        var window=smart=PanelWindow(Brand.Name+" · 智能设置",490,panel,"智能设置","DeepSeek 密钥由当前 Windows 账户加密保存");
        var cancel=new CancellationTokenSource();
        var key=new PasswordBox {Template=FieldTemplate,MaxLength=512,Padding=new Thickness(9),FontSize=16,BorderBrush=LineBrush};
        var status=Label("",14);status.Foreground=Teal;status.Margin=new Thickness(0);
        var saved=Note("");
        Action refresh=()=>saved.Text=vault.Exists?"已保存密钥。留空可测试已存密钥，输入新密钥可替换。":"尚未配置。请粘贴 DeepSeek API Key。";
        refresh();
        panel.Children.Add(Label("API Key",16));
        panel.Children.Add(saved);
        panel.Children.Add(key);
        panel.Children.Add(Note("测试只请求模型列表，不会保存密钥。"));
        panel.Children.Add(status);
        var row=Row();
        panel.Children.Add(row);
        panel.Children.Add(new Separator{Margin=new Thickness(0,14,0,12)});
        panel.Children.Add(Label("自动互动",17));
        var touch=new CheckBox{Template=SwitchTemplate,Content="AI 互动反馈（点击、摸头、拖动，每 45 秒最多一次）",IsChecked=memory.AITouch};
        var thought=new CheckBox{Template=SwitchTemplate,Content="AI 自主思考（白天，每 30 分钟最多一次）",IsChecked=memory.AIThought};
        touch.Margin=thought.Margin=new Thickness(0,7,0,7);
        panel.Children.Add(touch);panel.Children.Add(thought);
        panel.Children.Add(Note("开启后会发送互动类型和角色属性，消耗 API 额度。关闭闲聊可暂停两项。"));
        touch.Click+=(s,e)=>{generation++;memory.AITouch=touch.IsChecked==true;Save();};
        thought.Click+=(s,e)=>{generation++;memory.AIThought=thought.IsChecked==true;Save();};
        row.Children.Add(ButtonFor("测试连接",async ()=>{
            string value=key.Password.Trim();
            bool typed=value.Length>0;
            if(!typed&&vault.Exists) {
                try {value=vault.Read();}
                catch(Exception){status.Text="无法解密，请重新填写密钥。";return;}
            }
            if(!DeepSeek.Valid(value)){status.Text="请输入有效密钥。";return;}
            row.IsEnabled=key.IsEnabled=false;
            status.Text="正在连接…";
            try {
                status.Text=await DeepSeek.Probe(value,cancel.Token,new HttpClientHandler {AllowAutoRedirect=false,UseCookies=false});
                if(typed)status.Text+=" 输入尚未保存。";
            } catch(OperationCanceledException){status.Text="测试已取消或超时。";}
            catch(Exception){status.Text="连接失败，请检查网络后重试。";}
            finally{row.IsEnabled=key.IsEnabled=true;}
        },false));
        row.Children.Add(ButtonFor("保存密钥",()=>{
            var value=key.Password.Trim();
            if(!DeepSeek.Valid(value)){status.Text="请输入有效密钥。";return;}
            try {
                Directory.CreateDirectory(folder);
                vault.Save(value);
                key.Clear();refresh();status.Text="已在本机加密保存。";
            } catch(Exception){status.Text="保存失败，请检查本机目录权限。";}
        },true));
        row.Children.Add(ButtonFor("删除密钥",()=>{
            if(!vault.Exists){status.Text="没有已保存的密钥。";return;}
            if(MessageBox.Show(window,"删除本机保存的密钥？","智能设置",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            try {vault.Delete();key.Clear();refresh();status.Text="已删除本机密钥。";}
            catch(Exception){status.Text="删除失败，请检查文件权限。";}
        },false));
        key.PasswordChanged+=(s,e)=>status.Text="";
        window.Closed+=(s,e)=>{cancel.Cancel();cancel.Dispose();key.Clear();smart=null;};
        window.Show();
    }
}
