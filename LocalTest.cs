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
    static readonly string[] Names={"A · 2K-HUD","B · 2K-HUD und Licht","C · Licht mit schwächerer Raketendämpfung","D · Original-HUD ohne Lichtpatch"};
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
            // Reuse Yager's normal profile, input and single-player setup.
            "global PROFILECHOOSER PROFILE_INFOS SELECTED_PROFILE SELECTED_SP_MAP MISSION",
            "if {[llength $PROFILE_INFOS] > 0} {",
            "    if {![info exists SELECTED_PROFILE]} {set SELECTED_PROFILE 0}",
            "    if {$SELECTED_PROFILE < 0 || $SELECTED_PROFILE >= [llength $PROFILE_INFOS]} {set SELECTED_PROFILE 0}",
            "    $PROFILECHOOSER.event \"loadProfile\"",
            "}",
            "set SELECTED_SP_MAP 2",
            "set MISSION [getMissionIndex [getMissionInfo $SELECTED_SP_MAP]]",
            "$MENUMGR2/root/btnback/play_btn.event \"onlmouserelease\""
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
            var header=first.ToLowerInvariant().Split(',').Select(s=>s.Trim().Trim('"')).ToList();
            int id=header.IndexOf("processid"),sc=header.IndexOf("swapchainaddress"),ms=header.IndexOf("msbetweenpresents");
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
    static readonly int[] TextShots={10,12,14,16,18,20,22,25,28,30};
    sealed class Result {
        public string Name,Status="Ausstehend",Performance="Keine Messung";
        public string[] Images=new string[3];
    }
    static string Esc(string s){return WebUtility.HtmlEncode(s);}
    static void Report(string dir,List<Result> results,string status,string output="Bericht.html"){
        var html=new StringBuilder("<!doctype html><html lang='de'><meta charset='utf-8'><meta name='viewport' content='width=device-width'><title>Yager Reforged · Lichttest</title><style>body{background:#101820;color:#eef6fa;font:16px/1.5 Segoe UI,sans-serif;margin:4%}h1,th,a{color:#65dfc8}table{width:100%;table-layout:fixed}td,th{vertical-align:top;padding:10px;background:#1e2d3b;overflow-wrap:anywhere}img{width:100%}small{color:#bfd1da}</style><h1>Yager Reforged · Lichttest</h1>");
        if(results.Count==1 && results[0].Name==Names[1])
            html.Append("<p>"+Esc(status)+"</p><p>Mission 02 · Nur B · 2K-HUD und Lichtprofil · Kompass mit türkiser Nordmarkierung</p><table><tr>");
        else html.Append("<p>"+Esc(status)+"</p><p>Ziel: Mission 02 · 144 FPS Limit · 16× AF. A/B/C verwenden das 2K-HUD. Wenn D verfügbar ist, die Bildmitte von A und D bei gleicher Szene auf das Fadenkreuz prüfen. Der Ausschnitt zeigt 20 % der Bildbreite. Keine automatische Bewertung der Lichtwirkung.</p><table><tr>");
        foreach(var r in results)html.Append("<th>"+Esc(r.Name)+"</th>");
        html.Append("</tr><tr>");
        foreach(var r in results)html.Append("<td>"+Esc(r.Status)+"<br>"+Esc(r.Performance)+"</td>");
        html.Append("</tr>");
        html.Append("<tr>");
        foreach(var r in results){
            html.Append("<td><small>Missionstext / Aufnahmen in Sekunden</small><br>");
            int variant=Array.IndexOf(Names,r.Name);
            if(variant>=0)foreach(int second in TextShots){
                string file="ABCD"[variant]+"-"+second+"s.png";
                if(File.Exists(Path.Combine(dir,file)))html.Append("<a href='"+file+"'>"+second+"</a> ");
            }
            html.Append("</td>");
        }
        html.Append("</tr>");
        for(int i=0;i<3;i++){
            html.Append("<tr>");
            foreach(var r in results){
                string f=r.Images[i];
                html.Append("<td>"+(f==null?"Keine Aufnahme":"<a href='"+f+"'><img src='"+f+"' alt='Bild "+(i+1)+"'>"+f+"</a>")+"</td>");
            }
            html.Append("</tr><tr>");
            foreach(var r in results){
                string f=r.Images[i];
                html.Append("<td>"+(f==null?"–":"<small>Bildmitte · 5×</small><div style='overflow:hidden'><img style='display:block;transform:scale(5)' src='"+f+"' alt='Bildmitte'></div>")+"</td>");
            }
            html.Append("</tr>");
        }
        html.Append("</table><p><small>Bilder vor dem Messfenster. PresentMon misst die Intervalle zwischen Präsentationen des gestarteten Prozesses auf der häufigsten Swapchain. Rohdaten liegen, soweit verfügbar, neben dem Bericht.</small></p></html>");
        File.WriteAllText(Path.Combine(dir,output),html.ToString(),Encoding.UTF8);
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
    // Direct mission starts can retain the native swapchain throughout.
    // The buffer identifies a capture candidate, not proof of mission content.
    static bool Scene(string text){
        bool large=false;
        foreach(Match m in Regex.Matches(text,@"Buffer size:\s+(\d+)x(\d+)")){
            int w=int.Parse(m.Groups[1].Value),h=int.Parse(m.Groups[2].Value);
            if(w<640 || h<480)continue; // e.g. 160x28 auxiliary surface
            large=w>800 && h>600;
        }
        return large && !text.Contains("Restoring display mode:");
    }
    static bool Ready(string text,long stableMs){
        if(!Scene(text))return false;
        return stableMs >= (text.Contains("800x600")?2000:10000);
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
                long firstNative=-1;
                while(true){
                    Alive(game);
                    string data=Log(log);
                    if(!Scene(data))firstNative=-1;
                    else if(firstNative<0)firstNative=clock.ElapsedMilliseconds;
                    if(firstNative>=0 && Ready(data,clock.ElapsedMilliseconds-firstNative))break;
                    if(clock.Elapsed.TotalSeconds>90)throw new TimeoutException("Kein stabiler Spielbildpuffer oberhalb von 800 × 600.");
                    Wait(game,500);
                }
                Console.WriteLine(prefix+" · Bildpuffer aktiv, Aufnahmen nach 10/20/30 Sekunden.");
                clock.Restart();
                var notes=new List<string>();
                if(prefix=="A"||prefix=="D")Console.WriteLine("Zusatzbilder für Missionstext.");
                foreach(int second in TextShots){
                    bool main=second%10==0;
                    if(!main && prefix!="A" && prefix!="D")continue;
                    Wait(game,second*1000-(int)clock.ElapsedMilliseconds);
                    int i=second/10-1;
                    string file=prefix+"-"+second+"s.png";
                    try{
                        FrameCapture.Save(game,Path.Combine(dir,file));
                        if(main)result.Images[i]=file;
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
    static string OriginalMission(string source){
        var parent=Directory.GetParent(source.TrimEnd(Path.DirectorySeparatorChar));
        if(parent==null)return null;
        string original=Path.Combine(parent.FullName,"Yager","Data",Mission[0]);
        return File.Exists(original) && MissionPatch.Hash(original)==Mission[1]?original:null;
    }
    // The verified 2K mission retains the original DDS before the appended HUD.
    // Sample at pixel centres. Clamp each colour to its local range to
    // avoid bright halos and never sample outside this 128 x 128 tile.
    static double Cubic(double a,double b,double c,double d,double t){
        return b+0.5*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
    }
    static int Tile(int i){return Math.Max(0,Math.Min(127,i));}
    // Signed edge distance in original texels. One output pixel of coverage.
    static double Ink(double edge){
        return Math.Max(0,Math.Min(1,0.5-4*edge));
    }
    static byte Sight(double x,double y,byte soft){
        // Only the two red masks of the verified Sagittarius atlas.
        // Preserve a faint part of the original glow under the crisp stroke.
        if(x<30 && y>=12 && y<32){
            double radius=Math.Sqrt((x-32)*(x-32)+(y-32)*(y-32));
            double arm=Math.Max(Math.Abs(y-26.7)-0.58,Math.Max(1.5-x,x-16.35));
            double arc=Math.Max(Math.Abs(radius-17.05)-0.58,Math.Max(x-25.45,y-26.95));
            return (byte)Math.Round(0.18*soft+152*Ink(Math.Min(arm,arc)));
        }
        if(x>=48 && x<61 && y>=2 && y<29){
            double radius=Math.Sqrt((x-62)*(x-62)+(y-15)*(y-15));
            double arc=Math.Max(Math.Abs(radius-11)-0.40,x-58.45);
            return (byte)Math.Round(0.14*soft+137*Ink(arc));
        }
        return soft;
    }
    static byte Smooth(byte[] data,int origin,int x,int y,int channel,double[] rows){
        double u=(x+0.5)/4-0.5,v=(y+0.5)/4-0.5;
        int i=(int)Math.Floor(u),j=(int)Math.Floor(v);
        int low=255,high=0;
        for(int k=0;k<4;k++){
            int p=origin+Tile(j+k-1)*2048+channel;
            int b=data[p+4*Tile(i)],c=data[p+4*Tile(i+1)];
            if(k==1||k==2){
                low=Math.Min(low,Math.Min(b,c));
                high=Math.Max(high,Math.Max(b,c));
            }
            rows[k]=Cubic(data[p+4*Tile(i-1)],b,c,data[p+4*Tile(i+2)],u-i);
        }
        double value=Cubic(rows[0],rows[1],rows[2],rows[3],v-j);
        byte soft=(byte)Math.Max(low,Math.Min(high,(int)Math.Round(value)));
        return channel==2?Sight(u,v,soft):soft;
    }
    // The reticle uses RGB with zero alpha. Preserve all three colour planes
    // without premultiplication. Only modify the staged Mission 02 archive.
    static void Reticle(string path,bool undo){
        const int size=128+512*256*4;
        const string digest="2466ABE4CA8B63A8AFB47E790DC3DBFA66D04319A2F68D95CF9AB878B45421D7";
        const string name="otx_display_sagittarius_hud.dds";
        var data=File.ReadAllBytes(path);
        int root=BitConverter.ToInt32(data,13);
        string index=Latin.GetString(data,root,data.Length-root);
        int pos=index.IndexOf(name,StringComparison.Ordinal);
        Require(pos>=4 && pos==index.LastIndexOf(name,StringComparison.Ordinal),"HUD-Eintrag fehlt");
        int entry=root+pos+name.Length, dst=BitConverter.ToInt32(data,entry+4);
        Require(BitConverter.ToInt32(data,entry)==128+2048*1024*4 && dst>=size && dst+128+2048*1024*4<=root,"HUD-Größe");
        int src=-1;
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            for(int i=20;i<=dst-size;i++){
                if(data[i]!=68 || data[i+1]!=68 || data[i+2]!=83 || data[i+3]!=32 ||
                    BitConverter.ToInt32(data,i+16)!=512 || BitConverter.ToInt32(data,i+12)!=256)continue;
                if(BitConverter.ToString(sha.ComputeHash(data,i,size)).Replace("-","")==digest){src=i;break;}
            }
        }
        Require(src>=0,"Originaltextur fehlt");
        var original=new byte[size];
        Buffer.BlockCopy(data,src,original,0,size);
        var legacy=Hud.Upscale2K(original);
        var revised=(byte[])legacy.Clone();
        HudContours.Draw(revised);
        var expected=undo?revised:legacy;
        var target=undo?legacy:revised;
        for(int p=128;p<legacy.Length;p++){
            if(legacy[p]==revised[p])continue;
            Require(data[dst+p]==expected[p],"HUD-Ausgangsdaten weichen ab");
            data[dst+p]=target[p];
        }
        int coloured=0,intermediate=0;
        var rows=new double[4];
        int origin=src+128+4*(128*512+384);
        for(int y=512;y<1024;y++)for(int x=1536;x<2048;x++){
            int p=src+128+4*((y/4)*512+x/4), q=dst+128+4*(y*2048+x);
            Require(data[p+3]==0 && data[q+3]==0,"Unerwartete Deckkraft");
            if((data[p]|data[p+1]|data[p+2])!=0)coloured++;
            for(int c=0;c<3;c++){
                byte value=Smooth(data,origin,x-1536,y-512,c,rows);
                if(value!=data[p+c] && value>0 && value<255)intermediate++;
                Require(data[q+c]==(undo?value:0),"Unerwartete Farbe im Zielbereich");
                data[q+c]=undo?(byte)0:value;
            }
        }
        Require(coloured==2897*16,"Unvollständiges Fadenkreuz");
        Require(intermediate>0,"Keine geglätteten Kanten");
        File.WriteAllBytes(path,data);
    }
    static void Change(string path,int variant){
        if(variant==3){Verify(path,Mission[1]);return;}
        Verify(path,Mission[2]);
        if(variant>0){
            Lighting.Apply(path);
            Verify(path,Mission[4]);
            if(variant==2)Script(path,"player_rocket.ysc",Rocket);
        }
        Reticle(path,false);
    }
    static void SelfTest(string dir){
        HudContours.Check();
        const string native="Buffer size:     2560x1440\n",menu="Buffer size: 800x600\n";
        Require(!Scene("") && !Scene(menu) && Scene(native) && !Ready(native,9999) && Ready(native,10000),"Direktstart");
        Require(Ready(menu+native,2000) && !Ready(native+menu,90000),"Menüwechsel");
        Require(Scene(native+"Buffer size: 160x28\n") && !Scene(native+"Restoring display mode: 2560x1440@85"),"Hilfsfenster und Ende");
        string path=Path.Combine(dir,"sample.csv");
        using(var writer=new StreamWriter(path)){
            writer.WriteLine("ProcessID,SwapChainAddress,msBetweenPresents");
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
        var fixture=new Result{Name="<test>",Status="Testdaten"};
        fixture.Images[0]="fixture.png";
        Report(dir,new List<Result>{fixture}, "Selbsttest");
        Require(File.ReadAllText(Path.Combine(dir,"Bericht.html")).Contains("transform:scale(5)"),"Fadenkreuz-Ausschnitt");
        Require(File.ReadAllText(Path.Combine(dir,"Bericht.html")).Contains("&lt;test&gt;"),"HTML");
        Console.WriteLine("OK Phasen, FPS, PID/Swapchain, Dauer, Schwarzbild, PNG und HTML");
    }
    static void Inspect(string source,string scratch){
        Preflight(source);
        string menu=Path.Combine(scratch,"menu.yrf");
        File.Copy(Path.Combine(source,"Data","menu.yrf"),menu);
        Script(menu,"menu.ysc",AutoStart);
        Script(menu,"menu.ysc",s=>{
            int load=s.IndexOf("$PROFILECHOOSER.event \"loadProfile\"",StringComparison.Ordinal);
            int select=s.IndexOf("set SELECTED_SP_MAP 2",StringComparison.Ordinal);
            int play=s.IndexOf("$MENUMGR2/root/btnback/play_btn.event \"onlmouserelease\"",StringComparison.Ordinal);
            Require(load>=0 && select>load && play>select && !s.Contains("$VP.playcutscene \"opener\""),"Profil und Spielstart");
            return s;
        });
        string level=Path.Combine(scratch,Mission[0]);
        for(int i=0;i<3;i++){
            File.Copy(Path.Combine(source,"Data",Mission[0]),level,true);
            Change(level,i);
            Reticle(level,true);
            if(i<2)Verify(level,i==0?Mission[2]:Mission[4]);
            if(i==2){
                Script(level,"player_rocket.ysc",s=>s.Replace("setattenuation 1 0.001 0.0000","setattenuation 1 0.001 0.0001"));
                Verify(level,Mission[4]);
            }
        }
        string original=OriginalMission(source);
        if(original!=null){
            File.Copy(original,level,true);
            Change(level,3);

            Console.WriteLine("OK Kontrolle D: Original-HUD ohne Lichtprofil");
        }
        Console.WriteLine("OK Menüstruktur, 22 HUD-Archive und Varianten A/B/C für Mission 02");
    }
    // Reanalyse existing raw data without starting Yager. Keep the original report.
    static void Replay(string dir){
        var runs=new List<Result>();
        for(int i=0;i<Names.Length;i++){
            string letter="ABCD"[i].ToString();
            string path=Path.Combine(dir,letter+".csv");
            if(i==3&&!File.Exists(path))break;
            var header=File.ReadLines(path).First().Split(',');
            int col=Array.FindIndex(header,c=>c.Trim().Trim('"').Equals("ProcessID",StringComparison.OrdinalIgnoreCase));
            Require(col>=0,"Prozess-ID fehlt");
            int pid=File.ReadLines(path).Skip(1).Where(l=>!string.IsNullOrWhiteSpace(l))
                .Select(l=>int.Parse(l.Split(',')[col].Trim().Trim('"'),Inv)).Distinct().Single();
            var r=new Result{Name=Names[i],Performance=Stats(path,pid)};
            for(int j=0;j<3;j++){
                string file=letter+"-"+(10+j*10)+"s.png";
                if(File.Exists(Path.Combine(dir,file)))r.Images[j]=file;
            }
            r.Status=r.Images.All(image=>image!=null)?"Drei Aufnahmen":"Aufnahmen unvollständig";
            Console.WriteLine(letter+" "+r.Performance);
            runs.Add(r);
        }
        Report(dir,runs,"Nachauswertung der vorhandenen Aufnahmen und Messungen","Auswertung.html");
    }
    [MTAThread]
    static int Main(string[] args){
        string id=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
        string scratch=Path.Combine(Path.GetTempPath(),"YR-LocalTest-"+id);
        string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YagerReforged","Tests",id);
        if(args.Length==2 && args[0]=="--replay"){
            try{Replay(Path.GetFullPath(args[1]));return 0;}
            catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
        }
        bool testing=args.Length>0 && args[0]=="--self-test";
        bool inspect=args.Length>0 && args[0]=="--check";
        bool created=false;
        try{
            Require(!Directory.Exists(scratch),"Testverzeichnis belegt");
            Directory.CreateDirectory(scratch);created=true;
            if(testing){
                SelfTest(scratch);
                if(args.Length>1){
                    string log=File.ReadAllText(args[1]);
                    int end=log.IndexOf("Restoring display mode:",StringComparison.Ordinal);
                    Require(Ready(end<0?log:log.Substring(0,end),10000),"Direktstart im DXVK-Protokoll nicht erkannt");
                    if(end>=0)Require(!Scene(log),"Beendigung nicht erkannt");
                    Console.WriteLine("OK DXVK-Protokoll: aktiver Direktstart und Zustandswechsel");
                }
                return 0;
            }
            int offset=inspect?1:0;
            string source=Path.GetFullPath(args.Length>offset?args[offset]:@"C:\MagiPacks\Yager HUD 2K");
            if(inspect){Inspect(source,scratch);return 0;}
            Directory.CreateDirectory(dir);
            Console.WriteLine("Lokaler Bericht: "+dir);
#if HUD_LIGHT_ONLY
            bool onlyB=true;
#else
            bool onlyB=false;
#endif
            string original=onlyB?null:OriginalMission(source);
            int[] variants=onlyB?new[]{1}:Enumerable.Range(0,original==null?3:4).ToArray();
            foreach(int variant in variants)current.Add(new Result{Name=Names[variant]});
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
            for(int run=0;run<variants.Length;run++){
                int i=variants[run];
                string prefix="ABCD"[i].ToString();
                Result result=current[run];
                Console.WriteLine(result.Name);
                Report(dir,current,"Test "+prefix);
                try{
                    if(run>0){
                        if(Directory.Exists(saves))Directory.Move(saves,Path.Combine(scratch,"Save-"+i));
                        foreach(var kv in originals){Directory.CreateDirectory(Path.GetDirectoryName(kv.Key));File.WriteAllBytes(kv.Key,kv.Value);}
                        string log=Path.Combine(root,"yager_sse_d3d9.log");
                        if(File.Exists(log))File.Move(log,Path.Combine(scratch,"Log-"+i));
                    }
                    MissionPatch.ValidateRoot(root);
                    Require(Settings.Vulkan(root),"DXVK geändert");
                    string level=Path.Combine(root,"Data",Mission[0]);
                    File.Copy(i==3?original:Path.Combine(source,"Data",Mission[0]),level,true);
                    Change(level,i);
                    try{Run(root,dir,prefix,result,pm);}
                    catch(Exception error){
                        result.Status="Fehlgeschlagen · "+error.Message;
                        Console.Error.WriteLine(prefix+" · "+result.Status);
                        // Only advance after the prior game has fully exited. A failed
                        // process launch or an invalid workspace cannot be recovered.
                        if(error is System.ComponentModel.Win32Exception)throw;
                        MissionPatch.ValidateRoot(root);
                    }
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
            if(!testing&&!inspect){
                foreach(var result in current)Console.WriteLine(result.Name+" · "+result.Status);
                Console.WriteLine("Bericht: "+Path.Combine(dir,"Bericht.html"));
                if(Environment.UserInteractive && !Console.IsOutputRedirected)Thread.Sleep(15000);
            }
        }
    }
}
