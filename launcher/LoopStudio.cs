// Company-authored Windows launcher. Framework libraries only; no bundled runtime or packages.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    private const int Port = 4174;
    private const string Identity = "loop-studio-launcher-v1";
    private const string Address = "http://127.0.0.1:4174/";

    [STAThread]
    private static int Main(string[] args)
    {
        // Self-test runs without opening a browser or displaying windows.
        if (args.Length == 2 && args[0] == "--self-test")
        {
            try { SelfTest(); File.WriteAllText(args[1], "PASS: embedded assets, HTTP routes, query strings, HEAD, 404, 405 and host validation.\r\n"); return 0; }
            catch (Exception ex) { File.WriteAllText(args[1], "FAIL: " + ex.ToString()); return 1; }
        }
        if (args.Length != 0) return 2;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool created;
        using (Mutex mutex = new Mutex(true, @"Local\LoopStudioLauncherV1", out created))
        {
            if (!created)
            {
                try
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Address + "__loop");
                    request.Proxy = null;
                    request.Timeout = 2000;
                    request.ReadWriteTimeout = 2000;
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                    {
                        if (response.ContentLength != Identity.Length || reader.ReadToEnd() != Identity) throw new IOException("The existing server is not Loop Studio.");
                    }
                    OpenBrowser();
                    return 0;
                }
                catch (Exception ex) { ShowError("Loop Studio is already starting or its local port is unavailable. Try again in a moment.\n\n" + ex.Message); return 1; }
            }
            try
            {
                using (LocalServer server = new LocalServer(Port))
                using (TrayContext tray = new TrayContext())
                {
                    OpenBrowser();
                    Application.Run(tray);
                }
                return 0;
            }
            catch (Exception ex)
            {
                ShowError("Loop Studio could not start. Check that port 4174 is free and a default web browser is installed.\n\n" + ex.Message);
                return 1;
            }
            finally { mutex.ReleaseMutex(); }
        }
    }

    internal static void OpenBrowser() { Process.Start(new ProcessStartInfo(Address) { UseShellExecute = true }); }
    private static void ShowError(string text) { MessageBox.Show(text, "Loop Studio", MessageBoxButtons.OK, MessageBoxIcon.Error); }

    private sealed class TrayContext : ApplicationContext
    {
        private readonly NotifyIcon icon;
        private readonly ContextMenuStrip menu;
        public TrayContext()
        {
            menu = new ContextMenuStrip();
            menu.Items.Add("Open Loop Studio", null, delegate { try { OpenBrowser(); } catch (Exception ex) { ShowError(ex.Message); } });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quit Loop Studio", null, delegate { ExitThread(); });
            icon = new NotifyIcon { Icon = SystemIcons.Application, Text = "Loop Studio - right-click to open or quit", ContextMenuStrip = menu, Visible = true };
            icon.DoubleClick += delegate { try { OpenBrowser(); } catch (Exception ex) { ShowError(ex.Message); } };
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { icon.Visible = false; icon.Dispose(); menu.Dispose(); }
            base.Dispose(disposing);
        }
    }

    private sealed class Asset
    {
        internal byte[] Bytes;
        internal string ContentType;
        internal Asset(byte[] bytes, string contentType) { Bytes = bytes; ContentType = contentType; }
    }

    private sealed class LocalServer : IDisposable
    {
        private readonly TcpListener listener;
        private readonly Thread thread;
        private readonly Dictionary<string, Asset> assets = new Dictionary<string, Asset>(StringComparer.Ordinal);
        private readonly SemaphoreSlim slots = new SemaphoreSlim(8, 8);
        private volatile bool stopping;
        internal int ListeningPort { get { return ((IPEndPoint)listener.LocalEndpoint).Port; } }

        internal LocalServer(int port)
        {
            AddAsset("/index.html", "Loop.index.html", "text/html; charset=utf-8");
            AddAsset("/app.js", "Loop.app.js", "text/javascript; charset=utf-8");
            AddAsset("/styles.css", "Loop.styles.css", "text/css; charset=utf-8");
            assets["/"] = assets["/index.html"];
            assets["/__loop"] = new Asset(Encoding.UTF8.GetBytes(Identity), "text/plain; charset=utf-8");
            listener = new TcpListener(IPAddress.Loopback, port);
            listener.Server.ExclusiveAddressUse = true;
            listener.Start(16);
            thread = new Thread(Accept) { IsBackground = true, Name = "Loop local HTTP server" };
            thread.Start();
        }

        private void AddAsset(string route, string resource, string type)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            {
                if (stream == null) throw new IOException("Missing embedded app file: " + resource);
                using (MemoryStream buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    if (buffer.Length == 0) throw new IOException("Empty app file: " + resource);
                    assets[route] = new Asset(buffer.ToArray(), type);
                }
            }
        }

        private void Accept()
        {
            while (!stopping)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch (SocketException) { if (stopping) return; continue; }
                catch (ObjectDisposedException) { return; }
                if (!slots.Wait(0)) { client.Close(); continue; }
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try { Serve(client); }
                    catch (IOException) { }
                    catch (SocketException) { }
                    catch (ObjectDisposedException) { }
                    finally { client.Close(); slots.Release(); }
                });
            }
        }

        private void Serve(TcpClient client)
        {
            client.ReceiveTimeout = 3000;
            client.SendTimeout = 3000;
            using (NetworkStream stream = client.GetStream())
            {
                StringBuilder request = new StringBuilder();
                Stopwatch deadline = Stopwatch.StartNew();
                while (request.Length < 8192 && deadline.ElapsedMilliseconds < 5000)
                {
                    int value = stream.ReadByte();
                    if (value == -1) return;
                    request.Append((char)value);
                    int n = request.Length;
                    if (n >= 4 && request[n-4] == '\r' && request[n-3] == '\n' && request[n-2] == '\r' && request[n-1] == '\n') break;
                }
                if (!request.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal)) { Respond(stream, 400, "Bad Request", null, false); return; }
                string[] lines = request.ToString().Split(new string[] { "\r\n" }, StringSplitOptions.None);
                string[] first = lines[0].Split(' ');
                if (first.Length != 3 || (first[2] != "HTTP/1.1" && first[2] != "HTTP/1.0")) { Respond(stream, 400, "Bad Request", null, false); return; }
                string host = null;
                for (int i=1; i<lines.Length; i++)
                {
                    if (lines[i].StartsWith("Host:", StringComparison.OrdinalIgnoreCase))
                    {
                        if (host != null) { Respond(stream, 400, "Bad Request", null, false); return; }
                        host = lines[i].Substring(5).Trim();
                    }
                }
                string suffix = ":" + ListeningPort;
                if (host != "127.0.0.1" + suffix && host != "localhost" + suffix) { Respond(stream, 403, "Forbidden", null, false); return; }
                bool head = first[0] == "HEAD";
                if (first[0] != "GET" && !head) { Respond(stream, 405, "Method Not Allowed", null, false); return; }
                string route = first[1].Split('?')[0];
                Asset asset;
                if (!assets.TryGetValue(route, out asset)) { Respond(stream, 404, "Not Found", null, head); return; }
                Respond(stream, 200, "OK", asset, head);
            }
        }

        private static void Respond(Stream stream, int code, string message, Asset asset, bool head)
        {
            byte[] body = asset == null ? Encoding.UTF8.GetBytes(message) : asset.Bytes;
            string headers = "HTTP/1.1 " + code + " " + message + "\r\nContent-Type: " + (asset == null ? "text/plain; charset=utf-8" : asset.ContentType)
                + "\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer\r\nX-Frame-Options: DENY\r\n"
                + (code == 405 ? "Allow: GET, HEAD\r\n" : "") + "\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(headers);
            stream.Write(headerBytes, 0, headerBytes.Length);
            if (!head) stream.Write(body, 0, body.Length);
        }

        public void Dispose() { stopping = true; listener.Stop(); thread.Join(1000); }
    }

    private static void SelfTest()
    {
        using (LocalServer server = new LocalServer(0))
        {
            string address = "http://127.0.0.1:" + server.ListeningPort;
            using (WebClient client = new WebClient())
            {
                client.Proxy = null;
                if (!client.DownloadString(address + "/").Contains("Knitwear studio")) throw new Exception("HTML missing");
                if (!client.DownloadString(address + "/app.js?v=1").Contains("loop-project-v1")) throw new Exception("JavaScript missing");
                if (!client.DownloadString(address + "/styles.css").Contains(":root")) throw new Exception("CSS missing");
                if (client.DownloadString(address + "/__loop") != Identity) throw new Exception("Identity mismatch");
                try { client.DownloadString(address + "/README.md"); throw new Exception("Unexpected file access"); }
                catch (WebException ex) { using (HttpWebResponse response = (HttpWebResponse)ex.Response) { if (response == null || response.StatusCode != HttpStatusCode.NotFound) throw; } }
            }
            HttpWebRequest head = (HttpWebRequest)WebRequest.Create(address + "/app.js");
            head.Proxy = null; head.Method = "HEAD";
            using (HttpWebResponse response = (HttpWebResponse)head.GetResponse()) { if (response.ContentLength <= 0 || response.GetResponseStream().ReadByte() != -1) throw new Exception("HEAD failed"); }
            CheckRaw(server.ListeningPort, "POST / HTTP/1.1\r\nHost: 127.0.0.1:" + server.ListeningPort + "\r\nContent-Length: 0\r\n\r\n", "HTTP/1.1 405");
            CheckRaw(server.ListeningPort, "GET / HTTP/1.1\r\nHost: example.com\r\n\r\n", "HTTP/1.1 403");
        }
    }

    private static void CheckRaw(int port, string request, string expected)
    {
        using (TcpClient client = new TcpClient("127.0.0.1", port))
        {
            client.ReceiveTimeout = 5000;
            using (NetworkStream stream = client.GetStream())
            {
                byte[] data = Encoding.ASCII.GetBytes(request);
                stream.Write(data, 0, data.Length);
                using (StreamReader reader = new StreamReader(stream)) { if (!reader.ReadLine().StartsWith(expected, StringComparison.Ordinal)) throw new Exception("Expected " + expected); }
            }
        }
    }
}
