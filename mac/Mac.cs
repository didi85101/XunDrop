using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
namespace LanDisk;

static class Mac {
    public static string Temp=Environment.GetEnvironmentVariable("XUNDROP_TEST_DIR");
    public static bool Test=> !string.IsNullOrEmpty(Temp);
    public static string Data=>Test ? Temp : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Library/Application Support/XunDrop");
    public static int LocalPort;
    public static IPAddress Bind = Test ? IPAddress.Loopback : IPAddress.Any;
    public static IPAddress Peer;
    static void SetupTestNetwork() {
        if(!Test)return;
        var pair=(Environment.GetEnvironmentVariable("XUNDROP_TEST_PAIR")??"").Split(',');
        if(pair.Length==2 && IPAddress.TryParse(pair[0],out var ip) && IPAddress.TryParse(pair[1],out var peer)
           && Lan.Private(ip) && Lan.Private(peer) && Lan.OnLink(peer.ToString(),ip)) {
            Peer=peer;Bind=ip;
        }
    }
    static readonly ConcurrentDictionary<string,TaskCompletionSource<string>> requests=new();
    public static void Send(object msg)=>Console.WriteLine(JsonSerializer.Serialize(msg));
    public static string Ask(string op,string path=""){
        string id=Guid.NewGuid().ToString("N");
        var t=new TaskCompletionSource<string>();
        requests[id]=t;
        try {Send(new{op,id,path});return t.Task.Wait(TimeSpan.FromMinutes(4))?t.Task.Result:"";}
        finally {requests.TryRemove(id,out _);}
    }
    public static string Pick(string op)=>Ask(op);
    public static void Reveal(string path)=>Send(new{op="reveal",path});
    public static bool Safe(string path) {
        try {
            path=Path.GetFullPath(path).TrimEnd('/');
            if((path+"/").StartsWith(Data+"/",StringComparison.OrdinalIgnoreCase))return false;
            for(var f=new FileInfo(path); f!=null; f=f.DirectoryName==null||f.DirectoryName=="/"?null:new FileInfo(f.DirectoryName))
                if(f.LinkTarget!=null)return false;
            return true;
        }catch{return false;}
    }
    public static X509Certificate2 Cert(){
        var ip=IPAddress.Parse(Util.LocalIP());
        string file=Path.Combine(Data,"server-"+ip+".pfx");
        if(File.Exists(file)){
            var cert=X509CertificateLoader.LoadPkcs12FromFile(file,"");
            if(cert.NotAfter>DateTime.Now.AddDays(7))return cert;
        }
        using var rsa=RSA.Create(2048);
        var req=new CertificateRequest("CN=XunDrop",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var san=new SubjectAlternativeNameBuilder();
        san.AddIpAddress(ip);san.AddDnsName("localhost");
        if(!IPAddress.IsLoopback(ip))san.AddIpAddress(IPAddress.Loopback);
        if(Test&&Peer!=null&&!Bind.Equals(ip))san.AddIpAddress(Bind);
        req.CertificateExtensions.Add(san.Build());
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection{new Oid("1.3.6.1.5.5.7.3.1")},false));
        using var c=req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(365));
        var pfx=c.Export(X509ContentType.Pfx,"");
        File.WriteAllBytes(file,pfx);
        return X509CertificateLoader.LoadPkcs12(pfx,"");
    }
    static int Main(){
        try{
            Directory.CreateDirectory(Data,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
            SetupTestNetwork();
            var cfg=Config.Load();
            cfg.Running=false;
            cfg.Visitors.Load(Path.Combine(Data,"visitors10.json"));
            var ui=new MainForm();
            var lan=new HttpServer{Cfg=cfg,Ui=ui,Tls=true,Cert=Cert()};
            var local=new HttpServer{Cfg=cfg,Ui=ui,PlainLan276=true};
            ui.Tag=lan;
            if(!local.Start(18422)||!lan.Start(8422))throw new IOException("无法监听本机端口，请关闭其他快传进程再试");
            LocalPort=local.Port;
            if(!Test || (Peer!=null && Environment.GetEnvironmentVariable("XUNDROP_TEST_ADAPTER")==Bind.ToString()))ui.disco=new Discovery(cfg,lan.Port);
            Send(new{op="ready",url=$"http://127.0.0.1:{local.Port}/files/?ui=334",port=lan.Port,topmost=cfg.Topmost});
            string lastIP=Util.LocalIP();
            using var monitor=new System.Threading.Timer(_=>{
                if(Test)return;
                try{
                    string ip=Util.LocalIP(true);
                    if(lastIP!=ip) {ui.DetectAddress30();lastIP=ip;}
                }catch(Exception e){Console.Error.WriteLine(e.Message);}
            },null,30000,30000);
            string line;
            while((line=Console.ReadLine())!=null){
                var x=JsonSerializer.Deserialize<Dictionary<string,string>>(line);
                if(x.TryGetValue("id",out var id)&&requests.TryGetValue(id,out var t))t.TrySetResult(x.GetValueOrDefault("path",""));
            }
            lan.Stop();local.Stop();ui.disco?.Dispose();return 0;
        }catch(Exception e){Send(new{op="error",message=e.Message});Console.Error.WriteLine(e);return 1;}
    }
}
class MainForm {
    public Discovery disco;
    public HttpServer Tag;
    public int MountNonce30=0;
    public string MountPhase30="idle",MountMessage30="",MountDetail30="";
    public bool IsDisposed=>false;
    public bool InvokeRequired=>false;
    public object Invoke(Delegate f)=>f.DynamicInvoke();
    public void InvokeIfRequired(Action a)=>a();
    public void BeginInvoke(Action a)=>Task.Run(a);
    public void RefreshState()=>disco?.PokeNow();
    public void QuitFromApi()=>Mac.Send(new{op="quit"});
    public void SetTopmost30(bool value){Tag.Cfg.Topmost=value;Mac.Send(new{op="top",value});}
    public void ShowNativeAdvanced30()=>Mac.Reveal(Mac.Data);
    public void SetProtocol30(bool secure){Tag.PlainLan276=!secure;Tag.Tls=secure;if(disco!=null)disco.Plain276=!secure;RefreshState();}
    public void DetectAddress30(){var ip=Util.LocalIP(true);Tag.Cert=Mac.Cert();disco?.UpdateAddress(ip);}
    public void RefreshDevices30()=>RefreshState();
    public List<PeerItem> CurrentPeers()=>disco?.Snapshot(Tag.Cfg)??new();
    public string KnownPeerName(string ip)=>CurrentPeers().FirstOrDefault(x=>x.Ip==ip)?.Name??"";
    public string ShareAuthority()=>Util.LocalIP()+":"+Tag.Port;
    public string DomainLink()=>ShareAuthority();
    public int TlsPort()=>Tag.Tls?Tag.Port:0;
    public string ConnectTarget30(string target){
        if(!Uri.TryCreate(target.Contains("://")?target:"https://"+target,UriKind.Absolute,out var uri)||uri.Scheme!="https"&&uri.Scheme!="http"||uri.UserInfo!=""||uri.Port<=0||!Lan.OnLink(uri.Host)||IPAddress.IsLoopback(IPAddress.Parse(uri.Host)))return "请输入同一局域网的设备 IP 和端口";
        string k=uri.Host+":"+(uri.IsDefaultPort&&!target.Contains("://")&&!target.Contains(":")?8422:uri.Port);
        if(!Tag.Cfg.Manual.Contains(k))Tag.Cfg.Manual.Add(k);
        Tag.Cfg.Save();RefreshState();return "";
    }
    public string PeerAction30(string ip,int port,string action){
        if(action=="mount"){
            var d=CurrentPeers().FirstOrDefault(x=>x.Ip==ip&&x.Port==port&&x.Sharing&&x.Online);
            if(d==null||!Lan.OnLink(ip)||Mac.Test)return "设备未开启共享或当前不能挂载";
            if(MountPhase30=="busy")return "正在挂载";
            MountPhase30="busy";
            Task.Run(()=>{
                var path=Mac.Ask("mount",(d.Plain276?"http":"https")+"://"+ip+":"+port+"/mnt/"+Uri.EscapeDataString(d.Share)+"/");
                if(path.StartsWith("/Volumes/")){
                    Disk272.First=path;Disk272.Peer=ip+":"+port;MountMessage30="挂载成功";MountPhase30="ok";
                }else{MountMessage30=path==""?"挂载超时":path;MountPhase30="error";}
                MountNonce30++;
            });
            return "";
        }
        if(action!="remove")return "无效操作";
        Tag.Cfg.Manual.Remove(ip+":"+port);Tag.Cfg.Save();RefreshState();return "";
    }
}
static class HostDelete {
    public static void Remove(string path,bool folder,string mode=""){
        if(!Mac.Safe(path))throw new IOException("路径无效");
        if(mode=="permanent"){if(folder)Directory.Delete(path,true);else File.Delete(path);}
        else if(Mac.Ask("trash",path)!="ok")throw new IOException("无法移入废纸篓");
    }
}
static class Branding {public static string Version=>"default";public static byte[] Png=>null;}
static class Disk272 {
    public static string First="",Peer="";
    public static int Count=>First==""?0:1;
    public static void Release(bool a,bool b){
        if(First!=""&&Mac.Ask("unmount")=="ok"){First="";Peer="";}
    }
}
static class Autostart {
    static bool enabled=Environment.GetEnvironmentVariable("XD_LOGIN_ACTIVE")=="1";
    public static bool IsSet()=>enabled;
    public static bool Set(bool on,out string err){
        err=Mac.Test?"测试模式不更改登录项":Mac.Ask("login",on?"on":"off");
        if(err!="ok")return false;
        enabled=on;err="";return true;
    }
}
