using System;
using System.IO;
using System.Linq;
using System.Threading;

namespace Glow
{
    internal static class FeedTest
    {
        static int checks;
        static void Require(bool ok,string message)
        {
            if(!ok)throw new Exception(message);
            checks++;
        }
        static void Reject(Action f,string what)
        {
            try{f();}catch(InvalidDataException){checks++;return;}
            throw new Exception("Accepted "+what);
        }
        internal static string Json(string v, string hash,long size)
        {
            string t="v"+v;
            return "{\"draft\":false,\"prerelease\":false,\"tag_name\":\""+t+"\",\"html_url\":\""+Release.Site+"/releases/tag/"+t+
                "\",\"assets\":[{\"name\":\"notes.txt\"},{\"name\":\""+Release.Asset+"\",\"size\":"+size+
                ",\"browser_download_url\":\""+Release.Site+"/releases/download/"+t+"/"+Release.Asset+
                "\",\"digest\":\"sha256:"+hash+"\",\"state\":\"uploaded\"}]}";
        }
        static void Safety()
        {
            string v=Release.Current.ToString(3);
            var data=File.ReadAllBytes(Names.Executable);
            string hash=Release.Digest(new MemoryStream(data));
            string doc=Json(v,hash,data.Length);
            var r=Release.Parse(doc);
            Require(r.Version==Release.Current&&r.Hash==hash,"valid");
            Require(Release.Parse(Json("1.10.0",hash,data.Length)).Version>new Version(1,9,1),"numeric versions");
            foreach(string wrong in new[]{"01.5.0","1.2","1.3.5-rc","1.0.0.0","77777.1.0","3.0.0/../"})
                Reject(()=>Release.Parse(Json(wrong,hash,data.Length)),wrong);
            foreach(string bad in new[]{doc.Replace("draft\":false","draft\":true"),doc.Replace("prerelease\":false","prerelease\":true"),
                doc.Replace("uploaded","pending"),doc.Replace(Release.Asset,"setup.exe"),doc.Replace(Release.Asset+"\"",Release.Asset+"?q\""),
                doc.Replace("download/","download/../"),doc.Replace("https:","http:"),doc.Replace(hash,"bad"),doc.Replace(Release.Project,"other/different"),
                Json(v,hash,0),Json(v,hash,Release.MaxBytes+1),doc.Replace("sha256:","sha1:")})
                Reject(()=>Release.Parse(bad),"unexpected metadata");
            Require(GitHubFeed.AssetHost(new Uri("https://release-assets.githubusercontent.com/1?x=2")),"CDN");
            foreach(string u in new[]{"http://release-assets.githubusercontent.com/a","https://release-assets.githubusercontent.com.invalid/",
                "https://release-assets.githubusercontent.com:8443/a","https://github.com/","https://user@objects.githubusercontent.com/a","file:///C:/test.exe"})
                Require(!GitHubFeed.AssetHost(new Uri(u)),u);
            int last=-1;
            r.Save(new MemoryStream(data),n=>{Require(n>last&&n<=100,"monotonic");last=n;},CancellationToken.None);
            Require(last==100&&r.Matches(r.FileName),"downloaded");
            var altered=(byte[])data.Clone();altered[133]^=127;
            foreach(var invalid in new[]{altered,data.Take(12545).ToArray(),data.Concat(new byte[]{42}).ToArray()})
                Reject(()=>r.Save(new MemoryStream(invalid),null,CancellationToken.None),"corrupt stream");
            var other=Release.Parse(Json("1.8.4",hash,data.Length));
            Reject(()=>other.Save(new MemoryStream(data),null,CancellationToken.None),"wrong version resource");
            using(var c=new CancellationTokenSource()){
                try{r.Save(new MemoryStream(data),p=>c.Cancel(),c.Token);throw new Exception("cancel");}
                catch(OperationCanceledException){checks++;}
            }
            Require(r.Matches(r.FileName),"previous good file not discarded");
            Require(Directory.GetFiles(Store.Root,"*.partial",SearchOption.AllDirectories).Length==0,"no partials");
        }
        static void Real()
        {
            var client=new GitHubFeed();
            using(var cts=new CancellationTokenSource(120000)){
                var r=client.Find(cts.Token);
                Console.WriteLine("Current "+Release.Current+" Latest "+r.Version+" Size "+r.Size);
                client.Download(r,null,cts.Token);
                Require(r.Matches(r.FileName),"official EXE");
                Console.WriteLine("Official asset verified, not run. SHA256 "+r.Hash);
            }
        }
        [STAThread] public static int Main(string[] args)
        {
            try{
                Store.Root=Path.GetFullPath("bin/feed-"+Guid.NewGuid().ToString("N"));
                Safety();
                if(args.Contains("--github"))Real();
                Console.WriteLine("PASS "+checks);return 0;
            }catch(Exception ex){
                Console.Error.WriteLine(ex.GetType().Name+" "+ex.Message.Split('?')[0]);
                Console.Error.WriteLine(ex.StackTrace);return 1;
            }
        }
    }
}
