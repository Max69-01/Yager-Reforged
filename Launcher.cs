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

[assembly: AssemblyVersion("0.1.1.0")]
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
    public static ProcessStartInfo Launch(string root,string fps,bool xp) {
        if(!new[]{"Aus","30","60","85","90","120","144","165"}.Contains(fps)) throw new ArgumentException("FPS prüfen.");
        var info=new ProcessStartInfo(Exe(root)){WorkingDirectory=root,UseShellExecute=false};
        if(xp) info.EnvironmentVariables["__COMPAT_LAYER"]="WINXPSP3";
        if(Vulkan(root))info.EnvironmentVariables["DXVK_LOG_PATH"]=root;
        if(Vulkan(root) && fps!="Aus") info.EnvironmentVariables["DXVK_CONFIG"]="d3d9.maxFrameRate = "+fps;
        return info;
    }
}

internal class Launcher : Form {
    readonly Color ink=Color.FromArgb(14,22,32), panel=Color.FromArgb(32,47,61), mint=Color.FromArgb(93,231,201), dim=Color.FromArgb(167,190,204);
    TextBox path;
    ComboBox resolution,profiles,limit;
    CheckBox vsync,shadow,detail,xp;
    Label status;
    bool loading; string preferred="";
    string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YagerReforged","launcher.txt");
    T Add<T>(T c,int x,int y,int w,int h) where T:Control {
        c.SetBounds(x,y,w,h); Controls.Add(c); return c;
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
        return Add(new CheckBox{Text=text,Checked=true},x,y,300,30);
    }
    protected override void OnPaintBackground(PaintEventArgs e) {
        base.OnPaintBackground(e);
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        float scale=ClientSize.Width/720f; g.ScaleTransform(scale,scale);
        using(var p=new Pen(panel)) for(int i=0;i<16;i++) g.DrawLine(p,420+i*22,112,530+i*22,0);
        using(var p=new Pen(mint,2)) {
            g.DrawLines(p,new[]{new Point(510,82),new Point(650,23),new Point(590,86),new Point(583,59),new Point(510,82)});
            g.DrawLine(p,583,59,650,23); g.DrawLine(p,0,112,720,112);
        }
    }
    public Launcher() {
        Text="Yager Reforged   /   "+Settings.Version;
        Font=new Font("Segoe UI",10); BackColor=ink; ForeColor=Color.White;
        AutoScaleDimensions=new SizeF(96,96); AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(720,550); FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen; DoubleBuffered=true;
        Caption("Y A G E R     /     REFORGED                                      v"+Settings.Version,32,20,440).ForeColor=mint;
        Add(new Label{Text="Flugvorbereitung",Font=new Font("Segoe UI",23,FontStyle.Bold),BackColor=Color.Transparent},30,45,435,52);
        Caption("Spielordner",32,135,300);
        path=Add(new TextBox{ReadOnly=true,BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle},32,166,520,30);
        ActionButton("Ordner wählen",564,158,124,false).Click+=(s,e)=>{
            using(var f=new FolderBrowserDialog{Description="Vertrauenswürdige Yager-Installation wählen",ShowNewFolderButton=false})
                if(f.ShowDialog()==DialogResult.OK) LoadRoot(f.SelectedPath);
        };
        Caption("Spielprofil",32,225,190); Caption("Auflösung",257,225,180); Caption("FPS-Limit · DXVK",486,225,202);
        profiles=ListAt(32,253,202); resolution=ListAt(257,253,205); limit=ListAt(486,253,202);
        limit.Items.AddRange(new object[]{"Aus","30","60","85","90","120","144","165"});limit.SelectedIndex=0;
        var bounds=Screen.PrimaryScreen.Bounds;
        foreach(string value in new[]{bounds.Width+"x"+bounds.Height,"800x600","1024x768","1280x720","1600x900","1920x1080","1920x1200","2560x1440","3440x1440","3840x2160"}.Distinct()) resolution.Items.Add(value);
        resolution.SelectedIndex=0;
        shadow=Toggle("Schatten",32,305); detail=Toggle("Detailtexturen",32,348);
        vsync=Toggle("VSync",370,305); xp=Toggle("XP SP3 anfordern",370,348);
        status=Add(new Label{ForeColor=mint},32,399,656,56);
        ActionButton("Speichern",32,475,176,false).Click+=(s,e)=>Apply(false);
        ActionButton("Speichern und starten",420,475,268,true).Click+=(s,e)=>Apply(true);
        profiles.SelectedIndexChanged+=(s,e)=>{if(!loading) ReadProfile();};
        string initial=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"AppData\Local\Temp\Yager-Reforged-321\Vulkan");
        string prepared=initial; bool migrated=false; try {if(File.Exists(prefs)){
            var lines=File.ReadAllLines(prefs);
            if(lines.Length>0)initial=lines[0];
            migrated=Settings.PreferPrepared(initial,prepared,lines.Length<=4);
            if(migrated)initial=prepared;
            if(lines.Length>1 && limit.Items.Contains(lines[1]))limit.SelectedItem=lines[1];
            if(lines.Length>3)preferred=lines[3];
            if(lines.Length>2)xp.Checked=lines[2]=="True";
        }}catch(IOException){ }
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
            limit.Enabled=root!="" && Settings.Vulkan(root);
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
    void Apply(bool start) {
        try {
            if(Process.GetProcessesByName("yager_sse").Length+Process.GetProcessesByName("yager").Length>0)throw new IOException("Bitte Yager zuerst beenden.");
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
            Directory.CreateDirectory(Path.GetDirectoryName(prefs));
            if(File.Exists(prefs) && !File.Exists(prefs+".pre-011"))File.Copy(prefs,prefs+".pre-011");
            File.WriteAllLines(prefs,new[]{root,limit.Text,xp.Checked.ToString(),profiles.Text,"v2"});
            status.Text="Gespeichert. Geänderte Dateien wurden im Spielordner gesichert.";
            if(start) {Process.Start(Settings.Launch(root,limit.Text,xp.Checked));status.Text="Start angefordert. "+Path.GetFileName(Settings.Exe(root));}
        }catch(Exception ex){status.Text=ex.Message;}
    }
    [STAThread] public static void Main() {
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Launcher());
    }
}

