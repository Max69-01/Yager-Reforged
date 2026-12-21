using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Reflection;

[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyProduct("Yager Reforged")]
[assembly: AssemblyTitle("Yager Reforged Launcher")]

internal static class Settings {
    public static readonly Encoding Latin = Encoding.GetEncoding(28591);
    public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }
    public static string Exe(string root) { return Path.Combine(root, "yager_sse.exe"); }
    public static bool Vulkan(string root) {
        return HashMatches(Path.Combine(root,"d3d8.dll"),"0856419C442C9BA5C180AD32F82F45E6D4F90891C8E117CF39CCD07BB8B30CC5")
            && HashMatches(Path.Combine(root,"d3d9.dll"),"A55B3977BE2D0772ACDECAB9C8DD77737CA796482CC9153EBD98E4A915BCFA99");
    }
    static bool HashMatches(string path,string expected) {
        try {
            if(!File.Exists(path))return false;
            using(var sha=System.Security.Cryptography.SHA256.Create())
            using(var file=File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")==expected;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    public static bool PreferPrepared(string saved,string prepared,bool legacy) {
        const string known="EFD8B833B3ED10F1596B80577763EF350C52C4D1891F657C630F880941FCE377";
        return legacy && !String.IsNullOrEmpty(saved) && !Vulkan(saved)
            && Vulkan(prepared) && HashMatches(Exe(saved),known) && HashMatches(Exe(prepared),known)
            && File.Exists(Path.Combine(prepared,"config.ysc")) && File.Exists(Path.Combine(prepared,@"savegames\101\101.ysc"));
    }
    public static string[] Files(string root, string profile) {
        if (!Directory.Exists(root) || !File.Exists(Exe(root))) throw new IOException("Ordner mit yager_sse.exe auswählen.");
        string cfg = Path.Combine(root,"config.ysc");
        if (profile=="") return new[]{cfg};
        if (!Regex.IsMatch(profile,@"\A[0-9]+\z")) throw new ArgumentException("Ungültiges Profil.");
        return new[]{cfg,Path.Combine(root,"savegames",profile,profile+".ysc")};
    }
    public static string Update(string text, string size, bool sync, bool shadows, bool detail) {
        if (!Regex.IsMatch(size,@"\A[0-9]{3,5}x[0-9]{3,5}\z")) throw new ArgumentException("Auflösung prüfen.");
        int[] wh = size.Split('x').Select(int.Parse).ToArray();
        if (wh[0]<640 || wh[1]<480 || wh.Max()>16384) throw new ArgumentException("Auflösung außerhalb des Bereichs.");
        var edits = new Dictionary<string,int>{{"RESX",wh[0]},{"RESY",wh[1]},{"VSYNC",sync?1:0},{"SHADOWS",shadows?1:0},{"DETAILMAP",detail?1:0}};
        foreach(var e in edits) {
            var re = new Regex(@"(?m)^(set[ \t]+CFG_GFX_"+e.Key+@"[ \t]+)[0-9]+(?=[ \t]*\r?$)");
            if(re.Matches(text).Count!=1) throw new InvalidDataException("Fehlender oder doppelter Eintrag: "+e.Key);
            text = re.Replace(text,m=>m.Groups[1].Value+e.Value);
        }
        return text;
    }
    public static void Save(string[] files,string size,bool sync,bool shadows,bool detail) {
        var old = files.Select(f=>File.ReadAllText(f,Latin)).ToArray();
        var next = old.Select(s=>Update(s,size,sync,shadows,detail)).ToArray();
        var changed = Enumerable.Range(0,files.Length).Where(i=>old[i]!=next[i]).ToArray();
        string suffix = ".bak-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
        foreach(int i in changed) File.Copy(files[i],files[i]+suffix);
        var done = new List<int>();
        try {
            foreach(int i in changed) {
                string tmp=files[i]+"."+Guid.NewGuid()+".tmp";
                try {
                    File.WriteAllText(tmp,next[i],Latin);
                    File.Replace(tmp,files[i],null);
                    done.Add(i);
                } finally { if(File.Exists(tmp)) File.Delete(tmp); }
            }
        } catch { foreach(int i in done) File.Copy(files[i]+suffix,files[i],true); throw; }
    }
    public static ProcessStartInfo Launch(string root,string fps,string af="Standard",string lod="Standard",bool samples=false,bool showFps=false) {
        string config=VulkanSetup.Options(fps,af,lod,samples);
        var info=new ProcessStartInfo(Exe(root)){WorkingDirectory=root,UseShellExecute=false};
        info.EnvironmentVariables["__COMPAT_LAYER"]="WINXPSP3";
        if(Vulkan(root)){
            info.EnvironmentVariables["DXVK_LOG_PATH"]=root;
            info.EnvironmentVariables["DXVK_HUD"]=showFps?"fps":"0";
            if(config.Length>0)info.EnvironmentVariables["DXVK_CONFIG"]=config;
        }
        return info;
    }
    public static void Remember(string file,string[] values) {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string temp=file+"."+Guid.NewGuid().ToString("N");
        File.WriteAllLines(temp,values);
        if(File.Exists(file)) File.Replace(temp,file,file+".previous");
        else File.Move(temp,file);
    }
}
internal class Launcher : Form {
    readonly Color ink=Color.FromArgb(14,22,32), panel=Color.FromArgb(32,47,61), mint=Color.FromArgb(93,231,201), dim=Color.FromArgb(167,190,204);
    TextBox path;
    ComboBox resolution,profiles,limit,filter,bias;
    CheckBox sample,showFps; bool busy;
    CheckBox vsync,shadow,detail;
    Label status;
    bool loading; string preferred="";
    string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YagerReforged","launcher.txt");
    T Add<T>(T c,int x,int y,int w,int h) where T:Control {
        c.SetBounds(x,y,w,h); page.Controls.Add(c); return c;
    }
    Label Caption(string text,int x,int y,int w) {
        return Add(new Label{Text=text,ForeColor=dim,BackColor=Color.Transparent},x,y,w,24);
    }
    Button ActionButton(string text,int x,int y,int w,bool high) {
        var a=Add(new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=high?mint:panel,ForeColor=high?ink:Color.White,Cursor=Cursors.Hand},x,y,w,40);
        a.FlatAppearance.BorderSize=0; return a;
    }
    ComboBox ListAt(int x,int y,int w) {
        return Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White},x,y,w,32);
    }
    CheckBox Toggle(string text,int x,int y) {
        return Add(new CheckBox{Text=text,Checked=true},x,y,202,30);
    }
    readonly Panel home=new Panel(), graphicsPage=new Panel();
    Panel page;
    readonly Bitmap banner;
    Button graphicsButton;
    Action undoGraphics;

    static Bitmap LoadBanner() {
        using(var stream=typeof(Launcher).Assembly.GetManifestResourceStream("Header.jpg"))
        using(var image=Image.FromStream(stream)) return new Bitmap(image);
    }
    readonly Timer monitor=new Timer{Interval=1000};
    GameSession session;
    bool stopRequested;
    void CheckGame() {
        if(session==null)return;
        try {
            if(session.Exited) {
                monitor.Stop();
                session.Dispose();session=null;
                status.Text=stopRequested?"Hängender Spielprozess nach 60 Sekunden ohne Fenster beendet.":"Yager wurde beendet.";
                stopRequested=false;
            } else if(!stopRequested && session.Orphaned(GameSession.GraceMs)) {
                stopRequested=session.StopIfOrphaned(GameSession.GraceMs);
                if(stopRequested)status.Text="Spielprozess wird beendet …";
            }
        } catch(Exception ex) {
            status.Text="Spielprozess konnte nicht geprüft oder beendet werden. "+ex.Message;
        }
    }
    void CheckIdle() {
        CheckGame();
        if(session!=null)throw new IOException("Yager läuft noch. Nach 60 Sekunden ohne Spielfenster wird diese Instanz beendet.");
        foreach(var name in new[]{"yager_sse","yager"}){
            var games=Process.GetProcessesByName(name);
            try {
                if(games.Any(p=>!p.HasExited))throw new IOException("Eine andere Yager-Instanz läuft. Bitte zuerst beenden.");
            } finally {foreach(var game in games)game.Dispose();}
        }
    }
    protected override void Dispose(bool disposing) {
        if(disposing){
            monitor.Dispose();
            if(session!=null){session.Dispose();session=null;}
        }
        if(disposing && banner!=null)banner.Dispose();
        base.Dispose(disposing);
    }
    protected override void OnPaintBackground(PaintEventArgs e) {
        base.OnPaintBackground(e);
        var g=e.Graphics;
        var state=g.Save();
        float scale=ClientSize.Width/720f;
        g.ScaleTransform(scale,scale);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.DrawImage(banner,new Rectangle(0,0,720,208));
        using(var shade=new LinearGradientBrush(new Rectangle(0,0,720,208),ink,Color.Transparent,0f)) {
            shade.InterpolationColors=new ColorBlend {
                Positions=new[]{0f,.26f,.49f,1f},
                Colors=new[]{Color.FromArgb(230,ink),Color.FromArgb(190,ink),Color.FromArgb(10,ink),Color.FromArgb(0,ink)}
            };
            g.FillRectangle(shade,0,0,720,208);
        }
        using(var accent=new SolidBrush(mint))
        using(var text=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel)) {
            g.FillRectangle(accent,0,206,720,2);
            var logoState=g.Save();
            g.TranslateTransform(32,74);
            using(var slant=new Matrix(1,0,-.23f,1,9,0)) {
                g.MultiplyTransform(slant);
                // Angular YAGER wordmark, drawn at the display's resolution.
                Action<int[]> shape=coords=>{
                    var points=new Point[coords.Length/2];
                    for(int i=0;i<points.Length;i++)points[i]=new Point(coords[i*2],coords[i*2+1]);
                    g.FillPolygon(Brushes.White,points);
                };
                shape(new[]{0,0,13,0,24,15,35,0,48,0,29,25,29,40,18,40,18,25});
                shape(new[]{39,40,57,0,71,0,88,40,76,40,64,10,58,25,67,25,70,33,55,33,52,40});
                shape(new[]{90,8,98,0,132,0,132,9,103,9,101,11,101,29,103,31,122,31,122,24,110,24,110,16,133,16,133,40,98,40,90,32});
                shape(new[]{140,0,179,0,179,9,151,9,151,16,175,16,175,24,151,24,151,31,179,31,179,40,140,40});
                shape(new[]{186,0,223,0,230,7,230,20,223,27,233,40,219,40,208,25,208,18,218,18,219,17,219,10,218,9,197,9,197,40,186,40});
                g.FillRectangle(Brushes.White,196,18,15,8);
            }
            g.Restore(logoState);
            g.FillRectangle(accent,33,134,40,2);
            g.DrawString("R  E  F  O  R  G  E  D",text,accent,80,124);
            g.FillRectangle(accent,229,134,38,2);
        }
        g.Restore(state);
    }
    internal void OpenGraphics() {
        int fps=limit.SelectedIndex,af=filter.SelectedIndex,lod=bias.SelectedIndex;
        bool v=vsync.Checked,s=shadow.Checked,d=detail.Checked,a=sample.Checked,show=showFps.Checked;
        undoGraphics=()=>{
            limit.SelectedIndex=fps;filter.SelectedIndex=af;bias.SelectedIndex=lod;
            vsync.Checked=v;shadow.Checked=s;detail.Checked=d;sample.Checked=a;showFps.Checked=show;
        };
        home.Hide(); graphicsPage.Show(); shadow.Focus();
    }
    internal void CloseGraphics(bool accept) {
        if(!accept && undoGraphics!=null)undoGraphics();
        undoGraphics=null;graphicsPage.Hide();home.Show();graphicsButton.Focus();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==Keys.Escape && graphicsPage.Visible && !limit.DroppedDown && !filter.DroppedDown && !bias.DroppedDown) {
            CloseGraphics(false);return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
    public Launcher() {
        Text="Yager Reforged   /   "+Settings.Version;
        Font=new Font("Segoe UI",10); BackColor=ink; ForeColor=Color.White;
        AutoScaleDimensions=new SizeF(96,96); AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(720,544); FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen; DoubleBuffered=true;
        banner=LoadBanner();
        home.Name="Home";graphicsPage.Name="Graphics";
        foreach(var p in new[]{home,graphicsPage}) {
            p.SetBounds(0,208,720,336); Controls.Add(p);
        }
        graphicsPage.Hide();
        page=home;
        Caption("Spielordner",32,23,300);
        path=Add(new TextBox{ReadOnly=true,TabStop=false,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle},32,53,520,30);
        ActionButton("Ordner wählen",564,45,124,false).Click+=(s,e)=>{
            using(var f=new FolderBrowserDialog{Description="Vertrauenswürdige Yager-Installation wählen",ShowNewFolderButton=false})
                if(f.ShowDialog()==DialogResult.OK) LoadRoot(f.SelectedPath);
        };
        Caption("Spielprofil",32,106,190); Caption("Auflösung",257,106,180);
        profiles=ListAt(32,134,202); resolution=ListAt(257,134,205);
        var bounds=Screen.PrimaryScreen.Bounds;
        foreach(string value in new[]{bounds.Width+"x"+bounds.Height,"800x600","1024x768","1280x720","1600x900","1920x1080","1920x1200","2560x1440","3440x1440","3840x2160"}.Distinct()) resolution.Items.Add(value);
        resolution.SelectedIndex=0;
        graphicsButton=ActionButton("Grafikeinstellungen    ›",486,126,202,false);
        graphicsButton.Click+=(s,e)=>OpenGraphics();
        status=Add(new Label{ForeColor=mint},32,196,656,60);
        ActionButton("Vulkan einrichten",32,264,185,false).Click+=(s,e)=>Setup();
        ActionButton("Speichern",229,264,145,false).Click+=(s,e)=>Apply(false);
        ActionButton("Speichern und starten",402,264,286,true).Click+=(s,e)=>Apply(true);

        page=graphicsPage;
        var title=Caption("Grafikeinstellungen",32,17,640);
        title.Font=new Font("Segoe UI",15,FontStyle.Bold);title.Height=38;title.ForeColor=Color.White;
        shadow=Toggle("Schatten",32,60);detail=Toggle("Detailtexturen",257,60);vsync=Toggle("VSync",486,60);
        Caption("FPS-Limit · DXVK",32,108,202);Caption("Anisotropie · DXVK",257,108,205);Caption("Mip-LOD · DXVK",486,108,202);
        limit=ListAt(32,136,202);filter=ListAt(257,136,205);bias=ListAt(486,136,202);
        limit.Items.AddRange(new object[]{"Aus","30","60","85","90","120","144","165"});
        filter.Items.AddRange(VulkanSetup.Filters);bias.Items.AddRange(VulkanSetup.Bias);
        limit.SelectedIndex=filter.SelectedIndex=bias.SelectedIndex=0;
        sample=Toggle("Sample Shading",32,178);sample.Checked=false;
        Caption("Nur bei aktivem MSAA",257,183,205);
        showFps=Toggle("FPS im Spiel anzeigen",486,178);showFps.Checked=false;
        var hint=Caption("",32,218,656);
        limit.EnabledChanged+=(s,e)=>hint.Text=limit.Enabled?"Erst im Hauptmenü speichern, um die Änderungen zu sichern.":"FPS-Anzeige, Limit, Filter und Sample Shading benötigen geprüftes DXVK 3.2.1.";
        hint.Text="Erst im Hauptmenü speichern, um die Änderungen zu sichern.";
        ActionButton("HUD 2K testen …",235,264,232,false).Click+=(s,e)=>Setup(true);
        ActionButton("Abbrechen",32,264,185,false).Click+=(s,e)=>CloseGraphics(false);
        ActionButton("Übernehmen",486,264,202,true).Click+=(s,e)=>CloseGraphics(true);
        monitor.Tick+=(s,e)=>CheckGame();
        FormClosing+=(s,e)=>{
            if(busy){e.Cancel=true;return;}
            if(e.CloseReason==CloseReason.UserClosing && session!=null && !session.Exited)
                e.Cancel=MessageBox.Show(this,"Yager läuft noch. Wenn du den Launcher schließt, endet die automatische Prozessüberwachung. Launcher trotzdem schließen?",
                    "Yager läuft",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes;
        };
        profiles.SelectedIndexChanged+=(s,e)=>{if(!loading) ReadProfile();};
        string initial=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\Local\Temp\Yager-Reforged-321\Vulkan");
        string prepared=initial; bool migrated=false; try {if(File.Exists(prefs)){
            var lines=File.ReadAllLines(prefs);
            if(lines.Length>0)initial=lines[0];
            migrated=Settings.PreferPrepared(initial,prepared,lines.Length<=4);
            if(migrated)initial=prepared;
            if(lines.Length>1 && limit.Items.Contains(lines[1]))limit.SelectedItem=lines[1];
            if(lines.Length>3)preferred=lines[3];
            if(lines.Length>5 && filter.Items.Contains(lines[5]))filter.SelectedItem=lines[5];
            if(lines.Length>6 && bias.Items.Contains(lines[6]))bias.SelectedItem=lines[6];
            if(lines.Length>7)sample.Checked=lines[7]=="True";
            showFps.Checked=lines.Length>8 && lines[8]=="True";
            // Line 3 is reserved for older launchers. XP SP3 is always requested.
        }}catch(IOException){ }
        string permanent=@"C:\MagiPacks\Yager Reforged";
        if((migrated || !Directory.Exists(initial) || initial==prepared) && Settings.Vulkan(permanent) && File.Exists(Settings.Exe(permanent))){initial=permanent;migrated=false;}
        if(migrated)preferred="101";
        LoadRoot(Directory.Exists(initial)?initial:"");
        if(migrated)status.Text="DXVK 3.2.1 / Profil 101 vorausgewählt. Bitte Ordner prüfen und speichern.";
    }
    string Profile { get { return profiles.SelectedIndex>0?profiles.Text:""; } }
    void LoadRoot(string root) {
        loading=true; path.Text=root;profiles.Items.Clear();profiles.Items.Add("Nur global");
        try {
            string saves=Path.Combine(root,"savegames");
            if(root!="" && Directory.Exists(saves)) foreach(string dir in Directory.GetDirectories(saves).OrderBy(d=>d)) {
                string id=Path.GetFileName(dir);
                if(Regex.IsMatch(id,@"^[0-9]+$") && File.Exists(Path.Combine(dir,id+".ysc")))profiles.Items.Add(id);
            }
            profiles.SelectedIndex=profiles.Items.Contains(preferred)?profiles.Items.IndexOf(preferred):(profiles.Items.Count>1?1:0);
            showFps.Enabled=filter.Enabled=bias.Enabled=sample.Enabled=limit.Enabled=root!="" && Settings.Vulkan(root);
        }catch(Exception ex){status.Text=ex.Message;return;}finally{loading=false;}
        ReadProfile();
    }
    void ReadProfile() {
        try {
            string cfg=File.ReadAllText(Settings.Files(path.Text,Profile).Last(),Settings.Latin);
            Func<string,string> get=key=>Regex.Match(cfg,@"(?m)^set[ \t]+CFG_GFX_"+key+@"[ \t]+([0-9]+)").Groups[1].Value;
            string size=get("RESX")+"x"+get("RESY");
            if(!resolution.Items.Contains(size))resolution.Items.Add(size);
            resolution.SelectedItem=size;vsync.Checked=get("VSYNC")=="1";shadow.Checked=get("SHADOWS")=="1";detail.Checked=get("DETAILMAP")=="1";
            status.Text=limit.Enabled?"DXVK 3.2.1 (32 Bit) geprüft. Vulkan-Protokoll im Spielordner.":"DXVK 3.2.1 nicht bestätigt. Ohne Vulkan kann Yager stark ruckeln.";
        } catch(Exception ex){status.Text=ex.Message;}
    }
    void Remember() {
        Settings.Remember(prefs,new[]{path.Text,limit.Text,"True",profiles.Text,"v3",filter.Text,bias.Text,sample.Checked.ToString(),showFps.Checked.ToString()});
    }
    async void Setup(bool hud=false) {
        try {
            CheckIdle();
            string source=path.Text;
            if(hud) {
                if(!Settings.Vulkan(source))throw new IOException("Zuerst eine geprüfte Vulkan-Kopie auswählen.");
                if(MessageBox.Show(this,"Separate Testkopie mit HUD-Texturen in 2048 × 1024 anlegen? Etwa 6 GB Speicher erforderlich. Das Laden im Spiel ist noch nicht bestätigt. Gespeicherte Profile und Spielstände werden kopiert. Die Ordnerauswahl bleibt unverändert.","Experiment · HUD-Texturen",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                CloseGraphics(true);
            }
            string prepared=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\Local\Temp\Yager-Reforged-321\Vulkan");
            if(!Settings.Vulkan(source) && Settings.Vulkan(prepared) && File.Exists(Settings.Exe(prepared))) {
                var choice=MessageBox.Show(this,"Vorhandene Vulkan-Kopie mit Spielständen übernehmen?\n"+prepared+"\n\nNein verwendet den ausgewählten Spielordner.","Quelle wählen",MessageBoxButtons.YesNoCancel);
                if(choice==DialogResult.Cancel)return;
                if(choice==DialogResult.Yes)source=prepared;
            }
            Settings.Files(source,"");
            string dest;
            using(var f=new SaveFileDialog{Title="Neuen Spielordner benennen – keine Datei auswählen",FileName=hud?"Yager HUD 2K":"Yager Reforged",InitialDirectory=Directory.Exists(@"C:\MagiPacks")?@"C:\MagiPacks":Path.GetDirectoryName(source),AddExtension=false,OverwritePrompt=false}){
                if(f.ShowDialog()!=DialogResult.OK)return;
                dest=f.FileName;
            }
            string archive=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads",VulkanSetup.Archive);
            string origin=Settings.Vulkan(source)?"Geprüfte DXVK-Dateien übernehmen.":(File.Exists(archive)?"DXVK aus Downloads prüfen.":"DXVK 3.2.1 von GitHub herunterladen und prüfen.");
            if(MessageBox.Show(this,source+"\n→ "+dest+"\n\n"+origin+"\nQuelle bleibt erhalten. Nur vertrauenswürdige Spielordner verwenden.","Vulkan-Kopie anlegen",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            busy=true;Enabled=false;
            await System.Threading.Tasks.Task.Run(()=>VulkanSetup.Install(source,dest,archive,msg=>BeginInvoke(new Action(()=>status.Text=msg)),hud));
            if(hud) {
                status.Text="HUD-Testkopie erstellt. Über Ordner wählen öffnen.";
                MessageBox.Show(this,dest+"\n\nFür den Test über Ordner wählen öffnen. Zur Rückkehr den bisherigen Ordner wählen. Spielstände werden nicht synchronisiert.","HUD-Testkopie");
                return;
            }
            preferred=File.Exists(Path.Combine(dest,@"savegames\101\101.ysc"))?"101":"";
            LoadRoot(dest);
            Remember();
            status.Text="Vulkan-Kopie geprüft und gespeichert. Profil vor dem Start kontrollieren.";
        } catch(Exception ex){status.Text=ex.Message;}
        finally {busy=false;Enabled=true;}
    }
    void Apply(bool start) {
        try {
            CheckIdle();
            string root=path.Text;
            var files=Settings.Files(root,Profile);
            if(start) {
                bool verified=Settings.Vulkan(root);
                string msg=(verified?"DXVK 3.2.1 erkannt.":"DXVK 3.2.1 fehlt oder ist unbekannt. Das Spiel kann stark ruckeln.")+
                    "\n\nAuch das Spiel und seine lokalen Bibliotheken laufen mit Administratorrechten. Nur bei vertrauenswürdiger Installation fortfahren.\n\n"+Settings.Exe(root)+"\n\nJetzt starten?";
                if(MessageBox.Show(this,msg,"Spielstart prüfen",MessageBoxButtons.YesNo,
                    verified?MessageBoxIcon.Information:MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            }
            Settings.Save(files,resolution.Text,vsync.Checked,shadow.Checked,detail.Checked);
            Remember();
            status.Text="Gespeichert. Geänderte Dateien wurden im Spielordner gesichert.";
            if(start) {
                session=new GameSession(Settings.Launch(root,limit.Text,filter.Text,bias.Text,sample.Checked,showFps.Checked));
                stopRequested=false;
                monitor.Start();
                status.Text="Yager gestartet (PID "+session.Id+"). Nach 60 Sekunden ohne Spielfenster wird der Prozess beendet.";
            }
        }catch(Exception ex){status.Text=ex.Message;}
    }
    [STAThread] public static void Main() {
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Launcher());
    }
}

