using System;
using System.Windows.Forms;
using System.Reflection;
class Smoke {
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        using (var tray = new Tray())
        using (var timer = new Timer()) {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var icon = (NotifyIcon)typeof(Tray).GetField("tray",flags).GetValue(tray);
            typeof(Tray).GetMethod("Signal",flags).Invoke(tray,null);
            timer.Interval = 350;
            timer.Tick += delegate {
                icon.ContextMenuStrip.Items[1].PerformClick();
                Console.WriteLine(icon.Text);
                icon.ContextMenuStrip.Items[3].PerformClick();
            };
            timer.Start();
            Application.Run(tray);
        }
    }
}
