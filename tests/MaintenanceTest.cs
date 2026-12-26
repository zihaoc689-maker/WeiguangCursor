using System;
using System.IO;
using System.Threading;

namespace Glow
{
    internal static class MaintenanceTest
    {
        static int n;
        static void Check(bool state,string message){if(!state)throw new Exception(message);n++;}
        static void Run(string path)
        {
            var old=Maintenance.Prior;
            Check(Maintenance.Previous()==null,"isolated app");
            if(path=="--github"){
                using(var cts=new CancellationTokenSource(TimeSpan.FromSeconds(80)))
                    new GitHubFeed().Download(old,null,cts.Token);
                path=old.FileName;
            }
            Check(old.Matches(path),"verified official 1.4 EXE");
            Directory.CreateDirectory(Maintenance.Archive);
            string backup=Path.Combine(Maintenance.Archive,"WeiguangCursor-"+Guid.NewGuid().ToString("N")+".bak");
            File.Copy(path,backup);Check(Maintenance.Previous()==backup,"archive");
            string bad=Path.Combine(Maintenance.Archive,"WeiguangCursor-unverified.bak");
            File.Copy(path,bad);
            using(var f=new FileStream(bad,FileMode.Open,FileAccess.Write)){f.WriteByte(3);}
            Check(!old.Matches(bad),"damaged backup rejected");
            var current=Path.Combine(Store.Root,"copy.exe");
            File.Copy(Names.Executable,current);
            bool refused=false;
            try{UpdateInstaller.Swap(old,current,id=>{throw new Exception("bad launch");},bad);}
            catch(InvalidDataException){refused=true;}
            Check(refused&&!old.Matches(current),"swap fail closed");
            string expected;
            using(var f=File.OpenRead(current))expected=Release.Digest(f);
            bool tried=false;
            try{UpdateInstaller.Swap(old,current,id=>{tried=old.Matches(current);throw new IOException("injected launch failure");},backup);}
            catch(IOException){}
            using(var f=File.OpenRead(current))Check(tried&&expected==Release.Digest(f),"launch failure restores original bytes");
            Store.Save(new Options{Shape=5,Mixed=true,PanMark=true});Maintenance.KeepCurrent();
            var saved=Directory.GetFiles(Path.Combine(Store.Root,"Backups"));
            Check(saved.Length==1&&Store.Read(saved[0]).PanMark,"config retained");
            string installed=null;
            UpdateInstaller.Swap(old,current,id=>installed=id,backup);
            Check(installed!=null&&old.Matches(current)&&File.Exists(current+".previous-"+installed+".bak"),"rollback validated");
            Directory.CreateDirectory(old.DirectoryName);
            if(!File.Exists(old.FileName))File.Copy(path,old.FileName);
            string temp=Path.Combine(old.DirectoryName,"download-"+Guid.NewGuid().ToString("N")+".partial");
            File.WriteAllText(temp,"incomplete");
            string unknown=Path.Combine(old.DirectoryName,"keep.txt");File.WriteAllText(unknown,"user");
            string other=Path.Combine(Maintenance.Cache,"v1.5.0",Release.Asset);Directory.CreateDirectory(Path.GetDirectoryName(other));
            File.Copy(Names.Executable,other);
            Check(Maintenance.Removable(other).Count==0,"running/ready/previous and live download retained");
            File.SetLastWriteTimeUtc(temp,DateTime.UtcNow.AddDays(-1));
            Check(Maintenance.Clean(other)==1&&!File.Exists(temp),"old incomplete only");
            Check(Maintenance.Clean(null)==1&&!File.Exists(other),"old download only");
            Check(File.Exists(unknown)&&File.Exists(old.FileName)&&File.Exists(backup)&&File.Exists(saved[0])&&File.Exists(Store.PathName),"retained exclusions");
        }
        [STAThread]public static int Main(string[] args){
            try{
                Store.Root=Path.GetFullPath("bin/rollback-"+Guid.NewGuid().ToString("N"));
                if(args.Length!=1)throw new ArgumentException("Supply the official 1.4.0 EXE or --github.");
                Run(args[0]);Console.WriteLine("PASS "+n);return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
