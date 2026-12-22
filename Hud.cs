using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Linq;

// Experimental, only used on a fresh copy inside the installer's staging folder.
internal static class Hud {
    const int Width=2048,Height=1024;
    internal const long ExtraBytes=23L*(128+Width*Height*4);
    const int Size=128+512*256*4;
    static readonly string[] Names={"sagittarius","dachgun","bomber"};
    static readonly string[] Digests={
        "2466ABE4CA8B63A8AFB47E790DC3DBFA66D04319A2F68D95CF9AB878B45421D7",
        "2C50AB31FFD3965AD37EB91790FDDFE1D47E583F2910246371CA79E4BACA4DA0",
        "10491B4E67C6AEF9451F2E3C43AAA4ED95E88FD7E3BBA45877D9079637BD2E3A"};
    static void Require(bool ok) {
        if(!ok)throw new InvalidDataException("HUD-Test benötigt unveränderte Missionsarchive der unterstützten Ausgabe 5.24.");
    }
    static void Put(byte[] bytes,int at,int number) {
        Buffer.BlockCopy(BitConverter.GetBytes(number),0,bytes,at,4);
    }
    internal static byte[] Upscale2K(byte[] src) {
        Require(src.Length==Size && Encoding.ASCII.GetString(src,0,4)=="DDS " &&
            BitConverter.ToInt32(src,12)==256 && BitConverter.ToInt32(src,16)==512 &&
            BitConverter.ToInt32(src,88)==32);
        var dst=new byte[128+Width*Height*4];
        Buffer.BlockCopy(src,0,dst,0,128);
        Put(dst,12,Height);Put(dst,16,Width);Put(dst,20,dst.Length-128);
        const PixelFormat fmt=PixelFormat.Format32bppArgb;
        using(var input=new Bitmap(512,256,fmt))
        using(var output=new Bitmap(Width,Height,fmt))
        using(var attr=new ImageAttributes()) {
            var data=input.LockBits(new Rectangle(0,0,512,256),ImageLockMode.WriteOnly,fmt);
            try {Marshal.Copy(src,128,data.Scan0,Size-128);} finally {input.UnlockBits(data);}
            var rect=new Rectangle(0,0,Width,Height);
            using(var g=Graphics.FromImage(output)) {
                g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(input,rect,0,0,512,256,GraphicsUnit.Pixel,attr);
            }
            data=output.LockBits(rect,ImageLockMode.ReadOnly,fmt);
            try {Marshal.Copy(data.Scan0,dst,128,dst.Length-128);} finally {output.UnlockBits(data);}
        }
        Sharpen(dst);
        return dst;
    }
    // Local contrast correction bounded by the four neighbours. Preserve solid
    // and transparent alpha. Avoid mixing hidden RGB into visible edges.
    static void Sharpen(byte[] dst) {
        byte[] src=(byte[])dst.Clone();
        const int stride=Width*4;
        for(int y=1;y<Height-1;y++) for(int x=1;x<Width-1;x++){
            int p=128+y*stride+x*4;
            if(src[p+3]==0)continue;
            bool opaque=src[p+3]==255 && src[p-1]==255 && src[p+7]==255 &&
                src[p-stride+3]==255 && src[p+stride+3]==255;
            for(int i=opaque?p:p+3;i<=p+3;i++){
                int v=src[i],a=src[i-4],b=src[i+4],c=src[i-stride],d=src[i+stride];
                int low=Math.Min(v,Math.Min(Math.Min(a,b),Math.Min(c,d)));
                int high=Math.Max(v,Math.Max(Math.Max(a,b),Math.Max(c,d)));
                int delta=Math.Max(-16,Math.Min(16,(4*v-a-b-c-d)/6));
                dst[i]=(byte)Math.Max(low,Math.Min(high,v+delta));
            }
        }
    }
    // Preserve all old data offsets. Insert the new DDS payloads before ROOT
    // and redirect only the matching entries in the relocated directory.
    internal static int ProcessCopy(string file,byte[][] cache) {
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        using(var r=new BinaryReader(stream))
        using(var sha=SHA256.Create()) {
            Require(Encoding.ASCII.GetString(r.ReadBytes(6))=="YRSFW\0");
            stream.Position=13;
            int root=r.ReadInt32();
            Require(root>=20 && stream.Length>root+12L && stream.Length-root<=4194304);
            stream.Position=root;
            var index=r.ReadBytes((int)(stream.Length-root));
            string text=Encoding.ASCII.GetString(index);
            Require(BitConverter.ToInt32(index,0)==0x40000 && text.Substring(4,4)=="ROOT");
            int next=root,count=0;
            int[] offsets=new int[Names.Length];
            for(int k=0;k<Names.Length;k++){
                string name="otx_display_"+Names[k]+"_hud.dds";
                int pos=text.IndexOf(name,StringComparison.Ordinal);
                if(pos<0)continue;
                int entry=pos+name.Length;
                Require(pos>=4 && entry+8<=index.Length && text.LastIndexOf(name,StringComparison.Ordinal)==pos &&
                    BitConverter.ToUInt16(index,pos-4)==1 && BitConverter.ToUInt16(index,pos-2)==name.Length &&
                    BitConverter.ToInt32(index,entry)==Size);
                int start=BitConverter.ToInt32(index,entry+4);
                Require(start>=20 && start<=root-Size);
                stream.Position=start;
                var src=r.ReadBytes(Size);
                Require(BitConverter.ToString(sha.ComputeHash(src)).Replace("-","")==Digests[k]);
                if(cache[k]==null)cache[k]=Upscale2K(src);
                offsets[k]=next;
                Put(index,entry,cache[k].Length);Put(index,entry+4,next);
                next=checked(next+cache[k].Length);
                count++;
            }
            Require(count>0);
            stream.Position=root;
            for(int k=0;k<Names.Length;k++)if(offsets[k]!=0)stream.Write(cache[k],0,cache[k].Length);
            stream.Write(index,0,index.Length);
            stream.Position=13;stream.Write(BitConverter.GetBytes(next),0,4);
            stream.Flush();
            stream.Position=13;Require(r.ReadInt32()==next);
            stream.Position=next;Require(r.ReadBytes(index.Length).SequenceEqual(index));
            for(int k=0;k<Names.Length;k++)if(offsets[k]!=0){
                stream.Position=offsets[k];
                Require(r.ReadBytes(cache[k].Length).SequenceEqual(cache[k]));
            }
            return count;
        }
    }
    internal static int PrepareStagedCopy(string data,Action<string> progress) {
        var missions=Directory.GetFiles(data,"mission*.yrf");
        Require(missions.Length==22);
        var cache=new byte[Names.Length][];
        int count=0,i=0;
        foreach(var file in missions) {
            progress("HUD-Texturen skalieren und prüfen · "+(++i)+" / "+missions.Length);
            count+=ProcessCopy(file,cache);
        }
        Require(count==23 && cache.All(c=>c!=null));
        return count;
    }
}
