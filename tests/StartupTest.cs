using System;
using System.IO;
using System.Threading;
using System.Reflection;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace Glow
{
    // The login switch is exercised against a volatile, isolated test hive. 
    // No value is registered under the real user's Run key by this test.
    internal static class StartupTest
    {
        [DllImport("advapi32.dll")]
        static extern int RegOverridePredefKey(IntPtr key,IntPtr newKey);
        [STAThread] public static int Main(string[] args)
        {
            var hkcu=new IntPtr(unchecked((int)0x80000001));
            string name=@"Software\WeiguangTest-"+Guid.NewGuid().ToString("N");
            string before;
            using(var key=Registry.CurrentUser.OpenSubKey(Store.RunKey))
                before=key?.GetValue(Store.RunValue) as string;
            int result=0;
            try {
                using(var k=Registry.CurrentUser.CreateSubKey(name,RegistryKeyPermissionCheck.ReadWriteSubTree,RegistryOptions.Volatile)){
                    using(var seed=k.CreateSubKey(Store.RunKey,RegistryKeyPermissionCheck.ReadWriteSubTree,RegistryOptions.Volatile)){}
                    if(RegOverridePredefKey(hkcu,k.Handle.DangerousGetHandle())!=0)
                        throw new Exception("Startup test redirection unavailable");
                    try {
                        string checkName="Test-"+Guid.NewGuid().ToString("N");
                        k.SetValue(checkName,"isolated");
                        if((string)Registry.CurrentUser.GetValue(checkName)!="isolated")throw new Exception("Test hive not active");
                        if(Store.AutoStart)throw new Exception("Default on");
                        Store.AutoStart=true;
                        if(!Store.AutoStart) throw new Exception("Toggle did not persist");
                        using(var run=k.OpenSubKey(Store.RunKey)){
                            var val=(string)run.GetValue(Store.RunValue);
                            if(val!="\""+Names.Executable+"\" --tray")throw new Exception("Wrong command");
                            Console.WriteLine("Isolated Run command: "+val);
                        }
                        Store.AutoStart=false;
                        if(Store.AutoStart)throw new Exception("Cannot disable");
                        using(var run=k.OpenSubKey(Store.RunKey)){
                            if(run.GetValue(Store.RunValue)!=null)throw new Exception("Value not removed");
                        }
                        Console.WriteLine("Login switch enabled + disabled");
                    }finally{RegOverridePredefKey(hkcu,IntPtr.Zero);}
                }
            }catch(Exception ex){
                Console.Error.WriteLine(ex);result=1;
            }finally{
                RegOverridePredefKey(hkcu,IntPtr.Zero);
                using(var k=Registry.CurrentUser.OpenSubKey(name,true)){
                    if(k!=null)k.DeleteSubKeyTree("Software",false);
                }
                Registry.CurrentUser.DeleteSubKey(name,false);
                using(var key=Registry.CurrentUser.OpenSubKey(Store.RunKey)){
                    if(before!=(string)key?.GetValue(Store.RunValue))result=1;
                    else Console.WriteLine("Actual startup preference unchanged.");
                }
            }
            return result;
        }
    }
}

