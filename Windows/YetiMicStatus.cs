using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[StructLayout(LayoutKind.Sequential, Pack=4)]
public struct Key { public Guid format; public uint id; }

[StructLayout(LayoutKind.Explicit, Size=24)]
struct Value {
    [FieldOffset(0)] public ushort type;
    [FieldOffset(8)] public IntPtr ptr;
}

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices {
    void EnumAudioEndpoints(int flow, uint states, out Endpoints list);
    void DefaultEndpoint();
    void Device();
    void Register(Events sink);
    void Unregister(Events sink);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoints {
    void Count(out uint count);
    void Item(uint index, out Endpoint device);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint {
    void Activate();
    void OpenPropertyStore(uint mode, out Properties store);
}
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Properties {
    void Count();
    void GetAt();
    void GetValue(ref Key key, out Value value);
}
[ComVisible(true), Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Events {
    void StateChanged(IntPtr id, uint state);
    void Added(IntPtr id);
    void Removed(IntPtr id);
    void DefaultChanged(int flow, int role, IntPtr id);
    void PropertyChanged(IntPtr id, Key key);
}
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public sealed class Listener : Events {
    readonly Action signal;
    public Listener(Action signal) { this.signal = signal; }
    public void StateChanged(IntPtr id, uint state) { signal(); }
    public void Added(IntPtr id) { signal(); }
    public void Removed(IntPtr id) { signal(); }
    public void DefaultChanged(int flow, int role, IntPtr id) { signal(); }
    public void PropertyChanged(IntPtr id, Key key) { signal(); }
}

enum Status { Missing, Connected, Unknown }
class Monitor : IDisposable {
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref Value v);
    Devices devices;
    Listener listener;
    public bool Listening { get; private set; }
    public Monitor(Action signal) { listener = new Listener(signal); }
    static string Name(Endpoint device) {
        Properties store;
        device.OpenPropertyStore(0, out store);
        try {
            Key key = new Key { format = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), id = 14 };
            Value value;
            store.GetValue(ref key, out value);
            try { return value.type == 31 ? Marshal.PtrToStringUni(value.ptr) : null; }
            finally { PropVariantClear(ref value); }
        } finally { Marshal.ReleaseComObject(store); }
    }
    public Status Read(bool verbose) {
        try {
            if (devices == null) {
                devices = (Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
                try { devices.Register(listener); Listening = true; }
                catch (COMException) { Listening = false; }
            }
            Endpoints list;
            devices.EnumAudioEndpoints(1, 1, out list); // eCapture, DEVICE_STATE_ACTIVE
            try {
                uint count;
                list.Count(out count);
                Status result = Status.Missing;
                for (uint i=0; i<count; ++i) {
                    Endpoint device;
                    list.Item(i, out device);
                    try {
                        string name = Name(device);
                        if (verbose) Console.WriteLine("Input: " + name);
                        if (String.IsNullOrEmpty(name)) result = Status.Unknown;
                        else if (name.IndexOf("Yeti", StringComparison.OrdinalIgnoreCase) >= 0) return Status.Connected;
                    } finally { Marshal.ReleaseComObject(device); }
                }
                return result;
            } finally { Marshal.ReleaseComObject(list); }
        } catch (Exception ex) {
            if (verbose) Console.WriteLine(ex);
            Dispose();
            return Status.Unknown;
        }
    }
    public void Dispose() {
        if (Listening) {
            try { devices.Unregister(listener); } catch (COMException) {}
            Listening = false;
        }
        if (devices != null) Marshal.ReleaseComObject(devices);
        devices = null;
    }
}

class Tray : ApplicationContext {
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    static Icon Draw(Status status) {
        using (var bitmap = new Bitmap(32, 32))
        using (var g = Graphics.FromImage(bitmap))
        using (var brush = new SolidBrush(status == Status.Connected ? Color.SpringGreen :
            status == Status.Missing ? Color.Orange : Color.Silver))
        using (var pen = new Pen(Color.FromArgb(25,29,35), 2.6f)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillEllipse(brush, 1,1,30,30);
            pen.StartCap = pen.EndCap = LineCap.Round;
            if (status == Status.Unknown) {
                g.DrawArc(pen, 11,7,10,10,190,260);
                g.DrawLine(pen,16,17,16,19);
                g.FillEllipse(Brushes.Black,14,22,4,4);
            } else {
                g.DrawLine(pen,16,9,16,15);
                g.DrawArc(pen,9,7,14,14,0,180);
                g.DrawLine(pen,16,21,16,25);
                g.DrawLine(pen,13,25,19,25);
                if (status == Status.Missing) g.DrawLine(pen,7,24,25,7);
            }
            IntPtr handle = bitmap.GetHicon();
            try { return (Icon)Icon.FromHandle(handle).Clone(); }
            finally { DestroyIcon(handle); }
        }
    }
    readonly Icon[] icons = { Draw(Status.Missing), Draw(Status.Connected), Draw(Status.Unknown) };
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly Timer timer = new Timer();
    readonly Control dispatcher = new Control();
    readonly Monitor monitor;
    int pending;
    public Tray() {
        dispatcher.CreateControl();
        monitor = new Monitor(Signal);
        menu.Items.Add("").Enabled = false;
        menu.Items.Add("Check now", null, delegate { Check(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit Yeti Mic Status", null, delegate { ExitThread(); });
        tray.ContextMenuStrip = menu;
        tray.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) menu.Show(Cursor.Position);
        };
        timer.Tick += delegate { Check(); };
        Check();
        tray.Visible = true;
        timer.Start();
    }
    void Signal() {
        if (System.Threading.Interlocked.Exchange(ref pending, 1) != 0) return;
        try {
            dispatcher.BeginInvoke(new Action(delegate {
                System.Threading.Interlocked.Exchange(ref pending, 0);
                Check();
            }));
        } catch (InvalidOperationException) {} // shutting down
    }
    void Check() {
        Status status = monitor.Read(false);
        timer.Interval = monitor.Listening && status != Status.Unknown ? 5000 : 1000;
        string label = status == Status.Connected ? "Recognized by this PC" :
            status == Status.Missing ? "Not detected" : "Unable to check";
        menu.Items[0].Text = label;
        tray.Text = "Yeti Mic Status - " + label;
        tray.Icon = icons[(int)status];
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            timer.Dispose();
            monitor.Dispose();
            dispatcher.Dispose();
            tray.Dispose();
            menu.Dispose();
            foreach (var icon in icons) icon.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread] static int Main(string[] args) {
        if (args.Length == 1 && args[0] == "--check") {
            using (var monitor = new Monitor(delegate {})) {
                Status status = monitor.Read(true);
                Console.WriteLine("Notifications: " + monitor.Listening + ", status: " + status);
                return status == Status.Unknown ? 1 : 0;
            }
        }
        bool first;
        using (var mutex = new System.Threading.Mutex(true, "Local\\YetiMicStatus.Windows", out first)) {
            if (!first) return 0;
            Application.EnableVisualStyles();
            using (var app = new Tray()) Application.Run(app);
        }
        return 0;
    }
}
