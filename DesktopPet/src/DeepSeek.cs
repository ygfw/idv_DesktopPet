using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

sealed class KeyStore {
    readonly string path;
    public KeyStore(string folder) {path=Path.Combine(folder,"secrets.dat");}
    public bool Exists {get{return File.Exists(path);}}
    public void Delete(){File.Delete(path);}
    public void Save(string key) {
        byte[] bytes=Encoding.UTF8.GetBytes(key);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllBytes(temp,ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
            if(Exists)File.Replace(temp,path,null);
            else File.Move(temp,path);
        } finally {
            Array.Clear(bytes,0,bytes.Length);
            File.Delete(temp);
        }
    }
    public string Read() {
        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
        try{return Encoding.UTF8.GetString(bytes);}
        finally{Array.Clear(bytes,0,bytes.Length);}
    }
}

static class DeepSeek {
    public static bool Valid(string key) {
        if(String.IsNullOrEmpty(key)||key.Length>512)return false;
        foreach(char c in key)if(c<=32||c>=127)return false;
        return true;
    }
    public static async Task<string> Probe(string key,CancellationToken token,HttpMessageHandler handler) {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using(var client=new HttpClient(handler)) {
            client.Timeout=TimeSpan.FromSeconds(12);
            client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",key);
            using(var response=await client.GetAsync("https://api.deepseek.com/models",token)) {
                switch(response.StatusCode) {
                    case HttpStatusCode.OK:return "已连接，模型列表接口可用。";
                    case HttpStatusCode.Unauthorized:
                    case HttpStatusCode.Forbidden:return "认证失败，请检查密钥和权限。";
                    default:return "连接未通过，HTTP "+(int)response.StatusCode+"。";
                }
            }
        }
    }
}
