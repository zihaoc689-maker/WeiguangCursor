using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Glow
{
    // Only disposable copies under bin are used. The child runs this test's
    // entry point, so it cannot change hotkeys, cursors, tray or preferences.
    internal static class RestartTest
    {
        static void Require(bool ok,string label){if(!ok)throw new Exception(label);}
        static void Prepare(out Release release)
        {
            var data=File.ReadAllBytes(Names.Executable);
            release=new Release(Release.Current,data.Length,Release.Digest(new MemoryStream(data)));
            release.Save(new MemoryStream(data),null,CancellationToken.None);
        }
        static void Test()
        {
            string root=Path.GetFullPath("bin/restart-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Store.Root=Path.Combine(root,"Data");
            Release update;Prepare(out update);
            string fake=Path.Combine(root,"样本.exe");
            File.WriteAllText(fake,"old bytes");
            bool failed=false;
            try{UpdateInstaller.Swap(update,fake,id=>{
                Require(update.Matches(fake),"unexpected payload");
                failed=true;throw new IOException("expected simulated launch failure");
            });}catch(IOException){}
            Require(failed&&File.ReadAllText(fake)=="old bytes","restore old file");
            Require(Directory.GetFiles(root,"*.tmp").Length==0,"temporary file cleanup");
            File.WriteAllText(update.FileName,"tampered");
            bool refused=false;
            try{UpdateInstaller.Swap(update,fake,id=>{throw new Exception("bad bytes reached launch");});}
            catch(InvalidDataException){refused=true;}
            Require(refused&&File.ReadAllText(fake)=="old bytes","tampered cache");
            Require(!UpdateInstaller.WaitForPrevious(new[]{UpdateInstaller.Switch,"1","invalid"}),"unauthorised handoff");
            Console.WriteLine("Invalid cache rejected and simulated launch failure rolled back");
            var host=Path.Combine(root,"更新 测试.exe");
            File.Copy(Names.Executable,host);
            using(var parent=Process.Start(new ProcessStartInfo(host,"--copy-test"){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root})){
                Require(parent.WaitForExit(20000)&&parent.ExitCode==0,"parent handshake failed");
            }
            for(int i=0;i<160&&!File.Exists(Path.Combine(root,"done"));i++)Thread.Sleep(50);
            Require(File.Exists(Path.Combine(root,"done")),"new copy did not take over");
            Require(File.Exists(host),"lost destination");
            Require(Directory.GetFiles(Path.Combine(Store.Root,"Updates","Previous"),"*.bak").Length==1,"missing backup");
            Require(Directory.GetFiles(root,"*.bak").Length==0,"unexpected stale backup");
            Console.WriteLine("Two processes, unchanged Chinese path with space, prior process released, previous EXE archived");
        }
        [STAThread]public static int Main(string[] args)
        {
            try{
                if(args.Length>0){
                    string dir=Path.GetDirectoryName(Names.Executable);
                    if(Path.GetFileName(Names.Executable)!="更新 测试.exe"||!Path.GetFileName(dir).StartsWith("restart-"))return 3;
                    Store.Root=Path.Combine(dir,"Data");
                    if(args[0]==UpdateInstaller.Switch){
                        if(!UpdateInstaller.WaitForPrevious(args)||!Program.Has(args,"--paused"))return 4;
                        File.WriteAllText(Path.Combine(dir,"done"),"ok");return 0;
                    }
                    if(args[0]!="--copy-test")return 2;
                    Release update;Prepare(out update);
                    UpdateInstaller.Swap(update,Names.Executable,id=>UpdateInstaller.Launch(id,true));
                    return 0;
                }
                Test();Console.WriteLine("PASS");return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
