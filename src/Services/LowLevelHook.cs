using System.Runtime.InteropServices;

namespace MemoLex.Services;

// A system-wide low-level keyboard or mouse hook on its own thread with its own message loop.
// Windows calls a low-level hook on the thread that installed it, and every keystroke or click in the whole system waits
// for it. On the UI thread that meant: a busy UI (laying out a long translation, waiting inside COM or an input method)
// held up all typing and clicking, and the callback could re-enter the UI thread in the middle of such a call.
// The handler runs on the hook thread: it must not touch WPF objects, only read the event and post work to the UI.
internal sealed class LowLevelHook : IDisposable
{
    public const int Keyboard=13, Mouse=14;
    private readonly HookProc _callback;
    private readonly Action<IntPtr,IntPtr> _handler;
    private readonly Thread _thread;
    private IntPtr _hook;
    private uint _threadId;
    public LowLevelHook(int kind,Action<IntPtr,IntPtr> handler,string name)
    {
        _handler=handler;_callback=Handle;
        using var started=new ManualResetEventSlim();
        var error=0;
        _thread=new Thread(()=>
        {
            _threadId=GetCurrentThreadId();
            PeekMessage(out _,IntPtr.Zero,0,0,0); // make sure this thread has a message queue before anyone posts to it
            _hook=SetWindowsHookEx(kind,_callback,GetModuleHandle(null),0);
            if(_hook==IntPtr.Zero)error=Marshal.GetLastWin32Error();
            started.Set();
            if(_hook==IntPtr.Zero)return;
            try{while(GetMessage(out var message,IntPtr.Zero,0,0)>0){TranslateMessage(ref message);DispatchMessage(ref message);}}
            finally{UnhookWindowsHookEx(_hook);_hook=IntPtr.Zero;}
        }){IsBackground=true,Name=name};
        _thread.Start();
        started.Wait();
        if(_hook==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(error);
    }
    private IntPtr Handle(int code,IntPtr message,IntPtr pointer)
    {
        if(code>=0)
        {
            try{_handler(message,pointer);}
            catch{ } // never let an exception escape into the system's hook chain
        }
        return CallNextHookEx(_hook,code,message,pointer);
    }
    public void Dispose()
    {
        if(_threadId==0||!_thread.IsAlive)return;
        PostThreadMessage(_threadId,0x0012,IntPtr.Zero,IntPtr.Zero); // WM_QUIT ends the loop, which removes the hook
        _thread.Join(2000);
    }
    [StructLayout(LayoutKind.Sequential)]private struct NativeMessage{public IntPtr Window;public uint Message;public IntPtr WParam,LParam;public uint Time;public int X,Y;public uint Private;}
    private delegate IntPtr HookProc(int code,IntPtr message,IntPtr pointer);
    [DllImport("user32.dll",SetLastError=true)]private static extern IntPtr SetWindowsHookEx(int hook,HookProc callback,IntPtr module,uint thread);
    [DllImport("user32.dll")]private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]private static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr pointer);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("kernel32.dll")]private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")]private static extern int GetMessage(out NativeMessage message,IntPtr window,uint min,uint max);
    [DllImport("user32.dll")]private static extern bool PeekMessage(out NativeMessage message,IntPtr window,uint min,uint max,uint remove);
    [DllImport("user32.dll")]private static extern bool TranslateMessage(ref NativeMessage message);
    [DllImport("user32.dll")]private static extern IntPtr DispatchMessage(ref NativeMessage message);
    [DllImport("user32.dll")]private static extern bool PostThreadMessage(uint thread,uint message,IntPtr wParam,IntPtr lParam);
}
