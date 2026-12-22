using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;

internal static class VulkanSetup {
    public const string Archive = "dxvk-3.2.1.tar.gz";
    const string Digest = "18798917339c189a6b310f7f72a52fb85bbffc3b2c947b7934b5d271e522405c";
    public static readonly string[] Filters={"Standard","2","4","8","16"};
    public static readonly string[] Bias={"Standard","-0.25","-0.5","Clamp"};
    public static string Options(string fps,string af,string lod,bool samples) {
        if(!Filters.Contains(af)||!Bias.Contains(lod)||!new[]{"Aus","30","60","85","90","120","144","165"}.Contains(fps))throw new ArgumentException("Ungültige Grafikoption.");
        var items=new List<string>();
        if(fps!="Aus")items.Add("d3d9.maxFrameRate = "+fps);
        if(af!="Standard")items.Add("d3d9.samplerAnisotropy = "+af);
        if(lod=="Clamp")items.Add("d3d9.clampNegativeLodBias = True");
        else if(lod!="Standard")items.Add("d3d9.samplerLodBias = "+lod);
        if(samples)items.Add("d3d9.forceSampleRateShading = True");
        return String.Join("; ",items);
    }
    static string Hash(string file) {
        using(var sha=SHA256.Create())
        using(var stream=File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static void CheckPath(string path) {
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Keine Verknüpfungen erlaubt: "+path);
    }
    static IEnumerable<string> Saves(string dir) {
        CheckPath(dir);
        foreach(var file in Directory.GetFiles(dir)) {
            CheckPath(file);
            if(new[]{".sav",".ysc"}.Contains(Path.GetExtension(file).ToLowerInvariant()))yield return file;
        }
        foreach(var sub in Directory.GetDirectories(dir))foreach(var f in Saves(sub))yield return f;
    }
    static List<string> Files(string source) {
        CheckPath(source);
        var files=new List<string>();
        foreach(string name in new[]{"yager_sse.exe","binkw32.dll","config.ysc"})files.Add(Path.Combine(source,name));
        foreach(string pair in new[]{"Data|*.yrf","Music|*.xwb","Movies|*.bik"}) {
            string dir=Path.Combine(source,pair.Split('|')[0]);
            CheckPath(dir);
            var list=Directory.GetFiles(dir,pair.Split('|')[1]);
            if(list.Length==0)throw new IOException("Spieldaten fehlen: "+dir);
            files.AddRange(list);
        }
        string saves=Path.Combine(source,"savegames");
        if(Directory.Exists(saves))files.AddRange(Saves(saves));
        if(Settings.Vulkan(source))files.AddRange(new[]{Path.Combine(source,"d3d8.dll"),Path.Combine(source,"d3d9.dll")});
        foreach(string file in files)CheckPath(file);
        return files;
    }
    internal static void Extract(string stage,string archive) {
        string package=Path.Combine(stage,Archive);
        if(File.Exists(archive))File.Copy(archive,package);
        else {
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            using(var client=new WebClient())client.DownloadFile("https://github.com/doitsujin/dxvk/releases/download/v3.2.1/"+Archive,package);
        }
        if(Hash(package)!=Digest)throw new InvalidDataException("DXVK-Archiv stimmt nicht mit der freigegebenen SHA-256-Prüfsumme überein.");
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"tar.exe"),
            "-xf "+Archive+" --strip-components 2 dxvk-3.2.1/x32/d3d8.dll dxvk-3.2.1/x32/d3d9.dll"){
            WorkingDirectory=stage,UseShellExecute=false,CreateNoWindow=true};
        using(var p=Process.Start(info)){p.WaitForExit();if(p.ExitCode!=0)throw new IOException("Entpacken fehlgeschlagen.");}
        File.Delete(package);
    }
    public static void Install(string source,string destination,string archive,Action<string> progress,bool hud=false) {
        source=Path.GetFullPath(source).TrimEnd('\\');
        destination=Path.GetFullPath(destination);
        if(destination.StartsWith(source+"\\",StringComparison.OrdinalIgnoreCase)||Directory.Exists(destination)||File.Exists(destination))
            throw new IOException("Neuen Zielordner außerhalb der Quelle wählen. Bestehende Ordner bleiben unverändert.");
        if(destination.StartsWith(@"\\"))throw new IOException("Bitte ein lokales Laufwerk wählen.");
        var files=Files(source);
        var drive=new DriveInfo(Path.GetPathRoot(destination));
        if(drive.AvailableFreeSpace<files.Sum(f=>new FileInfo(f).Length)+128L*1024*1024+(hud?Hud.ExtraBytes:0L))throw new IOException("Nicht genug freier Speicher.");
        string stage=destination+".partial-"+Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(stage);
        try {
            if(!Settings.Vulkan(source)){progress("DXVK 3.2.1 abrufen und prüfen …");Extract(stage,archive);}
            int i=0;
            foreach(string file in files){
                progress("Kopieren und prüfen · "+(++i)+" / "+files.Count);
                string target=Path.Combine(stage,file.Substring(source.Length+1));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file,target);
                if(Hash(file)!=Hash(target))throw new IOException("Kopierfehler bei "+Path.GetFileName(file));
            }
            if(!Settings.Vulkan(stage))throw new InvalidDataException("DXVK-Dateien konnten nicht bestätigt werden.");
            if(hud)Hud.PrepareStagedCopy(Path.Combine(stage,"Data"),progress);
            Directory.Move(stage,destination);
        } catch {
            try {Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            throw;
        }
    }
}
