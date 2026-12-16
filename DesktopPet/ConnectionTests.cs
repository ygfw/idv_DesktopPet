using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
class ConnectionTests:HttpMessageHandler {
    string expected;
    HttpStatusCode code;
    static void Check(bool ok){if(!ok)throw new Exception("Connection test failed");}
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken token) {
        Check(r.Method==HttpMethod.Get&&r.RequestUri.AbsoluteUri=="https://api.deepseek.com/models"&&r.Content==null);
        Check(r.Headers.Authorization.Scheme=="Bearer"&&r.Headers.Authorization.Parameter==expected);
        return Task.FromResult(new HttpResponseMessage(code){Content=new StringContent(expected)});
    }
    static void Main(){
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var vault=new KeyStore(dir);
        try {
            string sample=Guid.NewGuid().ToString("N");
            Check(!vault.Exists&&!DeepSeek.Valid("")&&!DeepSeek.Valid("a\nb"));
            vault.Save(sample);
            Check(vault.Read()==sample&&!File.ReadAllText(Path.Combine(dir,"secrets.dat")).Contains(sample));
            vault.Save(sample+"2");
            Check(vault.Read()==sample+"2");
            foreach(var status in new[]{HttpStatusCode.OK,HttpStatusCode.Unauthorized,HttpStatusCode.ServiceUnavailable}){
                var mock=new ConnectionTests{expected=sample,code=status};
                var reply=DeepSeek.Probe(sample,CancellationToken.None,mock).GetAwaiter().GetResult();
                Check(!reply.Contains(sample)&&reply.Contains(status==HttpStatusCode.OK?"已连接":status==HttpStatusCode.Unauthorized?"认证失败":"503"));
            }
        } finally {vault.Delete();Check(!vault.Exists);Directory.Delete(dir);}
        Console.WriteLine("Connection tests PASS");
    }
}
