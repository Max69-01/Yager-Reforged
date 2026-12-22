using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;

internal static class MissionPatch {
    internal static string Hash(string path) {
        using(var sha=SHA256.Create())
        using(var f=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
    }
    static void Check(bool ok,string message) {
        if(!ok)throw new InvalidDataException(message);
    }
    static void Local(string path) {
        for(var dir=new DirectoryInfo(path);dir!=null;dir=dir.Parent){
            if(File.Exists(dir.FullName)||Directory.Exists(dir.FullName))
                Check((File.GetAttributes(dir.FullName)&FileAttributes.ReparsePoint)==0,"Keine verknüpften Dateien oder Ordner verwenden.");
        }
    }
    static void Idle() {
        foreach(string name in new[]{"yager_sse","yager","Yager-Reforged"}){
            var active=Process.GetProcessesByName(name);
            foreach(var p in active)p.Dispose();
            Check(active.Length==0,"Bitte zuerst das Spiel und den Launcher schließen.");
        }
    }
    internal static string[][] Profiles() {
        using(var reader=new StreamReader(typeof(MissionPatch).Assembly.GetManifestResourceStream("Profiles.txt"))){
            var rows=reader.ReadToEnd().Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries).Select(l=>l.Split(' ')).ToArray();
            Check(rows.Length==22 && rows.All(r=>r.Length==5 && Path.GetFileName(r[0])==r[0]),"Prüfliste fehlt.");
            return rows;
        }
    }
    sealed class Job {
        internal string Current,Source,Next,Before,Digest,Previous;
        internal bool AddHud,AddLight;
    }
    internal static void ValidateRoot(string root){
        Check(!root.StartsWith(@"\\") && Path.IsPathRooted(root),"Lokales Spielverzeichnis auswählen.");
        Local(Path.Combine(root,"Data"));Local(Settings.Exe(root));
        Check(Hash(Settings.Exe(root))=="EFD8B833B3ED10F1596B80577763EF350C52C4D1891F657C630F880941FCE377","Unbekannte Spielversion. Unterstützt wird die geprüfte Ausgabe 5.24.");
        Idle();
    }
    internal static void Install(string root,bool light,bool hud,bool restore,Action<string> progress) {
        ValidateRoot(root);
        using(var guard=new FileStream(Path.Combine(root,".reforged-maintenance.lock"),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){
            Run(root,light,hud,restore,progress);
        }
    }
    static void Run(string root,bool light,bool hud,bool restore,Action<string> progress) {
        var rows=Profiles();
        string data=Path.Combine(root,"Data"),backup=Path.Combine(root,"Reforged-Backup");
        Local(backup);
        Check(Directory.GetFiles(data,"mission*.yrf").Length==rows.Length,"Es werden genau 22 bekannte Missionsarchive benötigt.");
        string stage=Path.Combine(root,".yr-stage-"+Guid.NewGuid().ToString("N"));
        var jobs=new List<Job>();
        long need=128L*1024*1024;
        foreach(var row in rows) {
            var j=new Job{Current=Path.Combine(data,row[0]),Source=Path.Combine(backup,row[0]),Next=Path.Combine(stage,row[0]),Previous=Path.Combine(stage,row[0]+".old")};
            Local(j.Current);Local(j.Source);
            progress("Prüfe "+row[0]);
            j.Before=Hash(j.Current);
            int current=Array.IndexOf(row,j.Before)-1;
            Check(current>=0,"Unbekannte oder veränderte Mission: "+row[0]);
            bool saved=File.Exists(j.Source);
            int original=saved?Array.IndexOf(row,Hash(j.Source))-1:current;
            Check(original==0 || original==1,"Fehlende oder ungültige Sicherung: "+row[0]);
            int target=restore?original:original|(hud?1:0)|(light?2:0);
            j.Digest=row[target+1];
            if(current==target)continue;
            j.AddHud=(target&1)!=0 && original==0;
            j.AddLight=(target&2)!=0;
            need+=new FileInfo(j.Current).Length*(saved?1:2);
            jobs.Add(j);
        }
        if(jobs.Count==0){progress("Missionen bereits im gewünschten Zustand.");return;}
        Check(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace>=need+Hud.ExtraBytes,"Für Sicherung und Arbeitsdateien werden bis zu 4 GB freier Speicher benötigt.");
        Directory.CreateDirectory(backup);Directory.CreateDirectory(stage);
        var done=new Stack<Job>();
        bool clean=true;
        try {
            var cache=new byte[3][];
            foreach(var j in jobs){
                progress("Bereite vor: "+Path.GetFileName(j.Current));
                if(!File.Exists(j.Source)){
                    File.Copy(j.Current,j.Next);
                    Check(Hash(j.Next)==j.Before,"Sicherung fehlgeschlagen.");
                    File.Move(j.Next,j.Source);
                }
                File.Copy(j.Source,j.Next);
                if(j.AddHud)Hud.ProcessCopy(j.Next,cache);
                if(j.AddLight)Lighting.Apply(j.Next);
                Check(Hash(j.Next)==j.Digest,"Zieldatei weicht von der Prüfliste ab: "+Path.GetFileName(j.Next));
            }
            Idle();
            foreach(var j in jobs){
                progress("Ersetze "+Path.GetFileName(j.Current));
                Local(j.Current);
                Check(Hash(j.Current)==j.Before,"Spieldatei wurde zwischenzeitlich verändert.");
                File.Replace(j.Next,j.Current,j.Previous);
                done.Push(j);
                Check(Hash(j.Current)==j.Digest,"Kontrolle nach Austausch fehlgeschlagen.");
            }
        } catch(Exception failure) {
            foreach(var j in done) {
                try {
                    Check(Hash(j.Previous)==j.Before && Hash(j.Current)==j.Digest,"Datei verändert.");
                    File.Replace(j.Previous,j.Current,null);
                } catch {clean=false;}
            }
            if(!clean)throw new IOException("Rücknahme unvollständig. Sicherung und Arbeitsdaten behalten: "+stage,failure);
            throw;
        } finally {
            if(clean){
                foreach(var j in jobs){File.Delete(j.Next);File.Delete(j.Previous);}
                Directory.Delete(stage);
            }
        }
    }
}
