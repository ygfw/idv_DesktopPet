using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

sealed class LucaReply {
    public string person {get;set;}
    public int minutes {get;set;}
    public string line {get;set;}
    public string action {get;set;}
    public string title {get;set;}
    public string due {get;set;}
    public string[] steps {get;set;}
    public bool GoodTask() {
        return !String.IsNullOrWhiteSpace(title)&&title.Length<=80&&steps!=null&&steps.Length>=1&&steps.Length<=5
            &&Array.TrueForAll(steps,x=>!String.IsNullOrWhiteSpace(x)&&x.Length<=60);
    }
}
sealed class LucaAI {
    public class Envelope {
        public class Choice { public class Message {public string content {get;set;}} public Message message {get;set;} }
        public Choice[] choices {get;set;}
    }
    public static async Task<LucaReply> Ask(string key,string instruction,object input,CancellationToken cancel,HttpMessageHandler handler) {
        var json=new JavaScriptSerializer {MaxJsonLength=65536,RecursionLimit=16};
        var body=new {
            model="deepseek-flash",thinking=new {type="disabled"},max_tokens=500,
            response_format=new {type="json_object"},
            messages=new[]{
                new {role="system",content="你是桌宠卢卡，一位好奇、风趣的年轻发明家，用自然简短的中文回答。不要声称已执行操作。仅输出 JSON。"+instruction},
                new {role="user",content=json.Serialize(input)}
            }
        };
        System.Net.ServicePointManager.SecurityProtocol|=System.Net.SecurityProtocolType.Tls12;
        using(var client=new HttpClient(handler)) {
            client.Timeout=TimeSpan.FromSeconds(22);
            client.MaxResponseContentBufferSize=65536;
            client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",key);
            using(var data=new StringContent(json.Serialize(body),Encoding.UTF8,"application/json"))
            using(var response=await client.PostAsync("https://api.deepseek.com/chat/completions",data,cancel)) {
                if(!response.IsSuccessStatusCode)throw new HttpRequestException();
                var result=json.Deserialize<Envelope>(await response.Content.ReadAsStringAsync());
                var reply=json.Deserialize<LucaReply>(result.choices[0].message.content);
                if(reply==null)throw new FormatException();
                return reply;
            }
        }
    }
}
