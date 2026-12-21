using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Only owns the handle returned by Process.Start. Never reacquire a process by PID.
internal sealed class GameSession : IDisposable {
    internal const int GraceMs=60000;
    readonly Process game;
    readonly Stopwatch clock=Stopwatch.StartNew();
    IntPtr lastWindow;
    readonly WindowHistory history=new WindowHistory();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window,out uint processId);

    delegate bool WindowVisitor(IntPtr hwnd,IntPtr data);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool EnumWindows(WindowVisitor visitor,IntPtr data);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr hwnd);
    static bool IsPresent(IntPtr window){
        return IsWindowVisible(window) || IsIconic(window);
    }
    internal sealed class WindowHistory {
        bool seen;
        long missingSince=-1;
        public void Reset(){missingSince=-1;}
        public bool Ready(bool present,long now,long graceMs) {
            if(present){seen=true;missingSince=-1;return false;}
            if(!seen)return false;
            if(missingSince<0)missingSince=now;
            return now-missingSince>=graceMs;
        }
    }

    public GameSession(ProcessStartInfo start) {
        game=Process.Start(start);
        if(game==null)throw new InvalidOperationException("Spielprozess konnte nicht gestartet werden.");
    }
    public bool SawWindow {get {return lastWindow!=IntPtr.Zero;}}
    public bool Exited { get {return game.HasExited;} }
    public int Id {get {return game.Id;}}
    public bool Orphaned(long graceMs) {
        if(Exited)return false;
        uint owner;
        bool present=lastWindow!=IntPtr.Zero && IsPresent(lastWindow) && GetWindowThreadProcessId(lastWindow,out owner)!=0 && owner==(uint)game.Id;
        if(!present){
            bool complete=EnumWindows((window,data)=>{
                uint id;
                if(IsPresent(window) && GetWindowThreadProcessId(window,out id)!=0 && id==(uint)game.Id){
                    lastWindow=window;present=true;return false;
                }
                return true;
            },IntPtr.Zero);
            if(!complete && !present){
                history.Reset();
                return false;
            }
        }
        return history.Ready(present,clock.ElapsedMilliseconds,graceMs) && !Exited;
    }
    public bool StopIfOrphaned(long graceMs) {
        if(!Orphaned(graceMs))return false;
        try {game.Kill();}
        catch(InvalidOperationException){if(!Exited)throw;}
        return true;
    }
    public void Dispose(){game.Dispose();}
}
