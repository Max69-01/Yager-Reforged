using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;

// Applied only to staging files with a known source digest.
internal static class Lighting {
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static readonly Regex Point=new Regex(@"(\bsettype point[;\s]+setdiffuse [^;\r\n]+[;\s]+setrange (?:\[expr \$relativesize \* )?)(\d+(?:\.\d+)?)");
    static readonly Regex Sun=new Regex(@"(with /gfx/scene/globalsun\s+settype directional\s+setdiffuse )(\d+\.\d+) (\d+\.\d+) (\d+\.\d+)");
    static readonly Regex Ambient=new Regex(@"(\$RNDDEV\.setambient 0x)([0-9a-fA-F]{6})\b");
    static string Adjust(string value,double gain,double max) {
        int dot=value.IndexOf('.');
        int places=dot<0?0:value.Length-dot-1;
        string result=Math.Min(max,double.Parse(value,Inv)*gain).ToString("F"+places,Inv);
        if(result.Length!=value.Length)throw new InvalidDataException("Unpassende Feldbreite beim Lichtprofil.");
        return result;
    }
    internal static string Edit(string script,bool main,ref int count) {
        count+=Point.Matches(script).Count;
        string output=Point.Replace(script,m=>m.Groups[1].Value+Adjust(m.Groups[2].Value,1.15,10000));
        if(main){
            if(Sun.Matches(output).Count!=1 || Ambient.Matches(output).Count!=1)
                throw new InvalidDataException("Unbekannte Sonnen- oder Umgebungslichtdefinition.");
            output=Sun.Replace(output,m=>m.Groups[1].Value+Adjust(m.Groups[2].Value,1.04,1)+" "+
                Adjust(m.Groups[3].Value,1.04,1)+" "+Adjust(m.Groups[4].Value,1.04,1));
            output=Ambient.Replace(output,m=>{
                string rgb=m.Groups[2].Value, result=m.Groups[1].Value;
                for(int i=0;i<6;i+=2)
                    result+=Math.Min(255,(int)Math.Round(Convert.ToInt32(rgb.Substring(i,2),16)*1.05)).ToString("X2",Inv);
                return result;
            });
        }
        if(output.Length!=script.Length)throw new InvalidDataException("Skriptlänge verändert.");
        return output;
    }
    internal static int Apply(string path) {
        using(var file=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        using(var reader=new BinaryReader(file)){
            file.Position=13;
            int root=reader.ReadInt32();
            if(root<20 || root>=file.Length || file.Length-root>4194304)throw new InvalidDataException("YRF-Verzeichnis fehlt.");
            file.Position=root;
            byte[] index=reader.ReadBytes((int)(file.Length-root));
            int mains=0,points=0;
            var latin=Encoding.GetEncoding(28591);
            foreach(Match m in Regex.Matches(latin.GetString(index),@"[a-zA-Z0-9_$.\-]+\.ysc")){
                int i=m.Index+m.Length;
                if(m.Index<4 || i+8>index.Length || BitConverter.ToUInt16(index,m.Index-2)!=m.Length ||
                    BitConverter.ToUInt16(index,m.Index-4)!=1)continue;
                int size=BitConverter.ToInt32(index,i),offset=BitConverter.ToInt32(index,i+4);
                if(size<0 || offset<20 || size>root-offset)throw new InvalidDataException("YRF-Skript außerhalb des Archivs.");
                file.Position=offset;
                string src=latin.GetString(reader.ReadBytes(size));
                bool main=m.Value=="main.ysc";
                if(main)mains++;
                string changed=Edit(src,main,ref points);
                if(changed==src)continue;
                file.Position=offset;
                file.Write(latin.GetBytes(changed),0,size);
            }
            if(mains!=1 || points==0)throw new InvalidDataException("Lichtquellen fehlen.");
            return points;
        }
    }
}
