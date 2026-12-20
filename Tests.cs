using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
internal class Tests {
    static void Check(bool ok,string name) {
        if(!ok) throw new Exception(name);
        Console.WriteLine("OK "+name);
    }
    static void Reject(Action a,string name) {
        try {a();} catch(ArgumentException){ Check(true,name);return; } catch(InvalidDataException){Check(true,name);return;}
        throw new Exception(name);
    }
    [STAThread] public static void Main(string[] args) {
        Check(Settings.Version==args[0],"version");
        var root=Path.Combine(Path.GetTempPath(),"Yager Test "+Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(root,"savegames","101"));
        try {
            File.WriteAllText(Settings.Exe(root),"fixture");
            var files=Settings.Files(root,"101");
            string cfg="# Größe\r\nset CFG_GFX_RESX 800\r\nset CFG_GFX_RESY 600\r\nset CFG_GFX_VSYNC 0\r\nset CFG_GFX_DETAILMAP 1\r\nset CFG_GFX_SHADOWS 1\r\nset FOV 90\r\n";
            foreach(var f in files)File.WriteAllText(f,cfg,Settings.Latin);
            Reject(()=>Settings.Files(root,"../"),"profile validation");
            Reject(()=>Settings.Update(cfg,"1x1",false,true,true),"size validation");
            Reject(()=>Settings.Update(cfg+cfg,"800x600",false,true,true),"duplicate keys");
            File.WriteAllText(files[1],"bad");
            Reject(()=>Settings.Save(files,"2560x1440",true,false,false),"broken profile");
            Check(File.ReadAllText(files[0],Settings.Latin)==cfg,"preflight before writes");
            File.WriteAllText(files[1],cfg,Settings.Latin);
            Settings.Save(files,"2560x1440",true,false,false);
            Settings.Save(files,"2560x1440",true,false,false);
            foreach(var f in files) {
                var bak=Directory.GetFiles(Path.GetDirectoryName(f),"*.bak-*").Single();
                Check(File.ReadAllText(bak,Settings.Latin)==cfg,"backup and no-op");
                Check(File.ReadAllText(f,Settings.Latin)==cfg.Replace("800","2560").Replace("600","1440").Replace("VSYNC 0","VSYNC 1").Replace("SHADOWS 1","SHADOWS 0").Replace("DETAILMAP 1","DETAILMAP 0"),"only requested values");
            }
            Check(!Settings.Vulkan(root),"standard mode");
            foreach(string n in new[]{"d3d8.dll","d3d9.dll"})File.WriteAllText(Path.Combine(root,n),"fixture");
            var launch=Settings.Launch(root,"60",true);
            Check(launch.FileName==Settings.Exe(root) && launch.WorkingDirectory==root && !Settings.Vulkan(root) && !launch.EnvironmentVariables.ContainsKey("DXVK_CONFIG") && launch.EnvironmentVariables["__COMPAT_LAYER"]=="WINXPSP3","process settings");
            Check(!Settings.PreferPrepared(root,root,true),"unverified DLLs never trigger migration");
            Check(!Settings.PreferPrepared(root,root,false),"explicit path preserved");
            string real=Environment.GetEnvironmentVariable("YAGER_TEST_VULKAN");
            if(!String.IsNullOrEmpty(real)) {
                Check(Settings.PreferPrepared(@"C:\MagiPacks\Yager",real,true),"legacy preference migration");
                var vk=Settings.Launch(real,"60",true);
                Check(vk.EnvironmentVariables["DXVK_CONFIG"]=="d3d9.maxFrameRate = 60" && vk.EnvironmentVariables["DXVK_LOG_PATH"]==real,"verified DXVK settings");
            }
            using(var form=new Launcher()) Check(form.Controls.OfType<Button>().Count()==3,"launcher smoke test");
        } finally {Directory.Delete(root,true);}
    }
}
