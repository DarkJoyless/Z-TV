using System;
using System.Runtime.InteropServices;

// Both processes share a taskbar group. The mirror stays independently shareable.
internal static class Taskbar
{
    internal const string AppId = "darkjoyless.ZTV";
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string value);
    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore properties);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message, IntPtr key, IntPtr data, uint options, uint timeout, out IntPtr result);
    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref Variant v);

    [StructLayout(LayoutKind.Sequential)]
    private struct Key { internal Guid format; internal uint id; }

    // Z TV targets x64, where a PROPVARIANT occupies 24 bytes.
    [StructLayout(LayoutKind.Explicit, Size=24)]
    private struct Variant
    {
        [FieldOffset(0)] internal ushort type;
        [FieldOffset(8)] internal IntPtr text;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index, out Key key);
        void GetValue(ref Key key, out Variant value);
        void SetValue(ref Key key, ref Variant value);
        void Commit();
    }

    internal static void Initialize()
    {
        SetCurrentProcessExplicitAppUserModelID(AppId);
    }

    // Reuse WPF's small and large icons for the lifetime of the controller.
    internal static bool Group(IntPtr controller, IntPtr mirror)
    {
        if (mirror == IntPtr.Zero) return false;
        for (int i=0; i<=1; i++)
        {
            IntPtr icon, unused;
            if (SendMessageTimeout(controller, 0x7F, (IntPtr)i, IntPtr.Zero, 2, 150, out icon) != IntPtr.Zero && icon != IntPtr.Zero)
                SendMessageTimeout(mirror, 0x80, (IntPtr)i, icon, 2, 150, out unused);
        }

        IPropertyStore store=null;
        Guid iid=typeof(IPropertyStore).GUID;
        var key=new Key { format=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), id=5 };
        try
        {
            if (SHGetPropertyStoreForWindow(mirror, ref iid, out store)<0) return false;
            var value=new Variant { type=31, text=Marshal.StringToCoTaskMemUni(AppId) };
            try { store.SetValue(ref key, ref value); }
            finally { PropVariantClear(ref value); }
            Variant actual;
            store.GetValue(ref key, out actual);
            try { return actual.type==31 && Marshal.PtrToStringUni(actual.text)==AppId; }
            finally { PropVariantClear(ref actual); }
        }
        catch (COMException) { return false; }
        finally { if (store!=null) Marshal.ReleaseComObject(store); }
    }
}
