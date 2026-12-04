// Shows your Windows "child desktop" (a second desktop of your own account) in a window.
// It uses the Remote Desktop control that comes with Windows, connected to the child session.
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ChildDesktop
{
    // Extra settings of the Remote Desktop control; "ConnectToChildSession" is one of them.
    [ComImport, Guid("302D8188-0052-4807-806A-362B628F9AC5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMsRdpExtendedSettings
    {
        void SetProperty([MarshalAs(UnmanagedType.BStr)] string name, [In] ref object value);
        object GetProperty([MarshalAs(UnmanagedType.BStr)] string name);
    }

    // The two Remote Desktop control events used here.
    [ComImport, Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IMsTscAxEvents
    {
        [DispId(3)] void OnLoginComplete();
        [DispId(4)] void OnDisconnected(int discReason);
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class RdpEvents : IMsTscAxEvents
    {
        readonly Viewer viewer;
        public RdpEvents(Viewer viewer) { this.viewer = viewer; }
        public void OnLoginComplete() { viewer.OnSignedIn(); }
        public void OnDisconnected(int discReason) { viewer.OnClosed(discReason); }
    }

    // The Remote Desktop control (MsRdpClient9NotSafeForScripting, part of Windows 8.1, 10 and 11).
    public class RdpControl : AxHost
    {
        ConnectionPointCookie events;
        readonly Viewer viewer;
        public RdpControl(Viewer viewer) : base("8b918b82-7985-4c24-89df-c33ad2bbfbcd") { this.viewer = viewer; }
        public object Client { get { return GetOcx(); } }
        protected override void CreateSink() { events = new ConnectionPointCookie(GetOcx(), new RdpEvents(viewer), typeof(IMsTscAxEvents)); }
        protected override void DetachSink() { if (events != null) { events.Disconnect(); events = null; } }
    }

    public class Viewer : Form
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        readonly RdpControl rdp;
        readonly int width, height;
        bool closing, ended;
        public Action<string> Log = delegate { };
        public bool AskBeforeClosing = true;

        public static void UseSharpPixels() { SetProcessDPIAware(); }

        public Viewer(int width, int height)
        {
            this.width = width;
            this.height = height;
            Text = "Child desktop";
            ClientSize = new System.Drawing.Size(width / 2, height / 2);
            rdp = new RdpControl(this);
            ((System.ComponentModel.ISupportInitialize)rdp).BeginInit();
            rdp.Dock = DockStyle.Fill;
            Controls.Add(rdp);
            ((System.ComponentModel.ISupportInitialize)rdp).EndInit();
            Shown += delegate { Connect(); };
            FormClosing += (sender, e) =>
            {
                if (AskBeforeClosing && !ended && IsConnected() && MessageBox.Show(this,
                        "Closing this window disconnects the child desktop.\nGames running in it can close or crash.\n\nClose anyway?",
                        "Child desktop", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                closing = true;
            };
        }

        // Every setting, without connecting yet.
        public void Prepare()
        {
            dynamic client = rdp.Client;
            client.Server = "localhost";
            client.UserName = Environment.UserName;  // the child desktop is always your own account
            client.Domain = Environment.UserDomainName;
            client.DesktopWidth = width;
            client.DesktopHeight = height;
            client.ColorDepth = 32;
            client.FullScreen = false;
            client.AdvancedSettings9.ContainerHandledFullScreen = true;  // full-screen requests are ignored
            client.AdvancedSettings9.SmartSizing = true;  // resize the window freely; the desktop keeps its size
            client.AdvancedSettings9.GrabFocusOnConnect = false;
            client.AdvancedSettings9.EnableAutoReconnect = false;
            client.AdvancedSettings9.EnableCredSspSupport = true;
            object yes = true;  // connect to your own child desktop, never to another PC
            ((IMsRdpExtendedSettings)rdp.Client).SetProperty("ConnectToChildSession", ref yes);
        }

        void Connect()
        {
            try
            {
                Prepare();
                Log("connecting");
                dynamic client = rdp.Client;
                client.Connect();
            }
            catch (Exception e)
            {
                MessageBox.Show(this, "Could not open the child desktop:\n" + e.Message +
                    "\n\nIt needs Windows 10 or 11 Pro, Enterprise or Education, and '1 - Setup (run once)'.", "Child desktop");
                Close();
            }
        }

        bool IsConnected()
        {
            try { dynamic client = rdp.Client; return (int)client.Connected == 1; }
            catch (Exception) { return false; }
        }

        public void OnSignedIn() { Log("signed in"); }

        public void OnClosed(int reason)
        {
            Log("disconnected, reason " + reason);
            ended = true;
            if (closing || IsDisposed) return;
            // 1 = closed here, 2 = disconnected or signed out inside, 3 = by Windows: all normal.
            if (reason > 3)
            {
                string why = "code " + reason;
                try { dynamic client = rdp.Client; why = client.GetErrorDescription((uint)reason, (uint)client.ExtendedDisconnectReason); }
                catch (Exception) { }
                MessageBox.Show(this, "The child desktop closed: " + why +
                    "\n\nIf this is the first time, run '1 - Setup (run once)' first.", "Child desktop");
            }
            BeginInvoke(new Action(Close));
        }
    }
}
