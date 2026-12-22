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
        if(args[0]=="--window-fixture"){
            string signal=args[1];
            using(var window=new Form{Text="Yager process test",ShowInTaskbar=false,Opacity=0,StartPosition=FormStartPosition.Manual,Left=-3000}){
                window.Show();
                var clock=System.Diagnostics.Stopwatch.StartNew();
                while(clock.ElapsedMilliseconds<15000 && !File.Exists(signal)) {
                    Application.DoEvents();System.Threading.Thread.Sleep(20);
                }
                window.Close();
                if(args[2]=="hang")System.Threading.Thread.Sleep(15000);
            }
            return;
        }
        Check(Settings.Version==args[0],"version");
        var history=new GameSession.WindowHistory();
        Check(!history.Ready(false,0,60000) && !history.Ready(false,90000,GameSession.GraceMs),"no cleanup during startup");
        history.Ready(true,90001,GameSession.GraceMs);
        Check(!history.Ready(false,91000,GameSession.GraceMs) && !history.Ready(false,150999,GameSession.GraceMs),"window grace period");
        Check(!history.Ready(true,151000,GameSession.GraceMs) && !history.Ready(false,152000,GameSession.GraceMs) &&
            history.Ready(false,212000,GameSession.GraceMs),"window return resets grace period");
        var root=Path.Combine(Path.GetTempPath(),"Yager Test "+Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(root,"savegames","101"));
        try {
            string signal=Path.Combine(root,"close");
            Func<string,System.Diagnostics.ProcessStartInfo> fixture=mode=>new System.Diagnostics.ProcessStartInfo(
                Application.ExecutablePath,"--window-fixture \""+signal+"\" "+mode){UseShellExecute=false,CreateNoWindow=true};
            using(var normal=new GameSession(fixture("normal")))
            using(var stuck=new GameSession(fixture("hang"))){
                if(System.Threading.SpinWait.SpinUntil(()=>{stuck.Orphaned(200);return stuck.SawWindow;},5000)){
                    File.WriteAllText(signal,"");
                    Check(System.Threading.SpinWait.SpinUntil(()=>normal.Exited,5000) && !normal.StopIfOrphaned(0),"normal process exit");
                    using(var unrelated=System.Diagnostics.Process.Start(fixture("hang"))){
                        try {
                            Check(System.Threading.SpinWait.SpinUntil(()=>stuck.Orphaned(200),5000) && stuck.StopIfOrphaned(200) &&
                                System.Threading.SpinWait.SpinUntil(()=>stuck.Exited,3000) && !unrelated.HasExited,"only tracked orphan stopped");
                        } finally {if(!unrelated.HasExited)unrelated.Kill();unrelated.WaitForExit(3000);}
                    }
                } else throw new Exception("Test window not detected");
            }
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
            var launch=Settings.Launch(root,"60");
            Check(launch.FileName==Settings.Exe(root) && launch.WorkingDirectory==root && !Settings.Vulkan(root) && !launch.EnvironmentVariables.ContainsKey("DXVK_CONFIG") && launch.EnvironmentVariables["__COMPAT_LAYER"]=="WINXPSP3","process settings");
            Check(!Settings.PreferPrepared(root,root,true),"unverified DLLs never trigger migration");
            Check(!Settings.PreferPrepared(root,root,false),"explicit path preserved");
            var dds=new byte[128+512*256*4];
            Reject(()=>Hud.Upscale2K(dds),"reject invalid HUD format");
            Buffer.BlockCopy(System.Text.Encoding.ASCII.GetBytes("DDS "),0,dds,0,4);
            dds[13]=1;dds[17]=2;dds[88]=32;
            for(int j=128;j<dds.Length/2;j+=4){dds[j+2]=230;dds[j+3]=255;}
            var scaled=Hud.Upscale2K(dds);
            Check(scaled.Length==128+2048*1024*4 && BitConverter.ToInt32(scaled,12)==1024 &&
                BitConverter.ToInt32(scaled,16)==2048 && BitConverter.ToInt32(scaled,20)==scaled.Length-128 &&
                scaled[130]==230 && scaled[131]==255 && scaled.Last()==0 && dds[17]==2,"HUD 2K dimensions and alpha");
            int row=128+511*8192+128;
            var edge=Enumerable.Range(-3,8).Select(i=>(int)scaled[row+i*8192+3]).ToArray();
            Check(edge[0]==255 && edge[7]==0 && edge.SequenceEqual(edge.OrderByDescending(x=>x)) &&
                edge[3]-edge[4]>=60 && Math.Abs(edge[3]+edge[4]-255)<=4,"HUD edge contrast and alignment");
            string real=Environment.GetEnvironmentVariable("YAGER_TEST_VULKAN");
            if(!String.IsNullOrEmpty(real)) {
                Check(Settings.PreferPrepared(@"C:\MagiPacks\Yager",real,true),"legacy preference migration");
                var vk=Settings.Launch(real,"60");
                Check(vk.EnvironmentVariables["DXVK_HUD"]=="0","FPS display defaults off");
                var overlay=Settings.Launch(real,"Aus",showFps:true);
                Check(overlay.EnvironmentVariables["DXVK_HUD"]=="fps" && !overlay.EnvironmentVariables.ContainsKey("DXVK_CONFIG"),"FPS independent of cap");
                var capped=Settings.Launch(real,"60",showFps:true);
                Check(capped.EnvironmentVariables["DXVK_HUD"]=="fps" && capped.EnvironmentVariables["DXVK_CONFIG"]=="d3d9.maxFrameRate = 60","FPS with cap");
                Check(vk.EnvironmentVariables["__COMPAT_LAYER"]=="WINXPSP3","automatic XP SP3 with Vulkan");
                Check(vk.EnvironmentVariables["DXVK_CONFIG"]=="d3d9.maxFrameRate = 60" && vk.EnvironmentVariables["DXVK_LOG_PATH"]==real,"verified DXVK settings");
            }
            Check(VulkanSetup.Options("Aus","Standard","Standard",false)=="","default settings");
            Check(VulkanSetup.Options("60","8","-0.25",true)=="d3d9.maxFrameRate = 60; d3d9.samplerAnisotropy = 8; d3d9.samplerLodBias = -0.25; d3d9.forceSampleRateShading = True","combined DXVK configuration");
            Check(VulkanSetup.Options("Aus","16","Clamp",false).Contains("clampNegativeLodBias"),"clamp");
            Reject(()=>VulkanSetup.Options("Aus","32","Standard",false),"invalid AF");
            Reject(()=>VulkanSetup.Options("Aus","4","1",false),"invalid bias");
            var prefs=Path.Combine(root,"prefs.txt");
            Settings.Remember(prefs,new[]{"old"});
            Settings.Remember(prefs,new[]{"new","101"});
            Check(File.ReadAllLines(prefs)[1]=="101" && File.ReadAllLines(prefs+".previous")[0]=="old","atomic preference update");
            var source=Path.Combine(root,"fixture");
            foreach(string name in new[]{"Data/menu.yrf","Music/music.xwb","Movies/intro.bik","binkw32.dll","config.ysc","yager_sse.exe","savegames/101/101.ysc","savegames/101/101.sav","bad.exe"}) {
                var file=Path.Combine(source,name);Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,"test");
            }
            var output=Path.Combine(root,"Yager Reforged");
            var bad=Path.Combine(root,"bad.tar.gz");File.WriteAllText(bad,"wrong");
            Reject(()=>VulkanSetup.Install(source,output,bad,s=>{}),"archive corruption");
            Check(!Directory.Exists(output)&&!Directory.GetDirectories(root,"*.partial-*").Any(),"clean rollback");
            try {VulkanSetup.Install(source,root,bad,s=>{});throw new Exception("overwrite");}catch(IOException){Check(true,"existing target preserved");}
            string archive=Environment.GetEnvironmentVariable("YAGER_TEST_ARCHIVE");
            if(!String.IsNullOrEmpty(archive)){
                VulkanSetup.Install(source,output,archive,s=>{});
                Check(Settings.Vulkan(output)&&File.Exists(Path.Combine(output,"savegames/101/101.sav"))&&!File.Exists(Path.Combine(output,"bad.exe")),"verified extraction and save transfer");
                string invalidHud=Path.Combine(root,"Invalid HUD");
                Reject(()=>VulkanSetup.Install(output,invalidHud,bad,s=>{},true),"reject incomplete missions");
                Check(!Directory.Exists(invalidHud) && !Directory.GetDirectories(root,"Invalid HUD.partial-*").Any(),"HUD rollback");
                string copy=Path.Combine(root,"Second copy");
                VulkanSetup.Install(output,copy,bad,s=>{});
                Check(Settings.Vulkan(copy)&&File.Exists(Path.Combine(output,"config.ysc")),"offline transfer keeps source");
            }
            int lights=0;
            string sampleScript="with /gfx/scene/globalsun\r\nsettype directional\r\nsetdiffuse 0.500000 0.250000 1.000000\r\n$RNDDEV.setambient 0x141414\r\nsettype point; setdiffuse 1 1 1; setrange 500; setattenuation 1 0 0";
            string edited=Lighting.Edit(sampleScript,true,ref lights);
            Check(lights==1 && edited.Length==sampleScript.Length && edited.Contains("0.520000 0.260000 1.000000") &&
                edited.Contains("0x151515") && edited.Contains("setrange 575; setattenuation 1 0 0"),"lighting fixed width and clamp");
            Check(Lighting.Edit("settype point\nsetdiffuse 1 0.5 0.2\nsetrange [expr $relativesize * 500]",false,ref lights).EndsWith("* 575]"),"relative range retained");
            Reject(()=>Lighting.Edit("unknown",true,ref lights),"unknown lighting rejected");
            Check(MissionPatch.Profiles().Length==22,"mission fingerprint list");
            using(var tool=new Maintenance())Check(tool.Controls.OfType<Button>().Count()==4,"maintenance UI");
            using(var form=new Launcher()) {
                var home=form.Controls["Home"];
                var graphics=form.Controls["Graphics"];
                Check(home.Controls.OfType<Button>().Any(b=>b.Text.StartsWith("Grafikeinstellungen")) &&
                    home.Controls.OfType<ComboBox>().Count()==2 && !home.Controls.OfType<CheckBox>().Any(),"compact home");
                Check(!graphics.Controls.OfType<Button>().Any(b=>b.Text.StartsWith("HUD 2")) &&
                    !home.Controls.OfType<Button>().Any(b=>b.Text.Contains("einrichten")),"launcher only starts and configures");
                var toggles=graphics.Controls.OfType<CheckBox>().ToArray();
                var lists=graphics.Controls.OfType<ComboBox>().ToArray();
                Check(toggles.Length==5 && lists.Length==3 && !toggles.Any(c=>c.Text.Contains("XP SP3")),"graphics controls");
                form.OpenGraphics();
                var fpsToggle=toggles.Single(c=>c.Text=="FPS im Spiel anzeigen");
                bool wasVisible=fpsToggle.Checked;
                fpsToggle.Checked=!wasVisible;
                bool before=toggles[0].Checked;
                int fps=lists[0].SelectedIndex;
                toggles[0].Checked=!before;lists[0].SelectedIndex=(fps+1)%lists[0].Items.Count;
                form.CloseGraphics(false);
                Check(fpsToggle.Checked==wasVisible,"cancel FPS toggle");
                Check(toggles[0].Checked==before && lists[0].SelectedIndex==fps,"cancel graphics");
                form.OpenGraphics();toggles[0].Checked=!before;form.CloseGraphics(true);
                form.OpenGraphics();
                Check(toggles[0].Checked!=before,"accept graphics");
                form.CloseGraphics(false);
            }
        } finally {Directory.Delete(root,true);}
    }
}

