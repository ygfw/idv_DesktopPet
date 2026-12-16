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
        var window=smart=PanelWindow(Brand.Name+" · 智能设置",450,panel);
        var cancel=new CancellationTokenSource();
        var key=new PasswordBox {MaxLength=512,Padding=new Thickness(9),FontSize=16};
        var status=Label("",14);
        var saved=Label("",14);
        Action refresh=()=>saved.Text=vault.Exists?"已保存密钥。留空可测试已存密钥，输入新密钥可替换。":"尚未配置。请粘贴 DeepSeek API Key。";
        refresh();
        panel.Children.Add(Label("DeepSeek 连接设置",21));
        panel.Children.Add(saved);
        panel.Children.Add(key);
        panel.Children.Add(Label("测试连接只请求模型列表。测试不会保存输入，也不会发送待办或聊天内容。",13));
        var touch=new CheckBox{Content="AI 互动反馈（点击、摸头、拖动，每 45 秒最多一次）",IsChecked=memory.AITouch};
        var thought=new CheckBox{Content="AI 自主思考（白天，每 30 分钟最多一次）",IsChecked=memory.AIThought};
        panel.Children.Add(touch);panel.Children.Add(thought);
        panel.Children.Add(Label("开启后会发送事件类型及角色属性，消耗 API 额度。关闭闲聊可暂停两项。",13));
        touch.Click+=(s,e)=>{generation++;memory.AITouch=touch.IsChecked==true;Save();};
        thought.Click+=(s,e)=>{generation++;memory.AIThought=thought.IsChecked==true;Save();};
        panel.Children.Add(status);
        var row=Row();
        panel.Children.Add(row);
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
