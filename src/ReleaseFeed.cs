using System;
using System.IO;
using System.Net;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Glow
{
    // Only one product, stable channel and asset name. The repository and
    // destination are constants, never instructions in a downloaded document.
    internal sealed class Release
    {
        internal const string Project="zihaoc689-maker/WeiguangCursor";
        internal const string Site="https://github.com/"+Project;
        internal const string Latest="https://api.github.com/repos/"+Project+"/releases/latest";
        internal const string Asset="WeiguangCursor.exe";
        internal const int MaxBytes=32*1024*1024;
        internal static readonly Version Current=ProductVersion();
        static Version ProductVersion()
        {
            var v=typeof(Release).Assembly.GetName().Version;
            return new Version(v.Major,v.Minor,v.Build);
        }
        internal readonly Version Version;
        internal readonly long Size;
        internal readonly string Hash;
        internal string Notes {get;private set;}="";
        internal string Tag {get{return "v"+Version.ToString(3);}}
        internal string Page {get{return Site+"/releases/tag/"+Tag;}}
        internal string Url {get{return Site+"/releases/download/"+Tag+"/"+Asset;}}
        internal string DirectoryName {get{return Path.Combine(Store.Root,"Updates",Tag);}}
        internal string FileName {get{return Path.Combine(DirectoryName,Asset);}}
        internal Release(Version version,long size,string sha)
        {
            if(version==null||version.Build<0||version.Revision>=0||version.Major>65534||version.Minor>65534||version.Build>65534)
                throw new InvalidDataException("版本号不符合发布格式。");
            if(size<32768||size>MaxBytes)throw new InvalidDataException("安装文件大小超出范围。");
            if(sha==null||sha.Length!=64||!Array.TrueForAll(sha.ToCharArray(),Uri.IsHexDigit))
                throw new InvalidDataException("缺少有效的 SHA-256 校验值。请查看发布页。");
            Version=version;Size=size;Hash=sha.ToLowerInvariant();
        }

        internal static Release Parse(string json)
        {
            var parser=new JavaScriptSerializer{MaxJsonLength=1048576,RecursionLimit=18};
            var doc=parser.DeserializeObject(json) as Dictionary<string,object>;
            object pre,draft,entries,tag,page;
            if(doc==null||!doc.TryGetValue("draft",out draft)||!false.Equals(draft)||
                !doc.TryGetValue("prerelease",out pre)||!false.Equals(pre)||
                !doc.TryGetValue("tag_name",out tag)||!(tag is string)||!doc.TryGetValue("html_url",out page)||
                !doc.TryGetValue("assets",out entries)||!(entries is object[]))
                throw new InvalidDataException("未获取到有效的正式版信息。");
            string name=(string)tag;Version v;
            if(name.Length<2||name.Length>22||!Version.TryParse(name.Substring(1),out v)||v.Revision>=0||
                v.Build<0||"v"+v.ToString(3)!=name||page as string!=Site+"/releases/tag/"+name)
                throw new InvalidDataException("无法确认微光的正式版标签。");
            Release match=null;
            foreach(object item in (object[])entries){
                var a=item as Dictionary<string,object>;
                object file,state,url,digest,bytes;
                if(a==null||!a.TryGetValue("name",out file)||file as string!=Asset)continue;
                long size;
                if(match!=null||!a.TryGetValue("state",out state)||state as string!="uploaded"||
                    !a.TryGetValue("browser_download_url",out url)||!a.TryGetValue("size",out bytes)||
                    !long.TryParse(Convert.ToString(bytes,CultureInfo.InvariantCulture),NumberStyles.None,CultureInfo.InvariantCulture,out size)||
                    !a.TryGetValue("digest",out digest)||!(digest is string)||!((string)digest).StartsWith("sha256:",StringComparison.Ordinal))
                    throw new InvalidDataException("发布文件或校验信息尚不完整。请稍后再试。");
                match=new Release(v,size,((string)digest).Substring(7));
                if(url as string!=match.Url)throw new InvalidDataException("下载地址与官方仓库不一致。");
            }
            if(match==null)throw new InvalidDataException("正式版还未提供 Windows 程序。");
            object body;
            if(doc.TryGetValue("body",out body)&&body is string){
                var note=new StringBuilder();
                foreach(char c in (string)body){
                    if(note.Length>=1800)break;
                    if(c=='\n'||!char.IsControl(c))note.Append(c);
                }
                match.Notes=note.ToString().Trim();
            }
            return match;
        }
        internal static string Digest(Stream stream)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
        internal bool Matches(string path)
        {
            try{
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    if(stream.Length!=Size||Digest(stream)!=Hash)return false;
                    var ver=FileVersionInfo.GetVersionInfo(path);
                    return ver.ProductName=="微光 · Windows 鼠标指针"&&ver.FileDescription=="微光"&&
                        ver.FileMajorPart==Version.Major&&ver.FileMinorPart==Version.Minor&&ver.FileBuildPart==Version.Build&&ver.FilePrivatePart==0;
                }
            }catch(IOException){return false;}
            catch(UnauthorizedAccessException){return false;}
        }
        // Write to a random sibling, verify the exact bytes including the PE
        // product and version resources, then publish atomically on the same volume.
        internal void Save(Stream input,Action<int> progress,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Directory.CreateDirectory(DirectoryName);
            string temp=Path.Combine(DirectoryName,"download-"+Guid.NewGuid().ToString("N")+".partial");
            try{
                var buf=new byte[32768];long total=0;int pct=-1;
                using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    while(true){
                        token.ThrowIfCancellationRequested();
                        int n=input.Read(buf,0,buf.Length);
                        if(n==0)break;
                        total+=n;
                        if(total>Size)throw new InvalidDataException("下载文件过大，已停止。");
                        output.Write(buf,0,n);
                        int value=Math.Min(99,(int)(total*100/Size));
                        if(value!=pct){pct=value;progress?.Invoke(value);}
                    }
                    output.Flush(true);
                }
                token.ThrowIfCancellationRequested();
                if(total!=Size||!Matches(temp))throw new InvalidDataException("文件校验未通过，已丢弃本次下载。");
                token.ThrowIfCancellationRequested();
                if(File.Exists(FileName)){
                    if(String.Equals(Path.GetFullPath(FileName),Path.GetFullPath(Names.Executable),StringComparison.OrdinalIgnoreCase))
                        throw new IOException("请先将正在使用的微光移出更新缓存。");
                    File.Replace(temp,FileName,null);
                }else File.Move(temp,FileName);
                progress?.Invoke(100);
            }finally{try{if(File.Exists(temp))File.Delete(temp);}catch{}}
        }
    }

    internal interface IReleaseFeed
    {
        Release Find(CancellationToken token);
        void Download(Release release,Action<int> progress,CancellationToken token);
    }

    internal sealed class GitHubFeed:IReleaseFeed
    {
        internal static bool AssetHost(Uri uri)
        {
            if(uri==null||!uri.IsAbsoluteUri||uri.Scheme!=Uri.UriSchemeHttps||!uri.IsDefaultPort||
                uri.UserInfo.Length!=0||uri.Fragment.Length!=0)return false;
            return uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com"||
                   uri.Host=="github-releases.githubusercontent.com";
        }
        static void Read(Release asset,Action<Stream> consume,CancellationToken token)
        {
            bool metadata=asset==null;
            var url=new Uri(metadata?Release.Latest:asset.Url);
            for(int redirects=0;redirects<5;redirects++){
                token.ThrowIfCancellationRequested();
                var req=WebRequest.CreateHttp(url);
                req.UserAgent="WeiguangCursor/"+Release.Current;
                req.Accept=metadata?"application/vnd.github+json":"application/octet-stream";
                req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;
                req.Timeout=16000;req.ReadWriteTimeout=16000;
                req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                using(token.Register(req.Abort))
                using(var response=(HttpWebResponse)req.GetResponse()){
                    int code=(int)response.StatusCode;
                    if(!metadata&&(code==301||code==302||code==303||code==307||code==308)){
                        Uri next;
                        if(!Uri.TryCreate(url,response.Headers["Location"],out next)||!AssetHost(next))
                            throw new InvalidDataException("下载跳转地址不受信任，已停止。");
                        url=next;continue;
                    }
                    if(code!=200)throw new InvalidDataException("GitHub 暂时无法提供该文件。");
                    if((metadata&&response.ContentLength>1048576)||(!metadata&&response.ContentLength>=0&&response.ContentLength!=asset.Size))
                        throw new InvalidDataException("服务器返回的文件大小不符。");
                    using(var s=response.GetResponseStream())consume(s);
                    return;
                }
            }
            throw new InvalidDataException("下载重定向次数过多。");
        }
        public Release Find(CancellationToken token)
        {
            Release found=null;
            Read(null,stream=>{
                using(var output=new MemoryStream()){
                    byte[] buffer=new byte[8192];int n;
                    while((n=stream.Read(buffer,0,buffer.Length))>0){
                        token.ThrowIfCancellationRequested();
                        if(output.Length+n>1048576)throw new InvalidDataException("版本信息超出大小限制。");
                        output.Write(buffer,0,n);
                    }
                    found=Release.Parse(Encoding.UTF8.GetString(output.ToArray()));
                }
            },token);
            return found;
        }
        public void Download(Release release,Action<int> progress,CancellationToken token)
        {
            if(release==null)throw new ArgumentNullException("release");
            Read(release,stream=>release.Save(stream,progress,token),token);
        }
    }
}
