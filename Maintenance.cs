using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

internal sealed class Maintenance : Form {
    readonly TextBox folder=new TextBox{ReadOnly=true};
    readonly CheckBox light=new CheckBox{Text="Lichtprofil · Sonne, Umgebungslicht und Punktlichter",Checked=true};
    readonly CheckBox hud=new CheckBox{Text="2K-HUD ergänzen (vorhandenes 2K-HUD bleibt erhalten)"};
    readonly Label status=new Label();
    bool working;
    void Place(Control c,int x,int y,int w,int h){
        c.SetBounds(x,y,w,h);Controls.Add(c);
    }
    Button ActionButton(string text,int x,int width){
        var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(32,47,61)};
        Place(b,x,269,width,44);return b;
    }
    internal Maintenance(){
        Text="Yager Reforged · Spielinstallation";
        Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(14,22,32);ForeColor=Color.White;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(680,390);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        Place(new Label{Text="Spielinstallation · Yager 5.24",Font=new Font("Segoe UI",16,FontStyle.Bold)},24,18,630,40);
        Place(folder,24,71,484,30);
        var choose=new Button{Text="Ordner wählen",FlatStyle=FlatStyle.Flat};
        Place(choose,520,65,136,36);
        var prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YagerReforged","launcher.txt");
        if(File.Exists(prefs)){
            try {using(var reader=File.OpenText(prefs))folder.Text=reader.ReadLine();} catch(IOException){} catch(UnauthorizedAccessException){}
        }
        choose.Click+=(s,e)=>{
            using(var picker=new FolderBrowserDialog{Description="Spielordner mit yager_sse.exe wählen",ShowNewFolderButton=false})
                if(picker.ShowDialog()==DialogResult.OK)folder.Text=picker.SelectedPath;
        };
        Place(light,24,116,625,30);Place(hud,24,150,625,30);
        Place(new Label{Text="Anwenden ersetzt die Missionen im gewählten Ordner. Nicht gewählte Optionen werden auf den gesicherten Stand gesetzt. Bis zu 4 GB Platz einplanen. Vulkan wird separat eingerichtet."},24,191,632,72);
        var apply=ActionButton("Anwenden",24,162);
        apply.BackColor=Color.FromArgb(93,231,201);apply.ForeColor=BackColor;
        apply.Click+=(s,e)=>Run(false,false);
        ActionButton("Missionen wiederherstellen",198,248).Click+=(s,e)=>Run(true,false);
        ActionButton("Vulkan einrichten",458,198).Click+=(s,e)=>Run(false,true);
        Place(status,24,326,632,60);status.ForeColor=Color.FromArgb(93,231,201);
        status.Text="Spiel und Launcher vor dem Ändern schließen.";
        FormClosing+=(s,e)=>{if(working)e.Cancel=true;};
    }
    static void Vulkan(string root){
        MissionPatch.ValidateRoot(root);
        if(Settings.Vulkan(root))return;
        var files=new[]{"d3d8.dll","d3d9.dll"};
        foreach(string name in files)if(File.Exists(Path.Combine(root,name)))throw new IOException("Vorhandene DLL bleibt unverändert: "+name);
        string temp=Path.Combine(root,".dxvk-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try {
            VulkanSetup.Extract(temp,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads",VulkanSetup.Archive));
            if(!Settings.Vulkan(temp))throw new InvalidDataException("DXVK-Prüfung fehlgeschlagen.");
            string first=Path.Combine(root,files[0]);
            File.Move(Path.Combine(temp,files[0]),first);
            try {File.Move(Path.Combine(temp,files[1]),Path.Combine(root,files[1]));}
            catch {File.Move(first,Path.Combine(temp,files[0]));throw;}
        } finally {
            foreach(var name in files)File.Delete(Path.Combine(temp,name));
            File.Delete(Path.Combine(temp,VulkanSetup.Archive));
            Directory.Delete(temp);
        }
    }
    async void Run(bool restore,bool vulkan){
        string root=folder.Text;
        if(!Directory.Exists(root)){status.Text="Bitte einen Spielordner wählen.";return;}
        bool lighting=light.Checked,upscale=hud.Checked;
        string action=vulkan?"Geprüfte DXVK-3.2.1-Dateien hinzufügen? Bei Bedarf wird DXVK von GitHub geladen.":
            restore?"Die gesicherten Missionsarchive wiederherstellen?":
            "22 Missionsarchive prüfen und im Spielordner ersetzen?\nLichtprofil: "+(lighting?"Ja":"Nein")+"\n2K-HUD ergänzen: "+(upscale?"Ja":"Nein");
        if(MessageBox.Show(this,action+"\n\n"+root,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        working=true;Enabled=false;status.Text="Prüfung läuft …";
        try {
            await Task.Run(()=>{
                if(vulkan)Vulkan(root);
                else MissionPatch.Install(root,lighting,upscale,restore,msg=>BeginInvoke(new Action(()=>status.Text=msg)));
            });
            status.Text=vulkan?"DXVK 3.2.1 ist eingerichtet.":"Missionen geprüft. Im Launcher denselben Spielordner auswählen.";
        } catch(Exception ex){status.Text=ex.Message;}
        finally {working=false;Enabled=true;}
    }
    [STAThread] public static void Main(){
        Application.EnableVisualStyles();
        Application.Run(new Maintenance());
    }
}
