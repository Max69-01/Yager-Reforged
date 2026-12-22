using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

// Only a capture item for the HWND of the child process. No desktop fallback.
internal static class FrameCapture {
    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItemFactory {
        [PreserveSig] int CreateForWindow(IntPtr hwnd,ref Guid iid,out IntPtr item);
    }
    [DllImport("combase.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int WindowsCreateString(string name,int length,out IntPtr str);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr str);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr str,ref Guid iid,out IntPtr factory);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter,int driver,IntPtr software,uint flags,IntPtr levels,uint count,uint sdk,out IntPtr device,out int level,out IntPtr context);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi,out IntPtr device);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle,out uint pid);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    static void Check(int hr){Marshal.ThrowExceptionForHR(hr);}
    static void Release(IntPtr p){if(p!=IntPtr.Zero)Marshal.Release(p);}
    static GraphicsCaptureItem Window(IntPtr hwnd) {
        IntPtr str=IntPtr.Zero,raw=IntPtr.Zero,item=IntPtr.Zero;
        try {
            string name="Windows.Graphics.Capture.GraphicsCaptureItem";
            Check(WindowsCreateString(name,name.Length,out str));
            Guid factory=typeof(IItemFactory).GUID, id=new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
            Check(RoGetActivationFactory(str,ref factory,out raw));
            Check(((IItemFactory)Marshal.GetObjectForIUnknown(raw)).CreateForWindow(hwnd,ref id,out item));
            return (GraphicsCaptureItem)Marshal.GetObjectForIUnknown(item);
        } finally {Release(item);Release(raw);WindowsDeleteString(str);}
    }
    static IDirect3DDevice Device(){
        IntPtr device=IntPtr.Zero,ctx=IntPtr.Zero,dxgi=IntPtr.Zero,obj=IntPtr.Zero;
        try{
            int level;
            Check(D3D11CreateDevice(IntPtr.Zero,1,IntPtr.Zero,32,IntPtr.Zero,0,7,out device,out level,out ctx));
            Guid id=new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
            Check(Marshal.QueryInterface(device,ref id,out dxgi));
            Check(CreateDirect3D11DeviceFromDXGIDevice(dxgi,out obj));
            return (IDirect3DDevice)Marshal.GetObjectForIUnknown(obj);
        }finally{ Release(obj);Release(dxgi);Release(ctx);Release(device); }
    }
    static void AssertOwner(Process game,IntPtr hwnd){
        uint pid;
        if(game.HasExited||hwnd==IntPtr.Zero||GetWindowThreadProcessId(hwnd,out pid)==0||pid!=game.Id||IsIconic(hwnd))
            throw new IOException("Kein aktives Spielfenster.");
    }
    internal static void Save(Process game,string file) {
        if(!GraphicsCaptureSession.IsSupported())throw new IOException("Fensteraufnahme nicht verfügbar.");
        game.Refresh();
        var hwnd=game.MainWindowHandle;
        AssertOwner(game,hwnd);
        var item=Window(hwnd);
        var size=item.Size;
        if(size.Width<640||size.Height<480||size.Width>8192||size.Height>8192)throw new IOException("Unerwartete Fenstergröße.");
        using(var d=Device())
        using(var pool=Direct3D11CaptureFramePool.CreateFreeThreaded(d,DirectXPixelFormat.B8G8R8A8UIntNormalized,2,size))
        using(var session=pool.CreateCaptureSession(item)){
            session.IsCursorCaptureEnabled=false;
            session.StartCapture();
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<3500){
                Thread.Sleep(20);
                using(var frame=pool.TryGetNextFrame()){
                    if(frame==null)continue;
                    AssertOwner(game,hwnd);
                    if(frame.ContentSize.Width!=size.Width||frame.ContentSize.Height!=size.Height)throw new IOException("Fenstergröße wechselte während der Aufnahme.");
                    var op=SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
                    var info=(Windows.Foundation.IAsyncInfo)op;
                    while(info.Status==Windows.Foundation.AsyncStatus.Started){
                        if(timer.ElapsedMilliseconds>5000){info.Cancel();throw new TimeoutException("GPU-Lesefehler");}
                        Thread.Sleep(5);
                    }
                    using(var bitmap=op.GetResults()){
                        int width=bitmap.PixelWidth,height=bitmap.PixelHeight;
                        var buf=new Windows.Storage.Streams.Buffer((uint)(width*height*4));
                        bitmap.CopyToBuffer(buf);
                        byte[] pixels=new byte[buf.Length];
                        using(var reader=DataReader.FromBuffer(buf))reader.ReadBytes(pixels);
                        Write(file,width,height,pixels);
                        return;
                    }
                }
            }
            throw new TimeoutException("Kein Bild vom Spielfenster.");
        }
    }
    internal static void Write(string file,int w,int h,byte[] pixels){
        if(pixels.Length!=checked(w*h*4))throw new InvalidDataException("Bildgröße ungültig");
        int lo=255,hi=0;
        for(int i=0;i<pixels.Length;i+=4){
            int v=(pixels[i]+pixels[i+1]+pixels[i+2])/3;
            lo=Math.Min(lo,v);hi=Math.Max(hi,v);
        }
        if(hi-lo<5)throw new InvalidDataException("Einfarbiges Bild verworfen.");
        using(var bmp=new System.Drawing.Bitmap(w,h,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
            var lockData=bmp.LockBits(new System.Drawing.Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.WriteOnly,bmp.PixelFormat);
            try{Marshal.Copy(pixels,0,lockData.Scan0,pixels.Length);}finally{bmp.UnlockBits(lockData);}
            bmp.Save(file,System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
