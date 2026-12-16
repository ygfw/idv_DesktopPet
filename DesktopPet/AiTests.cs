using System;
using System.IO;
using System.Net.Http;
using System.Threading;

class AiTests {
    static void Check(bool ok) {if(!ok)throw new Exception("AI check failed");}
    static void Main(string[] args) {
        Check(!new LucaReply{title="x",steps=new[]{""}}.GoodTask());
        Check(new LucaReply{title="x",steps=new[]{"a","b"}}.GoodTask());
        Console.WriteLine("Draft validation PASS");
        if(args.Length==0||args[0]!="--live")return;
        var vault=new KeyStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LucaPreview"));
        var key=vault.Read();
        var prompts=new[]{"用 line 回答用户，提到偏好里的颜色。","根据互动事件返回 line，40字内。",
            "选择 action 为 Idle、Tilt 或 Stretch，line 是一句40字内的研究随想。",
            "返回 title、steps（3个短步骤）、due（yyyy-MM-dd HH:mm）。"};
        object[] data={new {message="选个笔记本",preference="喜欢蓝色"},new {trigger="被摸头",state=new PetState()},
            new {trigger="自主思考",state=new PetState()},new {message="明晚八点整理错题",now="2026-12-17 11:00"}};
        for(int i=0;i<4;i++){
            var reply=LucaAI.Ask(key,prompts[i],data[i],CancellationToken.None,
                new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}).GetAwaiter().GetResult();
            if(i<3)Check(!String.IsNullOrWhiteSpace(reply.line));
            if(i==0)Check(reply.line.Contains("蓝"));
            if(i==1)Check(reply.line.Length<=60);
            if(i==2)Check(Array.IndexOf(new[]{"Idle","Tilt","Stretch"},reply.action)>=0);
            if(i==3)Check(reply.GoodTask()&&reply.due=="2026-12-18 20:00");
            Console.WriteLine("Live scenario "+i+" PASS");
        }
    }
}
