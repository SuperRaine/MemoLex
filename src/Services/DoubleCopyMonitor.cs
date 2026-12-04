using System.Runtime.InteropServices;
using MemoLex.Core;

namespace MemoLex.Services;

// Passes all keystrokes through unchanged. Content is read by the UI only after a double copy.
// The hook lives on its own thread (see LowLevelHook); the signal is handed to the UI, which reads the clipboard.
internal sealed class DoubleCopyMonitor : IDisposable
{
    private readonly DoubleCopyDetector _detector=new();
    private readonly Action<DoubleCopySignal> _copied;
    private readonly LowLevelHook _hook;
    public DoubleCopyMonitor(Action<DoubleCopySignal> copied)
    {
        _copied=copied;
        _hook=new LowLevelHook(LowLevelHook.Keyboard,Handle,"MemoLex double-copy hook");
    }
    private void Handle(IntPtr message,IntPtr pointer)
    {
        var key=Marshal.PtrToStructure<KeyboardData>(pointer);
        var down=message.ToInt32() is 0x100 or 0x104;
        // C is the current event; modifier states refer to earlier key events.
        var signal=_detector.Key((int)key.Key,down,(GetAsyncKeyState(0x11)&0x8000)!=0,
            (GetAsyncKeyState(0x12)&0x8000)!=0||(GetAsyncKeyState(0x5B)&0x8000)!=0||(GetAsyncKeyState(0x5C)&0x8000)!=0||(GetAsyncKeyState(0x10)&0x8000)!=0,
            (key.Flags&0x10)!=0,Environment.TickCount64,GetClipboardSequenceNumber(),GetForegroundWindow());
        if(signal!=null)_copied(signal);
    }
    public void Dispose()=>_hook.Dispose();
    [StructLayout(LayoutKind.Sequential)]private struct KeyboardData{public uint Key,Scan,Flags,Time;public UIntPtr Extra;}
    [DllImport("user32.dll")]private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]internal static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")]internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]internal static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
}
