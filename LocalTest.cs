using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Net;
using System.Text.RegularExpressions;

internal static class LocalTest {
    const string MenuHash="3C0A0B4475FCDCCFF64C91A53116091E287B94DC7119E87E3F9BDB478CFEBE0E";
    const string PMHash="364E5D98D4D134BD54DD25C22ED2CA2F4883F8BC3ED6502BEE0C151E3436D30C";
    const string PMName="PresentMon-2.3.1-x64.exe";
    static readonly Encoding Latin=Encoding.GetEncoding(28591);
    static readonly string[] Names={"A · 2K-HUD","B · 2K-HUD und Licht","C · Licht mit schwächerer Raketendämpfung"};
    static readonly string[] Mission=MissionPatch.Profiles().Single(p=>p[0]=="mission02_323.yrf");
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static void Require(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    static void Verify(string path,string hash){Require(MissionPatch.Hash(path)==hash,"Unbekannte Datei: "+Path.GetFileName(path));}
    static void Put(byte[] b,int at,int v){Buffer.BlockCopy(BitConverter.GetBytes(v),0,b,at,4);}
    static void Script(string file,string name,Func<string,string> change){
        byte[] b=File.ReadAllBytes(file);
        int root=BitConverter.ToInt32(b,13);
        Require(root>=20 && root<b.Length-8 && b.Length-root<=4194304,"Ungültiges Verzeichnis");
        string index=Latin.GetString(b,root,b.Length-root);
        int start=index.IndexOf(name,StringComparison.Ordinal);
        Require(start>=4 && start==index.LastIndexOf(name,StringComparison.Ordinal),"Skript fehlt oder ist mehrdeutig");
        int entry=root+start+name.Length;
        Require(BitConverter.ToUInt16(b,root+start-4)==1 && BitConverter.ToUInt16(b,root+start-2)==name.Length,"Ungültiger Skripteintrag");
        int len=BitConverter.ToInt32(b,entry),off=BitConverter.ToInt32(b,entry+4);
        Require(off>=20 && len>0 && len<=root-off,"Skript außerhalb des Archivs");
        byte[] next=Latin.GetBytes(change(Latin.GetString(b,off,len)));
        if(next.Length==len) Buffer.BlockCopy(next,0,b,off,len);
        else {
            Put(b,entry,next.Length);Put(b,entry+4,root);
            int old=b.Length;
            Array.Resize(ref b,checked(old+next.Length));
            Buffer.BlockCopy(b,root,b,root+next.Length,old-root);
            Buffer.BlockCopy(next,0,b,root,next.Length);
            Put(b,13,root+next.Length);
        }
        File.WriteAllBytes(file,b);
    }
    static string AutoStart(string src){
        string end="$MENUMGR2.setattractmode 1";
        int a=src.IndexOf("$VP.playcutscene \"opener\"",StringComparison.Ordinal);
        int b=src.IndexOf(end,StringComparison.Ordinal);
        Require(a>0 && b>a && b-a<120,"Unbekannte Menüstruktur");
        // Only the first menu initialization, only in the working copy.
        return src.Substring(0,a)+string.Join("\r\n",new[]{
            "$MENUMGR2.setroot \"root\"","$MENUMGR2.setattractmode 0",
            "set SELECTED_SP_MAP 2","set MISSION 2",
            "$RNDDEV.init $CFG_GFX_RESX $CFG_GFX_RESY 32","$FILEMGR.showprogress 1",
            "$INPUTMGR.changedevice $CFG_IPT_DEVICE","$NETMGR.setmultiplay n 0 0",
            "$GAMEMGR.setstartlevelname [getMissionFilename [getMissionInfo 2]]","$GAMEMGR.exitmenu"
        })+src.Substring(b+end.Length);
    }
    static string Rocket(string src){
        string before="setattenuation 1 0.001 0.0001";
        Require(src.Contains("setrange 575") && Regex.Matches(src,Regex.Escape(before)).Count==1,"Unbekanntes Raketenlicht");
        return src.Replace(before,"setattenuation 1 0.001 0.0000");
    }
    static void Preflight(string root){
        MissionPatch.ValidateRoot(root);
        Require(Settings.Vulkan(root),"DXVK 3.2.1 fehlt.");
        Verify(Path.Combine(root,"binkw32.dll"),"5CB85EF6128735D8EBB62A4B0160BA99C9C7E46EDE96384CF7930504FD735A84");
        Verify(Path.Combine(root,"Data","menu.yrf"),MenuHash);
        foreach(var p in MissionPatch.Profiles())Verify(Path.Combine(root,"Data",p[0]),p[2]);
    }
    static string Stats(string path,int pid){
        using(var reader=File.OpenText(path)){
            string first=reader.ReadLine();
            Require(first!=null,"Leere CSV");
            var header=first.Split(',').Select(s=>s.Trim().Trim('"')).ToList();
            int id=header.IndexOf("ProcessID"),sc=header.IndexOf("SwapChainAddress"),ms=header.IndexOf("MsBetweenPresents");
            Require(Math.Min(Math.Min(id,sc),ms)>=0,"Unerwartetes PresentMon-Format");
            var groups=new Dictionary<string,List<double>>();
            string line;
            while((line=reader.ReadLine())!=null){
                var row=line.Split(',').Select(s=>s.Trim().Trim('"')).ToArray();
                if(row.Length!=header.Count||row[id]!=pid.ToString(Inv))continue;
                double n;
                if(!double.TryParse(row[ms],NumberStyles.Float,Inv,out n)||!(n>0)||double.IsInfinity(n))continue;
                if(!groups.ContainsKey(row[sc]))groups.Add(row[sc],new List<double>());
                groups[row[sc]].Add(n);
            }
            var frames=groups.Values.OrderByDescending(g=>g.Count).FirstOrDefault();
            Require(frames!=null && frames.Count>=100 && frames.Sum()>=57000 && frames.Sum()<=63000,"Keine vollständige 60-s-Messung");
            frames.Sort();
            int count=frames.Count;
            return string.Format(Inv,"{0:F1} FPS · Median {1:F2} ms · P99 {2:F2} ms · {3} über 33,3 ms · {4} Intervalle",
                1000/frames.Average(),(frames[(count-1)/2]+frames[count/2])/2,frames[(int)Math.Ceiling(count*.99)-1],frames.Count(n=>n>33.3),count);
        }
    }
    sealed class Result {
        public string Name,Status="Ausstehend",Performance="Keine Messung";
        public string[] Images=new string[3];
    }
    static string Esc(string s){return WebUtility.HtmlEncode(s);}
    static void Report(string dir,List<Result> results,string status){
        var html=new StringBuilder("<!doctype html><html lang='de'><meta charset='utf-8'><meta name='viewport' content='width=device-width'><title>Yager Reforged · Lichttest</title><style>body{background:#101820;color:#eef6fa;font:16px/1.5 Segoe UI,sans-serif;margin:4%}h1,th,a{color:#65dfc8}table{width:100%;table-layout:fixed}td,th{vertical-align:top;padding:10px;background:#1e2d3b;overflow-wrap:anywhere}img{width:100%}small{color:#bfd1da}</style><h1>Yager Reforged · Lichttest</h1>");
        html.Append("<p>"+Esc(status)+"</p><p>Ziel: Mission 02 · 144 FPS Limit · 16× AF · 2K-HUD. Bildpaare auf gleiche Szene prüfen. Keine automatische Bewertung der Lichtwirkung.</p><table><tr>");
        foreach(var r in results)html.Append("<th>"+Esc(r.Name)+"</th>");
        html.Append("</tr><tr>");
        foreach(var r in results)html.Append("<td>"+Esc(r.Status)+"<br>"+Esc(r.Performance)+"</td>");
        html.Append("</tr>");
        for(int i=0;i<3;i++){
            html.Append("<tr>");
            foreach(var r in results){
                string f=r.Images[i];
                html.Append("<td>"+(f==null?"Keine Aufnahme":"<a href='"+f+"'><img src='"+f+"' alt='Bild "+(i+1)+"'>"+f+"</a>")+"</td>");
            }
            html.Append("</tr>");
        }
        html.Append("</table><p><small>Bilder vor dem Messfenster. PresentMon misst die Intervalle zwischen Präsentationen des gestarteten Prozesses auf der häufigsten Swapchain. Rohdaten liegen, soweit verfügbar, neben dem Bericht.</small></p></html>");
        File.WriteAllText(Path.Combine(dir,"Bericht.html"),html.ToString(),Encoding.UTF8);
    }
    static string Monitor(){
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,PMName);
        if(!File.Exists(path))return null;
        Verify(path,PMHash);
        return path;
    }
    static void Alive(Process game){
        if(game.HasExited)throw new IOException("Spiel vorzeitig beendet, Code "+game.ExitCode);
    }
    static void Wait(Process game,int ms){
        if(ms>0 && game.WaitForExit(ms))Alive(game);
    }
    static void Stop(Process child){
        if(child.HasExited)return;
        child.CloseMainWindow();
        if(!child.WaitForExit(8000)&&!child.HasExited){
            child.Kill();
            if(!child.WaitForExit(5000))throw new IOException("Testprozess noch aktiv.");
        }
    }
    static bool Scene(string text){
        var matches=Regex.Matches(text,@"Buffer size:\s+(\d+)x(\d+)");
        bool menu=false,large=false;
        foreach(Match m in matches){
            int w=int.Parse(m.Groups[1].Value),h=int.Parse(m.Groups[2].Value);
            if(w==800 && h==600){menu=true;large=false;}
            else if(menu && w>800 && h>600)large=true;
        }
        return large;
    }
    static string Log(string file){
        if(!File.Exists(file))return "";
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
        using(var reader=new StreamReader(stream))return reader.ReadToEnd();
    }
    static void Measure(string pm,Process game,string csv,Result result){
        if(pm==null){result.Performance="PresentMon fehlt";return;}
        Verify(pm,PMHash);
        var info=new ProcessStartInfo(pm,"--process_id "+game.Id+" --v1_metrics --timed 60 --terminate_after_timed --terminate_on_proc_exit --no_console_stats --session_name Yager"+Guid.NewGuid().ToString("N")+" --output_file \""+csv+"\""){
            WorkingDirectory=Path.GetDirectoryName(pm),UseShellExecute=false,CreateNoWindow=true};
        using(var tool=Process.Start(info)){
            try{
                if(!tool.WaitForExit(75000))throw new TimeoutException("PresentMon-Zeitlimit");
                Alive(game);
                Require(tool.ExitCode==0,"PresentMon-Fehler "+tool.ExitCode);
                result.Performance=Stats(csv,game.Id);
            }finally{if(!tool.HasExited)Stop(tool);}
        }
    }
    static void Run(string root,string dir,string prefix,Result result,string pm){
        string log=Path.Combine(root,"yager_sse_d3d9.log");
        Require(!File.Exists(log),"Vorhandenes Spielprotokoll in Testkopie");
        var opts=Settings.Launch(root,"144","16","Standard",false,true);
        using(var game=Process.Start(opts)){
            try{
                var clock=Stopwatch.StartNew();
                while(!Scene(Log(log))){
                    Wait(game,500);
                    if(clock.Elapsed.TotalSeconds>90)throw new TimeoutException("Kein Wechsel vom Menü zur Spielauflösung.");
                }
                clock.Restart();
                var notes=new List<string>();
                foreach(int second in new[]{10,20,30}){
                    Wait(game,second*1000-(int)clock.ElapsedMilliseconds);
                    int i=second/10-1;
                    string file=prefix+"-"+second+"s.png";
                    try{
                        FrameCapture.Save(game,Path.Combine(dir,file));
                        result.Images[i]=file;
                    }catch(Exception e){notes.Add("Bild "+second+" s: "+e.Message);}
                    Report(dir,current,"Aufnahme "+prefix);
                }
                Wait(game,2000);
                if(!Scene(Log(log)))throw new IOException("Zurück im Menü vor der Messung.");
                try{Measure(pm,game,Path.Combine(dir,prefix+".csv"),result);}
                catch(Exception e){notes.Add(e.Message);}
                Alive(game);
                if(!Scene(Log(log))){result.Performance="Ungültig";notes.Add("Menüwechsel während der Messung");}
                result.Status=notes.Count>0?string.Join(" · ",notes):"Lauf beendet. Szene visuell prüfen.";
            }finally{
                Stop(game);
                if(File.Exists(log))File.Copy(log,Path.Combine(dir,prefix+"-DXVK.log"));
            }
        }
    }
    static readonly List<Result> current=new List<Result>();
    static void Change(string path,int variant){
        Verify(path,Mission[2]);
        if(variant>0){
            Lighting.Apply(path);
            Verify(path,Mission[4]);
            if(variant==2)Script(path,"player_rocket.ysc",Rocket);
        }
    }
    static void SelfTest(string dir){
        Require(!Scene("Buffer size: 2560x1440") && Scene("Buffer size: 800x600\nBuffer size: 2560x1440") && !Scene("Buffer size: 800x600\nBuffer size: 2560x1440\nBuffer size: 800x600"),"Phasen");
        string path=Path.Combine(dir,"sample.csv");
        using(var writer=new StreamWriter(path)){
            writer.WriteLine("ProcessID,SwapChainAddress,MsBetweenPresents");
            writer.WriteLine("11,0,40000");writer.WriteLine("10,1,40000");
            for(int i=0;i<6000;i++)writer.WriteLine("10,0,10");
        }
        Require(Stats(path,10).StartsWith("100.0 FPS · Median 10.00 ms · P99 10.00 ms"),"FPS");
        bool reject=false;
        try{Stats(path,11);}catch(InvalidDataException){reject=true;}
        Require(reject,"Kurzmessung");
        string png=Path.Combine(dir,"fixture.png");
        reject=false;
        try{FrameCapture.Write(png,2,2,new byte[16]);}catch(InvalidDataException){reject=true;}
        Require(reject && !File.Exists(png),"Schwarzbild");
        FrameCapture.Write(png,2,2,new byte[]{255,255,255,0,0,0,0,0,0,0,0,0,0,0,0,0});
        Require(File.Exists(png),"PNG");
        Report(dir,new List<Result>{new Result{Name="<test>",Status="Testdaten"}}, "Selbsttest");
        Require(File.ReadAllText(Path.Combine(dir,"Bericht.html")).Contains("&lt;test&gt;"),"HTML");
        Console.WriteLine("OK Phasen, FPS, PID/Swapchain, Dauer, Schwarzbild, PNG und HTML");
    }
    static void Inspect(string source,string scratch){
        Preflight(source);
        string menu=Path.Combine(scratch,"menu.yrf");
        File.Copy(Path.Combine(source,"Data","menu.yrf"),menu);
        Script(menu,"menu.ysc",AutoStart);
        Script(menu,"menu.ysc",s=>{
            Require(s.Contains("$GAMEMGR.setstartlevelname [getMissionFilename [getMissionInfo 2]]")&&!s.Contains("$VP.playcutscene \"opener\""),"Autostart");
            return s;
        });
        string level=Path.Combine(scratch,Mission[0]);
        for(int i=0;i<3;i++){
            File.Copy(Path.Combine(source,"Data",Mission[0]),level,true);
            Change(level,i);
            if(i==2){
                Script(level,"player_rocket.ysc",s=>s.Replace("setattenuation 1 0.001 0.0000","setattenuation 1 0.001 0.0001"));
                Verify(level,Mission[4]);
            }
        }
        Console.WriteLine("OK Menüstruktur, 22 HUD-Archive und Varianten A/B/C für Mission 02");
    }
    [MTAThread]
    static int Main(string[] args){
        string id=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
        string scratch=Path.Combine(Path.GetTempPath(),"YR-LocalTest-"+id);
        string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YagerReforged","Tests",id);
        bool testing=args.Length>0 && args[0]=="--self-test";
        bool inspect=args.Length>0 && args[0]=="--check";
        bool created=false;
        try{
            Require(!Directory.Exists(scratch),"Testverzeichnis belegt");
            Directory.CreateDirectory(scratch);created=true;
            if(testing){SelfTest(scratch);return 0;}
            int offset=inspect?1:0;
            string source=Path.GetFullPath(args.Length>offset?args[offset]:@"C:\MagiPacks\Yager HUD 2K");
            if(inspect){Inspect(source,scratch);return 0;}
            Directory.CreateDirectory(dir);
            Console.WriteLine("Lokaler Bericht: "+dir);
            for(int i=0;i<3;i++)current.Add(new Result{Name=Names[i]});
            Report(dir,current,"Vorprüfung");
            var pm=Monitor();
            Preflight(source);
            Require(!scratch.StartsWith(source.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase),"Quelle enthält Arbeitsordner");
            Console.WriteLine("Arbeitskopie erstellen …");
            string root=Path.Combine(scratch,"Spiel");
            VulkanSetup.Install(source,root,"",s=>{});
            Preflight(root);
            Script(Path.Combine(root,"Data","menu.yrf"),"menu.ysc",AutoStart);
            string config=Path.Combine(root,"config.ysc");
            string saves=Path.Combine(root,"savegames");
            var originals=new Dictionary<string,byte[]>();
            originals.Add(config,File.ReadAllBytes(config));
            if(Directory.Exists(saves))foreach(var path in Directory.GetFiles(saves,"*",SearchOption.AllDirectories))originals.Add(path,File.ReadAllBytes(path));
            for(int i=0;i<3;i++){
                string prefix="ABC"[i].ToString();
                Result result=current[i];
                Console.WriteLine(result.Name);
                Report(dir,current,"Test "+prefix);
                try{
                    if(i>0){
                        if(Directory.Exists(saves))Directory.Move(saves,Path.Combine(scratch,"Save-"+i));
                        foreach(var kv in originals){Directory.CreateDirectory(Path.GetDirectoryName(kv.Key));File.WriteAllBytes(kv.Key,kv.Value);}
                        string log=Path.Combine(root,"yager_sse_d3d9.log");
                        if(File.Exists(log))File.Move(log,Path.Combine(scratch,"Log-"+i));
                    }
                    MissionPatch.ValidateRoot(root);
                    Require(Settings.Vulkan(root),"DXVK geändert");
                    string level=Path.Combine(root,"Data",Mission[0]);
                    File.Copy(Path.Combine(source,"Data",Mission[0]),level,true);
                    Change(level,i);
                    Run(root,dir,prefix,result,pm);
                }catch(Exception e){result.Status=e.Message;throw;}
                Report(dir,current,"Variante "+prefix+" beendet");
            }
            bool full=current.All(r=>r.Images.All(x=>x!=null)&&r.Performance.Contains(" FPS")&&r.Status.StartsWith("Lauf beendet"));
            Report(dir,current,full?"Aufzeichnungen vollständig · Sichtprüfung erforderlich":"Unvollständig · Hinweise pro Variante beachten");
            return full?0:2;
        }catch(Exception ex){
            Console.Error.WriteLine(ex.Message);
            if(!testing&&!inspect&&Directory.Exists(dir))Report(dir,current,"Abbruch · "+ex.Message);
            return 1;
        }finally{
            if(created)try{Directory.Delete(scratch,true);}catch(Exception e){Console.Error.WriteLine("Arbeitskopie bleibt erhalten: "+e.Message);}
            if(!testing&&!inspect)Console.WriteLine("Bericht: "+Path.Combine(dir,"Bericht.html"));
        }
    }
}
