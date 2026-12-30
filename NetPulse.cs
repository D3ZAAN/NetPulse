using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetPulse
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(15, 23, 42);
        public static readonly Color Sidebar = Color.FromArgb(11, 17, 32);
        public static readonly Color Card = Color.FromArgb(30, 41, 59);
        public static readonly Color CardAlt = Color.FromArgb(39, 52, 73);
        public static readonly Color Border = Color.FromArgb(51, 65, 85);
        public static readonly Color Accent = Color.FromArgb(56, 189, 248);
        public static readonly Color Success = Color.FromArgb(34, 197, 94);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);
        public static readonly Color Danger = Color.FromArgb(239, 68, 68);
        public static readonly Color TextPrimary = Color.FromArgb(248, 250, 252);
        public static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
        public static readonly Color ConsoleBg = Color.FromArgb(8, 12, 24);
    }

    public enum CheckStatus { Info, Pass, Warn, Fail }

    public class CheckResult
    {
        public string Category { get; set; }
        public string Name { get; set; }
        public CheckStatus Status { get; set; }
        public string Metric { get; set; }
        public string Summary { get; set; }
        public string Details { get; set; }
        public string FixKey { get; set; }
    }

    public class TracerouteHop
    {
        public int Hop { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public long RttMs { get; set; }
    }

    public class WifiNetwork
    {
        public string Ssid { get; set; }
        public string Signal { get; set; }
        public string Auth { get; set; }
        public string Channel { get; set; }
        public string Radio { get; set; }
    }

    public class PingStats
    {
        public int Sent { get; set; }
        public int Received { get; set; }
        public double LossPercent { get; set; }
        public double AvgMs { get; set; }
        public long MinMs { get; set; }
        public long MaxMs { get; set; }
        public double JitterMs { get; set; }
    }

    public class NetworkSnapshot
    {
        public DateTime Timestamp { get; set; }
        public int HealthScore { get; set; }
        public string HealthLabel { get; set; }

        public string AdapterName { get; set; }
        public string AdapterDesc { get; set; }
        public string AdapterType { get; set; }
        public string LinkSpeed { get; set; }
        public string MacAddress { get; set; }
        public string LocalIp { get; set; }
        public string SubnetMask { get; set; }
        public string Gateway { get; set; }
        public string DhcpServer { get; set; }
        public string DnsServers { get; set; }
        public bool IsApipa { get; set; }

        public string WifiSsid { get; set; }
        public string WifiSignal { get; set; }
        public string WifiChannel { get; set; }
        public string WifiRadio { get; set; }

        public string RouterUrl { get; set; }
        public string RouterModel { get; set; }
        public string RouterPortsOpen { get; set; }
        public string RouterTitle { get; set; }
        public bool RouterWebReachable { get; set; }

        public double RouterAvgMs { get; set; }
        public double RouterLossPct { get; set; }
        public double RouterJitterMs { get; set; }
        public double InternetAvgMs { get; set; }
        public double InternetLossPct { get; set; }
        public double InternetJitterMs { get; set; }
        public double DnsTimeMs { get; set; }

        public bool CaptivePortalDetected { get; set; }
        public string CaptivePortalUrl { get; set; }

        public bool ProxyEnabled { get; set; }
        public string ProxyServer { get; set; }
        public string WinHttpProxy { get; set; }

        public string PublicIp { get; set; }
        public string Isp { get; set; }

        public List<CheckResult> Checks { get; set; }
        public List<string> Issues { get; set; }
        public List<string> Recommendations { get; set; }
        public List<string> FixesApplied { get; set; }
        public List<TracerouteHop> TracerouteHops { get; set; }

        public NetworkSnapshot()
        {
            Timestamp = DateTime.Now;
            HealthLabel = "Not Scanned";
            AdapterName = "N/A";
            AdapterDesc = "N/A";
            AdapterType = "N/A";
            LinkSpeed = "N/A";
            MacAddress = "N/A";
            LocalIp = "N/A";
            SubnetMask = "N/A";
            Gateway = "N/A";
            DhcpServer = "N/A";
            DnsServers = "N/A";
            WifiSsid = "";
            WifiSignal = "";
            WifiChannel = "";
            WifiRadio = "";
            RouterUrl = "";
            RouterModel = "Unknown Router";
            RouterPortsOpen = "None";
            RouterTitle = "";
            CaptivePortalUrl = "";
            ProxyServer = "";
            WinHttpProxy = "Direct access";
            PublicIp = "Unavailable";
            Isp = "Unavailable";
            Checks = new List<CheckResult>();
            Issues = new List<string>();
            Recommendations = new List<string>();
            FixesApplied = new List<string>();
            TracerouteHops = new List<TracerouteHop>();
        }
    }

    static class NetworkEngine
    {
        public static bool IsAdmin()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                WindowsPrincipal p = new WindowsPrincipal(id);
                return p.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static string RunProcessCapture(string exe, string args, int timeoutMs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    StringBuilder sb = new StringBuilder();
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) sb.AppendLine(e.Data);
                    };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) sb.AppendLine(e.Data);
                    };
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        sb.AppendLine("[Timed out]");
                    }
                    return sb.ToString().Trim();
                }
            }
            catch (Exception ex) { return "Error: " + ex.Message; }
        }

        public static string RunAdminBatch(string[] commands, int timeoutMs)
        {
            string tempBat = Path.Combine(Path.GetTempPath(), "netpulse_fix_" + Guid.NewGuid().ToString("N") + ".bat");
            string tempLog = Path.Combine(Path.GetTempPath(), "netpulse_log_" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                StringBuilder bat = new StringBuilder();
                bat.AppendLine("@echo off");
                bat.AppendLine("chcp 65001 >nul");
                foreach (string cmd in commands)
                {
                    bat.AppendLine("echo ^> " + cmd + " >> \"" + tempLog + "\"");
                    bat.AppendLine(cmd + " >> \"" + tempLog + "\" 2>&1");
                    bat.AppendLine("echo. >> \"" + tempLog + "\"");
                }
                File.WriteAllText(tempBat, bat.ToString(), new UTF8Encoding(false));

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"" + tempBat + "\""
                };
                if (IsAdmin())
                {
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                }
                else
                {
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                }

                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(timeoutMs);
                }

                if (File.Exists(tempLog))
                    return File.ReadAllText(tempLog, Encoding.UTF8).Trim();
                return "Completed (no output captured).";
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                    return "Action canceled: Administrator approval was declined.";
                return "Error: " + ex.Message;
            }
            catch (Exception ex) { return "Error: " + ex.Message; }
            finally
            {
                try { if (File.Exists(tempBat)) File.Delete(tempBat); } catch { }
                try { if (File.Exists(tempLog)) File.Delete(tempLog); } catch { }
            }
        }

        public static PingStats PingHost(string host, int count)
        {
            PingStats stats = new PingStats { Sent = count };
            List<long> rtts = new List<long>();
            using (Ping ping = new Ping())
            {
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        PingReply reply = ping.Send(host, 1500);
                        if (reply != null && reply.Status == IPStatus.Success)
                            rtts.Add(reply.RoundtripTime);
                    }
                    catch { }
                    if (i < count - 1) Thread.Sleep(120);
                }
            }

            stats.Received = rtts.Count;
            stats.LossPercent = count > 0 ? Math.Round(((count - rtts.Count) * 100.0) / count, 1) : 100.0;
            if (rtts.Count > 0)
            {
                long min = rtts[0], max = rtts[0];
                double sum = 0;
                for (int i = 0; i < rtts.Count; i++)
                {
                    if (rtts[i] < min) min = rtts[i];
                    if (rtts[i] > max) max = rtts[i];
                    sum += rtts[i];
                }
                stats.MinMs = min;
                stats.MaxMs = max;
                stats.AvgMs = Math.Round(sum / rtts.Count, 1);

                if (rtts.Count > 1)
                {
                    double diffSum = 0;
                    for (int i = 1; i < rtts.Count; i++) diffSum += Math.Abs(rtts[i] - rtts[i - 1]);
                    stats.JitterMs = Math.Round(diffSum / (rtts.Count - 1), 1);
                }
            }
            return stats;
        }

        public static void PopulateAdapterInfo(NetworkSnapshot snap)
        {
            NetworkInterface best = null;
            long bestScore = -1;
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up) continue;
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                IPInterfaceProperties props = nic.GetIPProperties();
                bool hasGw = props.GatewayAddresses != null && props.GatewayAddresses.Count > 0;
                bool hasV4 = false;
                foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address))
                    {
                        hasV4 = true;
                        break;
                    }
                }
                long score = (hasGw ? 1000 : 0) + (hasV4 ? 100 : 0);
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                    nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) score += 50;

                string lower = nic.Description.ToLowerInvariant();
                if (lower.Contains("virtual") || lower.Contains("vmware") || lower.Contains("virtualbox") || lower.Contains("hyper-v"))
                    score -= 80;

                if (score > bestScore) { bestScore = score; best = nic; }
            }

            if (best != null)
            {
                snap.AdapterName = best.Name;
                snap.AdapterDesc = best.Description;
                snap.AdapterType = best.NetworkInterfaceType.ToString();
                snap.LinkSpeed = best.Speed > 0 ? string.Format("{0:0} Mbps", best.Speed / 1000000.0) : "Unknown";
                byte[] macBytes = best.GetPhysicalAddress().GetAddressBytes();
                string[] macParts = new string[macBytes.Length];
                for (int i = 0; i < macBytes.Length; i++) macParts[i] = macBytes[i].ToString("X2");
                snap.MacAddress = macParts.Length > 0 ? string.Join(":", macParts) : "N/A";

                IPInterfaceProperties ipProps = best.GetIPProperties();
                foreach (UnicastIPAddressInformation ua in ipProps.UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        snap.LocalIp = ua.Address.ToString();
                        snap.SubnetMask = ua.IPv4Mask != null ? ua.IPv4Mask.ToString() : "N/A";
                        if (snap.LocalIp.StartsWith("169.254.")) snap.IsApipa = true;
                        break;
                    }
                }
                foreach (GatewayIPAddressInformation gw in ipProps.GatewayAddresses)
                {
                    if (gw.Address.AddressFamily == AddressFamily.InterNetwork && gw.Address.ToString() != "0.0.0.0")
                    {
                        snap.Gateway = gw.Address.ToString();
                        break;
                    }
                }
                List<string> dnsList = new List<string>();
                foreach (IPAddress d in ipProps.DnsAddresses)
                    if (d.AddressFamily == AddressFamily.InterNetwork) dnsList.Add(d.ToString());
                snap.DnsServers = dnsList.Count > 0 ? string.Join(", ", dnsList.ToArray()) : "None";

                List<string> dhcpList = new List<string>();
                foreach (IPAddress d in ipProps.DhcpServerAddresses)
                    if (d.AddressFamily == AddressFamily.InterNetwork) dhcpList.Add(d.ToString());
                snap.DhcpServer = dhcpList.Count > 0 ? string.Join(", ", dhcpList.ToArray()) : "Static / N/A";
            }

            if (snap.AdapterType.IndexOf("Wireless", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string wlan = RunProcessCapture("netsh", "wlan show interfaces", 4000);
                snap.WifiSsid = MatchLine(wlan, @"^\s*SSID\s*:\s*(.+)$");
                snap.WifiSignal = MatchLine(wlan, @"^\s*Signal\s*:\s*(.+)$");
                snap.WifiChannel = MatchLine(wlan, @"^\s*Channel\s*:\s*(.+)$");
                snap.WifiRadio = MatchLine(wlan, @"^\s*Radio type\s*:\s*(.+)$");
            }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
                {
                    if (key != null)
                    {
                        object en = key.GetValue("ProxyEnable");
                        object srv = key.GetValue("ProxyServer");
                        if (en != null && Convert.ToInt32(en) == 1)
                        {
                            snap.ProxyEnabled = true;
                            snap.ProxyServer = srv != null ? srv.ToString() : "(enabled)";
                        }
                    }
                }
            }
            catch { }

            string winhttp = RunProcessCapture("netsh", "winhttp show proxy", 3000);
            if (!string.IsNullOrEmpty(winhttp))
            {
                string p = MatchLine(winhttp, @"Proxy Server\(s\)\s*:\s*(.+)$");
                snap.WinHttpProxy = !string.IsNullOrEmpty(p) ? p : "Direct access";
            }
        }

        private static string MatchLine(string text, string pattern)
        {
            if (string.IsNullOrEmpty(text)) return "";
            Match m = Regex.Match(text, pattern, RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Trim() : "";
        }

        public static bool IsTcpPortOpen(string host, int port, int timeoutMs)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    IAsyncResult ar = client.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs, false)) return false;
                    client.EndConnect(ar);
                    return true;
                }
            }
            catch { return false; }
        }

        public static string BuildGatewayUri(string host, string scheme, int port)
        {
            UriBuilder ub = new UriBuilder(scheme, host, port, "/");
            return ub.Uri.ToString();
        }

        public static void ProbeRouter(NetworkSnapshot snap)
        {
            if (string.IsNullOrEmpty(snap.Gateway) || snap.Gateway == "N/A") return;
            int[] ports = new int[] { 80, 443, 8080, 8443 };
            List<int> open = new List<int>();
            List<string> openStr = new List<string>();
            foreach (int p in ports)
            {
                if (IsTcpPortOpen(snap.Gateway, p, 900))
                {
                    open.Add(p);
                    openStr.Add(p.ToString());
                }
            }
            snap.RouterPortsOpen = openStr.Count > 0 ? string.Join(", ", openStr.ToArray()) : "None";
            if (open.Count == 0) return;

            snap.RouterWebReachable = true;
            string scheme = (open[0] == 443 || open[0] == 8443) ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
            snap.RouterUrl = BuildGatewayUri(snap.Gateway, scheme, open[0]);

            try
            {
                ConfigureTls();
                CookieContainer probeCookies = new CookieContainer();
                HttpWebRequest req = CreateBrowserRequest(snap.RouterUrl, "GET", probeCookies, null);
                req.Timeout = 3000;
                req.ReadWriteTimeout = 3000;
                string headersText = "";
                string body = "";
                try
                {
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        headersText = (resp.Server ?? "") + " " + (resp.Headers["WWW-Authenticate"] ?? "");
                        using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                        {
                            char[] buf = new char[4096];
                            int n = sr.Read(buf, 0, buf.Length);
                            body = new string(buf, 0, n);
                        }
                    }
                }
                catch (WebException wex)
                {
                    if (wex.Response != null)
                    {
                        HttpWebResponse r = (HttpWebResponse)wex.Response;
                        headersText = (r.Server ?? "") + " " + (r.Headers["WWW-Authenticate"] ?? "");
                        try
                        {
                            using (StreamReader sr = new StreamReader(r.GetResponseStream()))
                            {
                                char[] buf = new char[2048];
                                int n = sr.Read(buf, 0, buf.Length);
                                body = new string(buf, 0, n);
                            }
                        }
                        catch { }
                        r.Close();
                    }
                }

                Match tm = Regex.Match(body, @"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
                if (tm.Success) snap.RouterTitle = Regex.Replace(tm.Groups[1].Value, @"\s+", " ").Trim();

                string sig = (headersText + " " + snap.RouterTitle + " " + body).ToLowerInvariant();
                if (sig.Contains("tp-link") || sig.Contains("tplink") || sig.Contains("archer")) snap.RouterModel = "TP-Link Router";
                else if (sig.Contains("netgear")) snap.RouterModel = "Netgear Router";
                else if (sig.Contains("asus")) snap.RouterModel = "ASUS Router";
                else if (sig.Contains("d-link") || sig.Contains("dlink")) snap.RouterModel = "D-Link Router";
                else if (sig.Contains("tenda")) snap.RouterModel = "Tenda Router";
                else if (sig.Contains("mikrotik") || sig.Contains("routeros")) snap.RouterModel = "MikroTik Router";
                else if (sig.Contains("huawei") || sig.Contains("hg8")) snap.RouterModel = "Huawei Router / ONT";
                else if (sig.Contains("zte") || sig.Contains("f660") || sig.Contains("f670")) snap.RouterModel = "ZTE Router / ONT";
                else if (sig.Contains("fiberhome")) snap.RouterModel = "FiberHome ONT";
                else if (sig.Contains("ubiquiti") || sig.Contains("unifi") || sig.Contains("edgeos")) snap.RouterModel = "Ubiquiti Router";
                else if (sig.Contains("mercusys")) snap.RouterModel = "Mercusys Router";
                else if (sig.Contains("totolink")) snap.RouterModel = "TOTOLINK Router";
                else if (sig.Contains("linksys")) snap.RouterModel = "Linksys Router";
                else if (sig.Contains("cisco")) snap.RouterModel = "Cisco Router";
                else if (!string.IsNullOrEmpty(snap.RouterTitle)) snap.RouterModel = snap.RouterTitle;
            }
            catch { }
        }

        private static readonly string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        private static void ConfigureTls()
        {
            try
            {
                ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                ServicePointManager.Expect100Continue = false;
            }
            catch { }
        }

        private static HttpWebRequest CreateBrowserRequest(string url, string method, CookieContainer cookies, string referer)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = 5000;
            req.ReadWriteTimeout = 5000;
            req.AllowAutoRedirect = true;
            req.MaximumAutomaticRedirections = 6;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            req.UserAgent = BrowserUserAgent;
            req.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*;q=0.8";
            req.Headers["Accept-Language"] = "en-US,en;q=0.9";
            req.Headers["Cache-Control"] = "no-cache";
            req.Headers["Pragma"] = "no-cache";
            req.Headers["Upgrade-Insecure-Requests"] = "1";
            if (cookies != null) req.CookieContainer = cookies;
            if (!string.IsNullOrEmpty(referer)) req.Referer = referer;
            return req;
        }

        private static string ReadResponseBody(HttpWebResponse resp, int maxChars)
        {
            if (resp == null) return "";
            try
            {
                using (Stream st = resp.GetResponseStream())
                {
                    if (st == null) return "";
                    using (StreamReader sr = new StreamReader(st, Encoding.UTF8, true))
                    {
                        char[] buf = new char[maxChars];
                        int total = 0;
                        while (total < maxChars)
                        {
                            int n = sr.Read(buf, total, maxChars - total);
                            if (n <= 0) break;
                            total += n;
                        }
                        return new string(buf, 0, total);
                    }
                }
            }
            catch { return ""; }
        }

        private static string ExtractTitle(string html)
        {
            if (string.IsNullOrEmpty(html)) return "(No title)";
            Match tm = Regex.Match(html, @"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return tm.Success ? Regex.Replace(tm.Groups[1].Value, @"\s+", " ").Trim() : "(No title)";
        }

        private static bool HasBotOrCaptchaIndicator(string html, int statusCode)
        {
            if (statusCode == 403 || statusCode == 429) return true;
            if (string.IsNullOrEmpty(html)) return false;
            string low = html.ToLowerInvariant();
            return low.Contains("captcha") || low.Contains("bot detection") || low.Contains("are you a human") ||
                   low.Contains("verify you are human") || low.Contains("cf-challenge") || low.Contains("enable javascript");
        }

        public static string DetectRouterLogin(string address)
        {
            try
            {
                string trimmed = address.Trim();
                if (string.IsNullOrEmpty(trimmed)) return "Please enter a router IP or address.";
                string url = trimmed.Contains("://") ? trimmed : BuildGatewayUri(trimmed, Uri.UriSchemeHttp, 80);

                ConfigureTls();
                CookieContainer cookies = new CookieContainer();
                HttpWebRequest req = CreateBrowserRequest(url, "GET", cookies, null);
                int statusCode = 0;
                string statusText = "";
                string server = "Unknown";
                string authHdr = "None";
                string finalUrl = url;
                string body = "";
                try
                {
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        statusCode = (int)resp.StatusCode;
                        statusText = resp.StatusCode.ToString();
                        server = resp.Server ?? "Unknown";
                        authHdr = resp.Headers["WWW-Authenticate"] ?? "None";
                        finalUrl = resp.ResponseUri != null ? resp.ResponseUri.ToString() : url;
                        body = ReadResponseBody(resp, 16384);
                    }
                }
                catch (WebException wex)
                {
                    if (wex.Response == null) return "Connection failed: " + wex.Message;
                    HttpWebResponse r = (HttpWebResponse)wex.Response;
                    statusCode = (int)r.StatusCode;
                    statusText = r.StatusCode.ToString();
                    server = r.Server ?? "Unknown";
                    authHdr = r.Headers["WWW-Authenticate"] ?? "None";
                    finalUrl = r.ResponseUri != null ? r.ResponseUri.ToString() : url;
                    body = ReadResponseBody(r, 16384);
                    r.Close();
                }

                int cookieCount = 0;
                try { cookieCount = cookies.GetCookies(new Uri(finalUrl)).Count; } catch { }

                bool hasPassInput = Regex.IsMatch(body, "type\\s*=\\s*[\"']?password[\"']?", RegexOptions.IgnoreCase);
                bool hasForm = Regex.IsMatch(body, "<form\\b", RegexOptions.IgnoreCase);
                bool hasCsrf = Regex.IsMatch(body, "(csrf|nonce|token|stok|verify)", RegexOptions.IgnoreCase);
                bool botCheck = HasBotOrCaptchaIndicator(body, statusCode);

                string detected = "Web / JavaScript SPA (use App Window Login)";
                if (authHdr.IndexOf("Digest", StringComparison.OrdinalIgnoreCase) >= 0) detected = "HTTP Digest Auth";
                else if (authHdr.IndexOf("Basic", StringComparison.OrdinalIgnoreCase) >= 0) detected = "HTTP Basic Auth";
                else if (hasForm && hasPassInput && !hasCsrf) detected = "HTML Form POST";
                else if (hasForm && hasPassInput && hasCsrf) detected = "HTML Form POST + CSRF/Token";

                StringBuilder sb = new StringBuilder();
                sb.AppendLine(string.Format("HTTP {0} ({1}) | Server: {2}", statusCode, statusText, server));
                sb.AppendLine(string.Format("Page Title: {0}", ExtractTitle(body)));
                sb.AppendLine(string.Format("Final URL: {0}", finalUrl));
                sb.AppendLine(string.Format("WWW-Authenticate: {0} | Session Cookies: {1}", authHdr, cookieCount));
                sb.AppendLine(string.Format("Detected Login Method: {0}", detected));
                if (botCheck)
                    sb.AppendLine("Notice: Bot/CAPTCHA/JS challenge detected on this page. Use 'App Window Login' (real browser engine) to sign in cleanly.");
                else
                    sb.AppendLine("Tip: Browser headers & session cookies were sent. Click 'Test / Login' or 'App Window Login'.");
                return sb.ToString().Trim();
            }
            catch (Exception ex) { return "Detection error: " + ex.Message; }
        }

        public static string TestRouterLogin(string address, string username, string password, string authMode)
        {
            try
            {
                string trimmed = address.Trim();
                if (string.IsNullOrEmpty(trimmed)) return "Please enter a router IP or address.";
                string url = trimmed.Contains("://") ? trimmed : BuildGatewayUri(trimmed, Uri.UriSchemeHttp, 80);

                ConfigureTls();
                CookieContainer cookies = new CookieContainer();

                // Step 1: Browser-like GET to establish session cookies & inspect auth scheme / form fields
                HttpWebRequest preReq = CreateBrowserRequest(url, "GET", cookies, null);
                int preStatus = 0;
                string authHdr = "None";
                string server = "Unknown";
                string finalUrl = url;
                string preBody = "";
                try
                {
                    using (HttpWebResponse preResp = (HttpWebResponse)preReq.GetResponse())
                    {
                        preStatus = (int)preResp.StatusCode;
                        authHdr = preResp.Headers["WWW-Authenticate"] ?? "None";
                        server = preResp.Server ?? "Unknown";
                        finalUrl = preResp.ResponseUri != null ? preResp.ResponseUri.ToString() : url;
                        preBody = ReadResponseBody(preResp, 24576);
                    }
                }
                catch (WebException wex)
                {
                    if (wex.Response == null) return "Connection failed: " + wex.Message;
                    HttpWebResponse r = (HttpWebResponse)wex.Response;
                    preStatus = (int)r.StatusCode;
                    authHdr = r.Headers["WWW-Authenticate"] ?? "None";
                    server = r.Server ?? "Unknown";
                    finalUrl = r.ResponseUri != null ? r.ResponseUri.ToString() : url;
                    preBody = ReadResponseBody(r, 24576);
                    r.Close();
                }

                string mode = string.IsNullOrEmpty(authMode) ? "Auto-Detect" : authMode;
                if (mode == "Auto-Detect")
                {
                    if (authHdr.IndexOf("Digest", StringComparison.OrdinalIgnoreCase) >= 0) mode = "HTTP Digest";
                    else if (authHdr.IndexOf("Basic", StringComparison.OrdinalIgnoreCase) >= 0) mode = "HTTP Basic";
                    else if (Regex.IsMatch(preBody, "<form\\b", RegexOptions.IgnoreCase) &&
                             Regex.IsMatch(preBody, "type\\s*=\\s*[\"']?password[\"']?", RegexOptions.IgnoreCase))
                        mode = "HTML Form POST";
                }

                if (mode == "HTTP Basic" || mode == "HTTP Digest")
                {
                    HttpWebRequest req = CreateBrowserRequest(finalUrl, "GET", cookies, finalUrl);
                    if (mode == "HTTP Digest")
                    {
                        CredentialCache cache = new CredentialCache();
                        cache.Add(new Uri(finalUrl), "Digest", new NetworkCredential(username ?? "", password ?? ""));
                        req.Credentials = cache;
                        req.PreAuthenticate = false;
                    }
                    else
                    {
                        req.Credentials = new NetworkCredential(username ?? "", password ?? "");
                        string basic = Convert.ToBase64String(Encoding.UTF8.GetBytes((username ?? "") + ":" + (password ?? "")));
                        req.Headers["Authorization"] = "Basic " + basic;
                    }
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    {
                        string body = ReadResponseBody(resp, 8192);
                        int cc = cookies.GetCookies(resp.ResponseUri).Count;
                        return string.Format("AUTH SUCCESS ({0})\r\nHTTP {1} ({2}) | Server: {3}\r\nPage Title: {4}\r\nCookies: {5} | URL: {6}\r\nTip: Click 'App Window Login' to open the full interactive dashboard.",
                            mode, (int)resp.StatusCode, resp.StatusCode, resp.Server ?? server, ExtractTitle(body), cc, resp.ResponseUri);
                    }
                }

                if (mode == "HTML Form POST")
                {
                    Match formMatch = Regex.Match(preBody, "<form[^>]*action\\s*=\\s*[\"']?([^\"' >]+)[\"']?[^>]*>", RegexOptions.IgnoreCase);
                    Uri baseUri = new Uri(finalUrl);
                    string postUrl = formMatch.Success ? new Uri(baseUri, formMatch.Groups[1].Value).ToString() : finalUrl;

                    string userField = "username";
                    string passField = "password";
                    Match mUser = Regex.Match(preBody, "<input[^>]*name\\s*=\\s*[\"']([^\"']*(?:user|login|email|acct)[^\"']*)[\"']", RegexOptions.IgnoreCase);
                    if (mUser.Success) userField = mUser.Groups[1].Value;
                    Match mPass = Regex.Match(preBody, "<input[^>]*type\\s*=\\s*[\"']?password[\"']?[^>]*name\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                    if (!mPass.Success)
                        mPass = Regex.Match(preBody, "<input[^>]*name\\s*=\\s*[\"']([^\"']+)[\"'][^>]*type\\s*=\\s*[\"']?password[\"']?", RegexOptions.IgnoreCase);
                    if (mPass.Success) passField = mPass.Groups[1].Value;

                    List<string> pairs = new List<string>();
                    foreach (Match hm in Regex.Matches(preBody, "<input[^>]*type\\s*=\\s*[\"']?hidden[\"']?[^>]*>", RegexOptions.IgnoreCase))
                    {
                        Match hn = Regex.Match(hm.Value, "name\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.IgnoreCase);
                        Match hv = Regex.Match(hm.Value, "value\\s*=\\s*[\"']([^\"']*)[\"']", RegexOptions.IgnoreCase);
                        if (hn.Success)
                            pairs.Add(Uri.EscapeDataString(hn.Groups[1].Value) + "=" + Uri.EscapeDataString(hv.Success ? hv.Groups[1].Value : ""));
                    }
                    pairs.Add(Uri.EscapeDataString(userField) + "=" + Uri.EscapeDataString(username ?? ""));
                    pairs.Add(Uri.EscapeDataString(passField) + "=" + Uri.EscapeDataString(password ?? ""));
                    byte[] payload = Encoding.UTF8.GetBytes(string.Join("&", pairs.ToArray()));

                    HttpWebRequest postReq = CreateBrowserRequest(postUrl, "POST", cookies, finalUrl);
                    postReq.ContentType = "application/x-www-form-urlencoded";
                    postReq.Headers["Origin"] = baseUri.GetLeftPart(UriPartial.Authority);
                    postReq.ContentLength = payload.Length;
                    using (Stream reqStream = postReq.GetRequestStream()) reqStream.Write(payload, 0, payload.Length);

                    using (HttpWebResponse resp = (HttpWebResponse)postReq.GetResponse())
                    {
                        string body = ReadResponseBody(resp, 8192);
                        int cc = cookies.GetCookies(resp.ResponseUri).Count;
                        bool stillLogin = Regex.IsMatch(body, "type\\s*=\\s*[\"']?password[\"']?", RegexOptions.IgnoreCase);
                        string note = stillLogin
                            ? "Page still shows a password input (wrong credentials, CSRF/JS encryption, or captcha required). Click 'App Window Login' to sign in cleanly."
                            : "Form login accepted! Session cookie established. Click 'App Window Login' to use the router dashboard.";
                        return string.Format("FORM POST ({0} -> {1})\r\nHTTP {2} ({3}) | Cookies: {4}\r\nFields sent: {5}, {6} (+{7} hidden)\r\nTitle: {8}\r\n{9}",
                            finalUrl, postUrl, (int)resp.StatusCode, resp.StatusCode, cc, userField, passField, Math.Max(0, pairs.Count - 2), ExtractTitle(body), note);
                    }
                }

                string botNote = HasBotOrCaptchaIndicator(preBody, preStatus)
                    ? "Bot/CAPTCHA/JS challenge detected. Use 'App Window Login' (real Chromium window) to bypass bot checks cleanly."
                    : "This router uses a JavaScript/SPA or encrypted login form. Click 'App Window Login' to open it in a dedicated real browser window with full cookie/JS support.";
                return string.Format("HTTP {0} | Server: {1} | Title: {2}\r\nAuth Header: {3}\r\n{4}",
                    preStatus, server, ExtractTitle(preBody), authHdr, botNote);
            }
            catch (WebException wex)
            {
                if (wex.Response != null)
                {
                    HttpWebResponse r = (HttpWebResponse)wex.Response;
                    string auth = r.Headers["WWW-Authenticate"] ?? "None";
                    int code = (int)r.StatusCode;
                    string msg = string.Format("HTTP {0} ({1})\r\nServer: {2}\r\nWWW-Authenticate: {3}\r\nResult: {4}",
                        code, r.StatusCode, r.Server ?? "Unknown", auth,
                        r.StatusCode == HttpStatusCode.Unauthorized
                            ? "Authentication rejected (check username/password or try HTTP Digest / App Window Login)."
                            : (code == 403 ? "Blocked by router (403 Forbidden - often anti-bot/CSRF). Use 'App Window Login'." : "Router returned an error response."));
                    r.Close();
                    return msg;
                }
                return "Connection failed: " + wex.Message;
            }
            catch (Exception ex) { return "Error: " + ex.Message; }
        }

        public static string LaunchRouterAppWindow(string url)
        {
            string[] candidates = new string[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google", "Chrome", "Application", "chrome.exe")
            };
            foreach (string exe in candidates)
            {
                if (File.Exists(exe))
                {
                    Process.Start(exe, "--app=\"" + url + "\" --window-size=1120,760");
                    return "Opened in dedicated browser app window: " + Path.GetFileName(exe);
                }
            }
            Process.Start(url);
            return "Opened in default system browser.";
        }

        public static double MeasureDnsMs(string domain)
        {
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                IPAddress[] addrs = Dns.GetHostAddresses(domain);
                sw.Stop();
                return (addrs != null && addrs.Length > 0) ? Math.Round(sw.Elapsed.TotalMilliseconds, 1) : -1;
            }
            catch { return -1; }
        }

        public static void CheckCaptivePortal(NetworkSnapshot snap)
        {
            try
            {
                IPAddress[] ips = Dns.GetHostAddresses("www.msftconnecttest.com");
                if (ips.Length > 0)
                {
                    string ip = ips[0].ToString();
                    if (ip.StartsWith("192.168.") || ip.StartsWith("10."))
                    {
                        snap.CaptivePortalDetected = true;
                        snap.CaptivePortalUrl = !string.IsNullOrEmpty(snap.RouterUrl) ? snap.RouterUrl : BuildGatewayUri(snap.Gateway, Uri.UriSchemeHttp, 80);
                    }
                }
            }
            catch { }
        }

        public static void LookupPublicIp(NetworkSnapshot snap)
        {
            try
            {
                string nsOut = RunProcessCapture("nslookup", "myip.opendns.com resolver1.opendns.com", 4000);
                MatchCollection matches = Regex.Matches(nsOut, @"Address:\s*(\d{1,3}(?:\.\d{1,3}){3})");
                if (matches.Count >= 2) snap.PublicIp = matches[matches.Count - 1].Groups[1].Value;
                else if (matches.Count == 1 && matches[0].Groups[1].Value != "208.67.222.222") snap.PublicIp = matches[0].Groups[1].Value;

                if (snap.PublicIp != "Unavailable")
                {
                    string rev = RunProcessCapture("nslookup", snap.PublicIp, 3500);
                    string name = MatchLine(rev, @"Name:\s*(.+)$");
                    snap.Isp = !string.IsNullOrEmpty(name) ? name : "Reverse DNS not listed";
                }
            }
            catch { }
        }

        public static List<TracerouteHop> RunTraceroute(string target, int maxHops)
        {
            List<TracerouteHop> hops = new List<TracerouteHop>();
            IPAddress destIp = null;
            try
            {
                foreach (IPAddress a in Dns.GetHostAddresses(target))
                    if (a.AddressFamily == AddressFamily.InterNetwork) { destIp = a; break; }
            }
            catch { }
            if (destIp == null) return hops;

            byte[] buffer = Encoding.ASCII.GetBytes("netpulse-trace-payload-32bytes!!");
            using (Ping ping = new Ping())
            {
                for (int ttl = 1; ttl <= maxHops; ttl++)
                {
                    PingOptions opts = new PingOptions(ttl, true);
                    Stopwatch sw = Stopwatch.StartNew();
                    try
                    {
                        PingReply reply = ping.Send(destIp, 1500, buffer, opts);
                        sw.Stop();
                        if (reply != null && (reply.Status == IPStatus.Success || reply.Status == IPStatus.TtlExpired))
                        {
                            hops.Add(new TracerouteHop { Hop = ttl, Address = reply.Address != null ? reply.Address.ToString() : "*", RttMs = sw.ElapsedMilliseconds, Status = reply.Status == IPStatus.Success ? "Destination Reached" : "OK" });
                            if (reply.Status == IPStatus.Success) break;
                        }
                        else hops.Add(new TracerouteHop { Hop = ttl, Address = "*", RttMs = -1, Status = "Timeout" });
                    }
                    catch { hops.Add(new TracerouteHop { Hop = ttl, Address = "*", RttMs = -1, Status = "Error" }); }
                }
            }
            return hops;
        }

        public static List<WifiNetwork> ScanWifiNetworks()
        {
            List<WifiNetwork> list = new List<WifiNetwork>();
            string output = RunProcessCapture("netsh", "wlan show networks mode=bssid", 6000);
            if (string.IsNullOrEmpty(output) || output.IndexOf("no wireless interface", StringComparison.OrdinalIgnoreCase) >= 0)
                return list;

            WifiNetwork cur = null;
            foreach (string raw in output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                Match mSsid = Regex.Match(line, @"^SSID\s+\d+\s*:\s*(.*)$", RegexOptions.IgnoreCase);
                if (mSsid.Success)
                {
                    if (cur != null && !string.IsNullOrEmpty(cur.Ssid)) list.Add(cur);
                    cur = new WifiNetwork { Ssid = mSsid.Groups[1].Value.Trim(), Signal = "-", Auth = "-", Channel = "-", Radio = "-" };
                    continue;
                }
                if (cur == null) continue;
                Match mAuth = Regex.Match(line, @"^Authentication\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                if (mAuth.Success) { cur.Auth = mAuth.Groups[1].Value.Trim(); continue; }
                Match mSig = Regex.Match(line, @"^Signal\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                if (mSig.Success && cur.Signal == "-") { cur.Signal = mSig.Groups[1].Value.Trim(); continue; }
                Match mCh = Regex.Match(line, @"^Channel\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                if (mCh.Success && cur.Channel == "-") { cur.Channel = mCh.Groups[1].Value.Trim(); continue; }
                Match mRad = Regex.Match(line, @"^Radio type\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                if (mRad.Success && cur.Radio == "-") { cur.Radio = mRad.Groups[1].Value.Trim(); continue; }
            }
            if (cur != null && !string.IsNullOrEmpty(cur.Ssid)) list.Add(cur);
            return list;
        }

        public static string ConnectWifiProfile(string ssid)
        {
            if (string.IsNullOrEmpty(ssid)) return "Please select or enter a Wi-Fi network name (SSID).";
            return RunProcessCapture("netsh", "wlan connect name=\"" + ssid.Replace("\"", "") + "\"", 8000);
        }

        public static List<string> GetSavedWifiProfiles()
        {
            List<string> res = new List<string>();
            string outText = RunProcessCapture("netsh", "wlan show profiles", 4000);
            foreach (Match m in Regex.Matches(outText, @"All User Profile\s*:\s*(.+)$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                res.Add(m.Groups[1].Value.Trim());
            return res;
        }

        public static NetworkSnapshot RunFullDiagnostics(Action<string> progress)
        {
            NetworkSnapshot snap = new NetworkSnapshot();
            int score = 100;

            if (progress != null) progress("Inspecting active network adapter & Wi-Fi link...");
            PopulateAdapterInfo(snap);

            if (snap.AdapterName == "N/A")
            {
                score = 0;
                snap.Checks.Add(new CheckResult { Category = "Adapter", Name = "Network Interface", Status = CheckStatus.Fail, Metric = "Disconnected", Summary = "No active network adapter found", Details = "Ethernet cable may be unplugged or Wi-Fi is off.", FixKey = "restart_adapter" });
                snap.Issues.Add("No active network adapter detected.");
                snap.Recommendations.Add("Enable Wi-Fi or check your Ethernet cable, then restart the adapter.");
            }
            else if (snap.IsApipa)
            {
                score -= 55;
                snap.Checks.Add(new CheckResult { Category = "Adapter", Name = "IP Assignment (DHCP)", Status = CheckStatus.Fail, Metric = snap.LocalIp, Summary = "APIPA self-assigned IP (DHCP failed)", Details = "Router DHCP did not respond.", FixKey = "renew_ip" });
                snap.Issues.Add("PC has an invalid APIPA IP (" + snap.LocalIp + "). Router DHCP did not respond.");
                snap.Recommendations.Add("Run IP Release/Renew or reboot the router.");
            }
            else
            {
                snap.Checks.Add(new CheckResult { Category = "Adapter", Name = "Network Interface", Status = CheckStatus.Pass, Metric = snap.LinkSpeed, Summary = snap.AdapterName + " (" + snap.LocalIp + ")", Details = snap.AdapterDesc + " | MAC " + snap.MacAddress, FixKey = "" });
            }

            if (snap.Gateway != "N/A")
            {
                if (progress != null) progress("Pinging router gateway (" + snap.Gateway + ")...");
                PingStats gwStats = PingHost(snap.Gateway, 4);
                snap.RouterAvgMs = gwStats.AvgMs;
                snap.RouterLossPct = gwStats.LossPercent;
                snap.RouterJitterMs = gwStats.JitterMs;

                if (gwStats.LossPercent >= 100)
                {
                    score -= 45;
                    snap.Checks.Add(new CheckResult { Category = "Router", Name = "Gateway Reachability", Status = CheckStatus.Fail, Metric = "100% loss", Summary = "Router " + snap.Gateway + " is unreachable", Details = "ICMP packets dropping between PC and router.", FixKey = "renew_ip" });
                    snap.Issues.Add("Cannot reach router gateway (" + snap.Gateway + ").");
                    snap.Recommendations.Add("Check Wi-Fi/cable connection, clear ARP cache, or reboot the router.");
                }
                else if (gwStats.LossPercent > 0 || gwStats.AvgMs > 25)
                {
                    score -= 15;
                    snap.Checks.Add(new CheckResult { Category = "Router", Name = "Gateway Reachability", Status = CheckStatus.Warn, Metric = string.Format("{0:0.#} ms / {1:0}% loss", gwStats.AvgMs, gwStats.LossPercent), Summary = "Elevated router latency or packet loss", Details = string.Format("Min {0}ms, Max {1}ms, Jitter {2:0.#}ms", gwStats.MinMs, gwStats.MaxMs, gwStats.JitterMs), FixKey = "clear_arp" });
                    snap.Issues.Add(string.Format("Unstable connection to router ({0:0.#}ms avg, {1:0}% loss).", gwStats.AvgMs, gwStats.LossPercent));
                    snap.Recommendations.Add("Move closer to the router, switch to 5 GHz Wi-Fi, or use Ethernet.");
                }
                else
                {
                    snap.Checks.Add(new CheckResult { Category = "Router", Name = "Gateway Reachability", Status = CheckStatus.Pass, Metric = string.Format("{0:0.#} ms", gwStats.AvgMs), Summary = "Router " + snap.Gateway + " healthy", Details = string.Format("Min {0}ms, Max {1}ms, Jitter {2:0.#}ms, 0% loss", gwStats.MinMs, gwStats.MaxMs, gwStats.JitterMs), FixKey = "" });
                }

                if (progress != null) progress("Probing router admin ports & model...");
                ProbeRouter(snap);
                if (snap.RouterWebReachable)
                    snap.Checks.Add(new CheckResult { Category = "Router", Name = "Router Admin Access", Status = CheckStatus.Pass, Metric = "Ports " + snap.RouterPortsOpen, Summary = snap.RouterModel + " detected", Details = snap.RouterUrl + (string.IsNullOrEmpty(snap.RouterTitle) ? "" : " | " + snap.RouterTitle), FixKey = "" });
                else
                    snap.Checks.Add(new CheckResult { Category = "Router", Name = "Router Admin Access", Status = CheckStatus.Info, Metric = "Closed", Summary = "Router web UI not exposed on standard ports", Details = "Checked ports 80, 443, 8080, 8443 on " + snap.Gateway, FixKey = "" });
            }

            if (progress != null) progress("Testing internet connectivity (1.1.1.1 & 8.8.8.8)...");
            PingStats inetStats = PingHost("1.1.1.1", 4);
            if (inetStats.LossPercent >= 100)
            {
                PingStats backup = PingHost("8.8.8.8", 4);
                if (backup.LossPercent < 100) inetStats = backup;
            }
            snap.InternetAvgMs = inetStats.AvgMs;
            snap.InternetLossPct = inetStats.LossPercent;
            snap.InternetJitterMs = inetStats.JitterMs;

            if (inetStats.LossPercent >= 100)
            {
                score -= 40;
                snap.Checks.Add(new CheckResult { Category = "Internet", Name = "External ICMP Ping", Status = CheckStatus.Fail, Metric = "100% loss", Summary = "No internet reachability to 1.1.1.1 / 8.8.8.8", Details = "Packets cannot exit your router to the internet.", FixKey = "reset_tcpip" });
                snap.Issues.Add("No internet access beyond router (ISP/WAN outage or firewall block).");
                snap.Recommendations.Add("Reboot your router/ONT and verify ISP WAN status light.");
            }
            else if (inetStats.LossPercent > 0 || inetStats.AvgMs > 120)
            {
                score -= 18;
                snap.Checks.Add(new CheckResult { Category = "Internet", Name = "External ICMP Ping", Status = CheckStatus.Warn, Metric = string.Format("{0:0.#} ms / {1:0}% loss", inetStats.AvgMs, inetStats.LossPercent), Summary = "High latency or packet loss to internet", Details = string.Format("Min {0}ms, Max {1}ms, Jitter {2:0.#}ms", inetStats.MinMs, inetStats.MaxMs, inetStats.JitterMs), FixKey = "flush_dns" });
                snap.Issues.Add(string.Format("Internet latency is high ({0:0.#}ms avg, {1:0}% loss).", inetStats.AvgMs, inetStats.LossPercent));
                snap.Recommendations.Add("Pause heavy downloads/streams or run traceroute to inspect ISP hops.");
            }
            else
            {
                snap.Checks.Add(new CheckResult { Category = "Internet", Name = "External ICMP Ping", Status = CheckStatus.Pass, Metric = string.Format("{0:0.#} ms", inetStats.AvgMs), Summary = "External internet healthy", Details = string.Format("Min {0}ms, Max {1}ms, Jitter {2:0.#}ms, 0% loss", inetStats.MinMs, inetStats.MaxMs, inetStats.JitterMs), FixKey = "" });
            }

            if (progress != null) progress("Benchmarking DNS resolution...");
            double d1 = MeasureDnsMs("cloudflare.com");
            double d2 = MeasureDnsMs("google.com");
            if (d1 < 0 && d2 < 0)
            {
                score -= 25;
                snap.DnsTimeMs = -1;
                snap.Checks.Add(new CheckResult { Category = "DNS", Name = "Domain Name Resolution", Status = CheckStatus.Fail, Metric = "Failed", Summary = "DNS cannot resolve hostnames", Details = "Current DNS: " + snap.DnsServers, FixKey = "dns_cloudflare" });
                snap.Issues.Add("DNS resolution is failing even if raw IP traffic works.");
                snap.Recommendations.Add("Flush DNS cache and switch DNS to Cloudflare (1.1.1.1) or Google (8.8.8.8).");
            }
            else
            {
                double avgDns = (d1 >= 0 && d2 >= 0) ? Math.Round((d1 + d2) / 2.0, 1) : (d1 >= 0 ? d1 : d2);
                snap.DnsTimeMs = avgDns;
                if (avgDns > 250)
                {
                    score -= 10;
                    snap.Checks.Add(new CheckResult { Category = "DNS", Name = "Domain Name Resolution", Status = CheckStatus.Warn, Metric = string.Format("{0:0.#} ms", avgDns), Summary = "DNS resolution is slow", Details = "Current DNS: " + snap.DnsServers, FixKey = "dns_cloudflare" });
                    snap.Issues.Add(string.Format("Slow DNS lookups ({0:0.#}ms).", avgDns));
                    snap.Recommendations.Add("Switch to Cloudflare (1.1.1.1) or Google (8.8.8.8) DNS.");
                }
                else
                {
                    snap.Checks.Add(new CheckResult { Category = "DNS", Name = "Domain Name Resolution", Status = CheckStatus.Pass, Metric = string.Format("{0:0.#} ms", avgDns), Summary = "DNS resolving quickly", Details = "Current DNS: " + snap.DnsServers, FixKey = "" });
                }
            }

            if (progress != null) progress("Checking for captive portal / DNS hijack...");
            CheckCaptivePortal(snap);
            if (snap.CaptivePortalDetected)
            {
                score -= 20;
                snap.Checks.Add(new CheckResult { Category = "Login", Name = "Captive Portal Check", Status = CheckStatus.Warn, Metric = "Login Required", Summary = "DNS redirected to local login address", Details = snap.CaptivePortalUrl, FixKey = "open_portal" });
                snap.Issues.Add("Captive portal or ISP web login redirect detected.");
                snap.Recommendations.Add("Open the Network Login tab and launch your router/portal page.");
            }
            else
            {
                snap.Checks.Add(new CheckResult { Category = "Login", Name = "Captive Portal Check", Status = CheckStatus.Pass, Metric = "Clear", Summary = "No hotspot DNS hijack detected", Details = "External DNS resolution looks authentic", FixKey = "" });
            }

            if (snap.ProxyEnabled)
            {
                score -= 5;
                snap.Checks.Add(new CheckResult { Category = "System", Name = "Windows Proxy Settings", Status = CheckStatus.Warn, Metric = "Enabled", Summary = "System proxy active: " + snap.ProxyServer, Details = "WinHTTP: " + snap.WinHttpProxy, FixKey = "reset_proxy" });
                snap.Recommendations.Add("If browsing fails after disconnecting a VPN, reset Windows proxy settings.");
            }
            else
            {
                snap.Checks.Add(new CheckResult { Category = "System", Name = "Windows Proxy Settings", Status = CheckStatus.Pass, Metric = "Direct", Summary = "No stuck system proxy", Details = "WinHTTP: " + snap.WinHttpProxy, FixKey = "" });
            }

            if (snap.InternetLossPct < 100 && !snap.CaptivePortalDetected)
            {
                if (progress != null) progress("Identifying public IP via DNS...");
                LookupPublicIp(snap);
                snap.Checks.Add(new CheckResult { Category = "Internet", Name = "Public IP & Host", Status = CheckStatus.Info, Metric = snap.PublicIp, Summary = snap.Isp, Details = "Resolved via OpenDNS", FixKey = "" });
            }

            if (score < 0) score = 0;
            if (score > 100) score = 100;
            snap.HealthScore = score;
            snap.HealthLabel = score >= 85 ? "Healthy" : (score >= 55 ? "Degraded" : "Critical");
            return snap;
        }

        public static string BuildTextReport(NetworkSnapshot s)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("NETPULSE NETWORK DIAGNOSTIC REPORT");
            sb.AppendLine("Generated: " + s.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Health Score: " + s.HealthScore + "/100 (" + s.HealthLabel + ")");
            sb.AppendLine(new string('=', 60));
            sb.AppendLine("SUMMARY");
            sb.AppendLine("  Adapter:        " + s.AdapterName + " (" + s.AdapterType + ", " + s.LinkSpeed + ")");
            sb.AppendLine("  Local IP:       " + s.LocalIp + " / " + s.SubnetMask);
            sb.AppendLine("  Router Gateway: " + s.Gateway + " (" + s.RouterModel + ")");
            sb.AppendLine("  Router Address: " + (string.IsNullOrEmpty(s.RouterUrl) ? "Not detected" : s.RouterUrl));
            if (!string.IsNullOrEmpty(s.WifiSsid))
                sb.AppendLine("  Wi-Fi:          " + s.WifiSsid + " | Signal " + s.WifiSignal + " | Ch " + s.WifiChannel + " (" + s.WifiRadio + ")");
            sb.AppendLine("  DNS Servers:    " + s.DnsServers);
            sb.AppendLine("  Public IP:      " + s.PublicIp + " (" + s.Isp + ")");
            sb.AppendLine("  Router Ping:    " + s.RouterAvgMs + " ms avg | " + s.RouterLossPct + "% loss | " + s.RouterJitterMs + " ms jitter");
            sb.AppendLine("  Internet Ping:  " + s.InternetAvgMs + " ms avg | " + s.InternetLossPct + "% loss | " + s.InternetJitterMs + " ms jitter");
            sb.AppendLine("  DNS Speed:      " + (s.DnsTimeMs < 0 ? "FAILED" : s.DnsTimeMs + " ms"));
            sb.AppendLine();
            sb.AppendLine("DETECTED ISSUES");
            if (s.Issues.Count == 0) sb.AppendLine("  - No critical issues detected.");
            else foreach (string i in s.Issues) sb.AppendLine("  - " + i);
            sb.AppendLine();
            sb.AppendLine("RECOMMENDATIONS");
            if (s.Recommendations.Count == 0) sb.AppendLine("  - Connection looks healthy. No action required.");
            else foreach (string r in s.Recommendations) sb.AppendLine("  - " + r);
            if (s.FixesApplied.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("FIXES APPLIED THIS SESSION");
                foreach (string f in s.FixesApplied) sb.AppendLine("  - " + f);
            }
            sb.AppendLine();
            sb.AppendLine("DETAILED CHECKS");
            foreach (CheckResult c in s.Checks)
                sb.AppendLine(string.Format("  [{0}] {1} ({2}) - {3} | {4}", c.Status.ToString().ToUpper(), c.Name, c.Metric, c.Summary, c.Details));
            if (s.TracerouteHops.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("TRACEROUTE");
                foreach (TracerouteHop h in s.TracerouteHops)
                    sb.AppendLine(string.Format("  Hop {0,2}: {1,-16} {2,6}  {3}", h.Hop, h.Address, h.RttMs >= 0 ? h.RttMs + "ms" : "*", h.Status));
            }
            return sb.ToString();
        }

        public static string BuildHtmlReport(NetworkSnapshot s)
        {
            string scoreColor = s.HealthScore >= 85 ? "#22c55e" : (s.HealthScore >= 55 ? "#f59e0b" : "#ef4444");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8'><title>NetPulse Network Report</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',system-ui,sans-serif;background:#0f172a;color:#f8fafc;margin:0;padding:32px;}");
            sb.AppendLine(".wrap{max-width:980px;margin:0 auto;}.hdr{display:flex;justify-content:space-between;align-items:center;border-bottom:1px solid #334155;padding-bottom:18px;margin-bottom:24px;}");
            sb.AppendLine(".badge{background:" + scoreColor + ";color:#0f172a;font-weight:700;padding:10px 18px;border-radius:10px;font-size:20px;}");
            sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(4,1fr);gap:14px;margin-bottom:24px;}");
            sb.AppendLine(".card{background:#1e293b;border:1px solid #334155;border-radius:10px;padding:16px;}");
            sb.AppendLine(".lbl{font-size:12px;color:#94a3b8;text-transform:uppercase;letter-spacing:.5px;}.val{font-size:20px;font-weight:700;margin-top:6px;}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;background:#1e293b;border-radius:10px;overflow:hidden;margin-bottom:24px;}");
            sb.AppendLine("th,td{padding:11px 14px;text-align:left;border-bottom:1px solid #334155;font-size:13px;}th{background:#273449;color:#94a3b8;}");
            sb.AppendLine(".Pass{color:#22c55e;font-weight:600;}.Warn{color:#f59e0b;font-weight:600;}.Fail{color:#ef4444;font-weight:600;}.Info{color:#38bdf8;font-weight:600;}");
            sb.AppendLine("h2{font-size:17px;margin:22px 0 10px;}ul{background:#1e293b;border:1px solid #334155;border-radius:10px;padding:16px 32px;}li{margin:6px 0;}</style></head><body><div class='wrap'>");
            sb.AppendLine("<div class='hdr'><div><h1 style='margin:0;font-size:26px;'>NetPulse Network Diagnostic Report</h1><div style='color:#94a3b8;margin-top:4px;'>Generated " + HtmlEnc(s.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")) + "</div></div>");
            sb.AppendLine("<div class='badge'>" + s.HealthScore + "/100 &middot; " + HtmlEnc(s.HealthLabel) + "</div></div>");

            sb.AppendLine("<div class='grid'>");
            sb.AppendLine("<div class='card'><div class='lbl'>Router Ping</div><div class='val'>" + s.RouterAvgMs + " ms</div></div>");
            sb.AppendLine("<div class='card'><div class='lbl'>Internet Ping</div><div class='val'>" + s.InternetAvgMs + " ms</div></div>");
            sb.AppendLine("<div class='card'><div class='lbl'>DNS Lookup</div><div class='val'>" + (s.DnsTimeMs < 0 ? "FAIL" : s.DnsTimeMs + " ms") + "</div></div>");
            sb.AppendLine("<div class='card'><div class='lbl'>Packet Loss</div><div class='val'>" + s.InternetLossPct + "%</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>Connection Overview</h2><table>");
            sb.AppendLine("<tr><th>Property</th><th>Value</th><th>Property</th><th>Value</th></tr>");
            sb.AppendLine("<tr><td>Adapter</td><td>" + HtmlEnc(s.AdapterName + " (" + s.LinkSpeed + ")") + "</td><td>Public IP</td><td>" + HtmlEnc(s.PublicIp) + "</td></tr>");
            sb.AppendLine("<tr><td>Local IP</td><td>" + HtmlEnc(s.LocalIp + " / " + s.SubnetMask) + "</td><td>Reverse DNS</td><td>" + HtmlEnc(s.Isp) + "</td></tr>");
            sb.AppendLine("<tr><td>Router Gateway</td><td>" + HtmlEnc(s.Gateway) + "</td><td>Router Model</td><td>" + HtmlEnc(s.RouterModel) + "</td></tr>");
            sb.AppendLine("<tr><td>DNS Servers</td><td>" + HtmlEnc(s.DnsServers) + "</td><td>Proxy</td><td>" + HtmlEnc(s.ProxyEnabled ? s.ProxyServer : "Direct") + "</td></tr>");
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>Issues &amp; Recommendations</h2><ul>");
            if (s.Issues.Count == 0) sb.AppendLine("<li>No critical issues detected.</li>");
            else foreach (string i in s.Issues) sb.AppendLine("<li><strong>Issue:</strong> " + HtmlEnc(i) + "</li>");
            foreach (string r in s.Recommendations) sb.AppendLine("<li><strong>Tip:</strong> " + HtmlEnc(r) + "</li>");
            sb.AppendLine("</ul>");

            sb.AppendLine("<h2>Diagnostic Checks</h2><table><tr><th>Category</th><th>Check</th><th>Status</th><th>Metric</th><th>Summary</th></tr>");
            foreach (CheckResult c in s.Checks)
                sb.AppendLine("<tr><td>" + HtmlEnc(c.Category) + "</td><td>" + HtmlEnc(c.Name) + "</td><td class='" + c.Status + "'>" + c.Status + "</td><td>" + HtmlEnc(c.Metric) + "</td><td>" + HtmlEnc(c.Summary) + "</td></tr>");
            sb.AppendLine("</table>");

            if (s.TracerouteHops.Count > 0)
            {
                sb.AppendLine("<h2>Traceroute Hops</h2><table><tr><th>Hop</th><th>Address</th><th>RTT</th><th>Status</th></tr>");
                foreach (TracerouteHop h in s.TracerouteHops)
                    sb.AppendLine("<tr><td>" + h.Hop + "</td><td>" + HtmlEnc(h.Address) + "</td><td>" + (h.RttMs >= 0 ? h.RttMs + " ms" : "*") + "</td><td>" + HtmlEnc(h.Status) + "</td></tr>");
                sb.AppendLine("</table>");
            }
            sb.AppendLine("</div></body></html>");
            return sb.ToString();
        }

        private static string HtmlEnc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }

    public class RouterRecommendation
    {
        public string Severity { get; set; } // Critical, High, Medium, Optimal
        public string Area { get; set; }     // Security, Wi-Fi, MTU, DNS, NAT, Admin
        public string CurrentValue { get; set; }
        public string BestSetting { get; set; }
        public string HowToFix { get; set; }
        public string AutoFixKey { get; set; }
    }

    public class RouterAuditResult
    {
        public DateTime Timestamp { get; set; }
        public string Gateway { get; set; }
        public string RouterModel { get; set; }
        public int SecurityScore { get; set; }
        public string OpenPortsSummary { get; set; }
        public string CurrentWifiChannel { get; set; }
        public string BestChannel24 { get; set; }
        public string BestChannel5 { get; set; }
        public int OptimalMtu { get; set; }
        public string FastestDnsName { get; set; }
        public string FastestDnsIp1 { get; set; }
        public string FastestDnsIp2 { get; set; }
        public string NatStatus { get; set; }
        public List<RouterRecommendation> Recommendations { get; set; }
        public string RawSummary { get; set; }

        public RouterAuditResult()
        {
            Timestamp = DateTime.Now;
            Gateway = "N/A";
            RouterModel = "Unknown Router";
            SecurityScore = 100;
            OpenPortsSummary = "None";
            CurrentWifiChannel = "N/A";
            BestChannel24 = "1";
            BestChannel5 = "36";
            OptimalMtu = 1500;
            FastestDnsName = "Cloudflare";
            FastestDnsIp1 = "1.1.1.1";
            FastestDnsIp2 = "1.0.0.1";
            NatStatus = "Unknown";
            Recommendations = new List<RouterRecommendation>();
            RawSummary = "";
        }
    }

    static class RouterOptimizerEngine
    {
        private static bool IsPrivateRfc1918(string ip)
        {
            if (string.IsNullOrEmpty(ip) || ip == "*") return false;
            if (ip.StartsWith("192.168.") || ip.StartsWith("10.")) return true;
            if (ip.StartsWith("172."))
            {
                string[] parts = ip.Split('.');
                int second;
                if (parts.Length == 4 && int.TryParse(parts[1], out second))
                    return second >= 16 && second <= 31;
            }
            return false;
        }

        private static bool IsCgnat(string ip)
        {
            if (string.IsNullOrEmpty(ip) || !ip.StartsWith("100.")) return false;
            string[] parts = ip.Split('.');
            int second;
            if (parts.Length == 4 && int.TryParse(parts[1], out second))
                return second >= 64 && second <= 127;
            return false;
        }

        public static int FindOptimalMtu(string target)
        {
            int[] testPayloads = new int[] { 1472, 1464, 1452, 1444, 1432, 1420, 1400, 1372, 1320 };
            using (Ping ping = new Ping())
            {
                PingOptions opts = new PingOptions(64, true); // DontFragment = true
                foreach (int payloadSize in testPayloads)
                {
                    try
                    {
                        byte[] buf = new byte[payloadSize];
                        PingReply reply = ping.Send(target, 1200, buf, opts);
                        if (reply != null && reply.Status == IPStatus.Success)
                            return payloadSize + 28; // IP (20) + ICMP (8) headers
                    }
                    catch { }
                }
            }
            return 1500;
        }

        private static double BenchmarkDnsTcp(string dnsIp)
        {
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                using (TcpClient c = new TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(dnsIp, 53, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(1200, false)) return -1;
                    c.EndConnect(ar);
                    sw.Stop();
                    return Math.Round(sw.Elapsed.TotalMilliseconds, 1);
                }
            }
            catch { return -1; }
        }

        private static string GetMenuHintForBrand(string model)
        {
            string m = (model ?? "").ToLowerInvariant();
            if (m.Contains("tp-link") || m.Contains("mercusys")) return "Advanced > Wireless / Network / System Tools";
            if (m.Contains("mikrotik")) return "IP > Firewall / Services / Wireless (WinBox or WebFig)";
            if (m.Contains("huawei")) return "WLAN > Advanced / Security > Firewall / WAN";
            if (m.Contains("zte")) return "Local Network > WLAN / Security / Administration";
            if (m.Contains("tenda")) return "WiFi Settings / System Settings / Administration";
            if (m.Contains("asus")) return "Wireless > General / Administration > System / WAN";
            if (m.Contains("netgear")) return "Advanced > Setup > Wireless / Security";
            if (m.Contains("d-link")) return "Settings > Wireless / Management";
            return "Wireless / WAN / Security / Administration menu";
        }

        public static RouterAuditResult RunAudit(NetworkSnapshot snap, Action<string> progress)
        {
            RouterAuditResult res = new RouterAuditResult();
            res.Gateway = snap.Gateway;
            res.RouterModel = snap.RouterModel;
            res.CurrentWifiChannel = string.IsNullOrEmpty(snap.WifiChannel) ? "N/A" : snap.WifiChannel;

            int secScore = 100;
            StringBuilder summary = new StringBuilder();
            summary.AppendLine("ROUTER AUDIT & OPTIMIZATION REPORT");
            summary.AppendLine("Target Gateway: " + res.Gateway + " (" + res.RouterModel + ")");
            summary.AppendLine("Router Menu Tip: " + GetMenuHintForBrand(res.RouterModel));
            summary.AppendLine(new string('-', 58));

            // 1. Router Port & Security Scan
            if (!string.IsNullOrEmpty(res.Gateway) && res.Gateway != "N/A")
            {
                if (progress != null) progress("Scanning router ports & security services...");
                int[] ports = new int[] { 21, 22, 23, 53, 80, 443, 1900, 5000, 7547, 8080, 8291, 8443 };
                string[] names = new string[] { "FTP", "SSH", "Telnet", "DNS", "HTTP", "HTTPS", "UPnP", "UPnP/Admin", "TR-069", "HTTP-Alt", "WinBox", "HTTPS-Alt" };
                List<string> openList = new List<string>();
                Dictionary<int, bool> isOpen = new Dictionary<int, bool>();
                for (int i = 0; i < ports.Length; i++)
                {
                    bool ok = NetworkEngine.IsTcpPortOpen(res.Gateway, ports[i], 450);
                    isOpen[ports[i]] = ok;
                    if (ok) openList.Add(ports[i] + " (" + names[i] + ")");
                }
                res.OpenPortsSummary = openList.Count > 0 ? string.Join(", ", openList.ToArray()) : "None exposed";
                summary.AppendLine("Open Router Ports: " + res.OpenPortsSummary);

                if (isOpen[23])
                {
                    secScore -= 30;
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Critical", Area = "Security", CurrentValue = "Telnet (Port 23) OPEN",
                        BestSetting = "Disable Telnet",
                        HowToFix = "Log into " + GetMenuHintForBrand(res.RouterModel) + " and turn off Telnet (unencrypted remote shell).",
                        AutoFixKey = "open_router"
                    });
                }
                if (isOpen[21])
                {
                    secScore -= 15;
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "High", Area = "Security", CurrentValue = "FTP (Port 21) OPEN",
                        BestSetting = "Disable FTP if unused",
                        HowToFix = "Disable FTP server in router USB/Storage sharing settings if you don't need it.",
                        AutoFixKey = "open_router"
                    });
                }
                if (isOpen[7547])
                {
                    secScore -= 12;
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Medium", Area = "Security", CurrentValue = "TR-069 (Port 7547) OPEN",
                        BestSetting = "Restrict to ISP only",
                        HowToFix = "Keep TR-069 disabled unless required by your ISP for remote provisioning.",
                        AutoFixKey = "open_router"
                    });
                }
                if (isOpen[80] && !isOpen[443] && !isOpen[8443])
                {
                    secScore -= 10;
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Medium", Area = "Admin", CurrentValue = "HTTP only (Port 80)",
                        BestSetting = "Enable HTTPS Admin (443)",
                        HowToFix = "Enable HTTPS/TLS local management in router Administration settings and disable HTTP if supported.",
                        AutoFixKey = "open_router"
                    });
                }
                if (isOpen[1900] || isOpen[5000])
                {
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Medium", Area = "Security", CurrentValue = "UPnP exposed",
                        BestSetting = "Disable UPnP (unless gaming)",
                        HowToFix = "Disable UPnP in router NAT/Forwarding if you don't need automatic port forwarding.",
                        AutoFixKey = "open_router"
                    });
                }
                if (isOpen[8291])
                {
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Medium", Area = "Security", CurrentValue = "MikroTik WinBox (8291) OPEN",
                        BestSetting = "Restrict WinBox to LAN IP range",
                        HowToFix = "In IP > Services > winbox, set 'Available From' to your local subnet (e.g. 192.168.88.0/24).",
                        AutoFixKey = "open_router"
                    });
                }
                if (secScore >= 90)
                {
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Optimal", Area = "Security", CurrentValue = "No high-risk legacy ports open",
                        BestSetting = "Keep firmware updated",
                        HowToFix = "No Telnet/FTP exposure detected on your router.",
                        AutoFixKey = ""
                    });
                }
            }

            // 2. Wi-Fi Channel Congestion Analyzer
            if (progress != null) progress("Analyzing Wi-Fi channel congestion...");
            List<WifiNetwork> nets = NetworkEngine.ScanWifiNetworks();
            Dictionary<int, int> count24 = new Dictionary<int, int>();
            Dictionary<int, int> count5 = new Dictionary<int, int>();
            foreach (int c in new int[] { 1, 6, 11 }) count24[c] = 0;
            foreach (int c in new int[] { 36, 40, 44, 48, 149, 153, 157, 161 }) count5[c] = 0;

            foreach (WifiNetwork w in nets)
            {
                int ch;
                if (int.TryParse(w.Channel, out ch))
                {
                    if (ch >= 1 && ch <= 14)
                    {
                        // Attribute overlap to nearest non-overlapping center (1, 6, 11)
                        int nearest = Math.Abs(ch - 1) <= 2 ? 1 : (Math.Abs(ch - 6) <= 2 ? 6 : 11);
                        count24[nearest]++;
                    }
                    else if (ch >= 36)
                    {
                        if (!count5.ContainsKey(ch)) count5[ch] = 0;
                        count5[ch]++;
                    }
                }
            }
            int best24 = 1;
            foreach (int c in new int[] { 1, 6, 11 })
                if (count24[c] < count24[best24]) best24 = c;
            int best5 = 36;
            foreach (KeyValuePair<int, int> kv in count5)
                if (kv.Value < count5[best5]) best5 = kv.Key;

            res.BestChannel24 = best24.ToString();
            res.BestChannel5 = best5.ToString();
            summary.AppendLine(string.Format("Wi-Fi Scan: {0} nearby APs | Best 2.4GHz Ch: {1} (load {2}) | Best 5GHz Ch: {3} (load {4})",
                nets.Count, best24, count24[best24], best5, count5[best5]));

            if (nets.Count > 0)
            {
                int curCh = 0;
                int.TryParse(snap.WifiChannel, out curCh);
                if (curCh >= 1 && curCh <= 14 && curCh != best24)
                {
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "High", Area = "Wi-Fi", CurrentValue = "2.4 GHz Channel " + curCh,
                        BestSetting = "Channel " + best24 + " (20 MHz width) or 5 GHz Ch " + best5,
                        HowToFix = "Switch 2.4 GHz channel to " + best24 + " inside " + GetMenuHintForBrand(res.RouterModel) + " to cut interference.",
                        AutoFixKey = "open_router"
                    });
                }
                else
                {
                    res.Recommendations.Add(new RouterRecommendation
                    {
                        Severity = "Optimal", Area = "Wi-Fi", CurrentValue = "Channel " + res.CurrentWifiChannel,
                        BestSetting = "Best 2.4GHz: Ch " + best24 + " | Best 5GHz: Ch " + best5,
                        HowToFix = "Current channel looks clean. Use 5 GHz Ch " + best5 + " for max speed.",
                        AutoFixKey = ""
                    });
                }
            }

            // 3. Optimal MTU Discovery
            if (progress != null) progress("Finding optimal MTU size (fragmentation test)...");
            int optMtu = FindOptimalMtu("1.1.1.1");
            res.OptimalMtu = optMtu;
            summary.AppendLine("Optimal MTU (no fragmentation): " + optMtu + (optMtu == 1492 ? " (PPPoE typical)" : optMtu == 1500 ? " (Standard Ethernet/DHCP)" : " (Reduced ISP/VPN path)"));
            if (optMtu < 1500)
            {
                res.Recommendations.Add(new RouterRecommendation
                {
                    Severity = "High", Area = "MTU", CurrentValue = "Default 1500 (fragmenting)",
                    BestSetting = "Set MTU = " + optMtu,
                    HowToFix = "Click 'Apply Optimal MTU' to fix PC fragmentation now, and set WAN MTU=" + optMtu + " in your router.",
                    AutoFixKey = "apply_mtu"
                });
            }
            else
            {
                res.Recommendations.Add(new RouterRecommendation
                {
                    Severity = "Optimal", Area = "MTU", CurrentValue = "1500 bytes",
                    BestSetting = "1500 bytes",
                    HowToFix = "No packet fragmentation detected.",
                    AutoFixKey = ""
                });
            }

            // 4. DNS Speed Benchmark (Router vs Cloudflare vs Google vs Quad9)
            if (progress != null) progress("Benchmarking DNS servers (Router vs 1.1.1.1 / 8.8.8.8 / 9.9.9.9)...");
            string[,] candidates = new string[,] {
                { "Cloudflare", "1.1.1.1", "1.0.0.1" },
                { "Google", "8.8.8.8", "8.8.4.4" },
                { "Quad9", "9.9.9.9", "149.112.112.112" }
            };
            double bestDnsMs = double.MaxValue;
            string dnsLog = "";
            for (int i = 0; i < candidates.GetLength(0); i++)
            {
                double ms = BenchmarkDnsTcp(candidates[i, 1]);
                dnsLog += candidates[i, 0] + "=" + (ms >= 0 ? ms + "ms " : "timeout ");
                if (ms >= 0 && ms < bestDnsMs)
                {
                    bestDnsMs = ms;
                    res.FastestDnsName = candidates[i, 0];
                    res.FastestDnsIp1 = candidates[i, 1];
                    res.FastestDnsIp2 = candidates[i, 2];
                }
            }
            summary.AppendLine("DNS TCP/53 Benchmark: " + dnsLog.Trim() + " | Winner: " + res.FastestDnsName + " (" + res.FastestDnsIp1 + ")");
            res.Recommendations.Add(new RouterRecommendation
            {
                Severity = (snap.DnsTimeMs < 0 || snap.DnsTimeMs > 120) ? "High" : "Optimal",
                Area = "DNS", CurrentValue = snap.DnsServers,
                BestSetting = res.FastestDnsName + " (" + res.FastestDnsIp1 + " / " + res.FastestDnsIp2 + ")",
                HowToFix = "Click 'Apply Fastest DNS' to switch your PC immediately, or set it in router DHCP/LAN DNS settings.",
                AutoFixKey = "apply_dns"
            });

            // 5. Double NAT / CGNAT Check
            if (progress != null) progress("Checking for Double NAT / CGNAT...");
            List<TracerouteHop> shortTrace = NetworkEngine.RunTraceroute("1.1.1.1", 4);
            string h1 = shortTrace.Count >= 1 ? shortTrace[0].Address : "*";
            string h2 = shortTrace.Count >= 2 ? shortTrace[1].Address : "*";
            if (IsPrivateRfc1918(h1) && IsPrivateRfc1918(h2))
            {
                res.NatStatus = "Double NAT Detected (" + h1 + " -> " + h2 + ")";
                res.Recommendations.Add(new RouterRecommendation
                {
                    Severity = "High", Area = "NAT", CurrentValue = res.NatStatus,
                    BestSetting = "Enable Bridge / AP Mode on 2nd router",
                    HowToFix = "Two routers are routing in series. Put your secondary router in Access Point (AP) mode or bridge the ISP ONT.",
                    AutoFixKey = "open_router"
                });
            }
            else if (IsCgnat(h2))
            {
                res.NatStatus = "ISP CGNAT Detected (" + h2 + ")";
                res.Recommendations.Add(new RouterRecommendation
                {
                    Severity = "Medium", Area = "NAT", CurrentValue = res.NatStatus,
                    BestSetting = "Ask ISP for Public IP if hosting/gaming",
                    HowToFix = "Your ISP uses Carrier-Grade NAT. Port forwarding will not work unless you request a public IP.",
                    AutoFixKey = ""
                });
            }
            else
            {
                res.NatStatus = "Single NAT / Clean (" + h1 + " -> " + h2 + ")";
            }
            summary.AppendLine("NAT Topology: " + res.NatStatus);

            if (secScore < 0) secScore = 0;
            res.SecurityScore = secScore;
            summary.AppendLine("Security Score: " + res.SecurityScore + "/100");
            res.RawSummary = summary.ToString();
            return res;
        }
    }

    class HealthGauge : Control
    {
        public int Score { get; set; }
        public string StatusText { get; set; }

        public HealthGauge()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(190, 190);
            BackColor = Theme.Card;
            StatusText = "Ready";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int size = Math.Min(Width, Height) - 24;
            Rectangle rect = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
            using (Pen bgPen = new Pen(Theme.CardAlt, 14)) g.DrawEllipse(bgPen, rect);

            Color c = Score >= 85 ? Theme.Success : (Score >= 55 ? Theme.Warning : (Score > 0 ? Theme.Danger : Theme.Border));
            float sweep = (Score / 100f) * 360f;
            using (Pen valPen = new Pen(c, 14))
            {
                valPen.StartCap = LineCap.Round;
                valPen.EndCap = LineCap.Round;
                if (sweep > 0) g.DrawArc(valPen, rect, -90, sweep);
            }

            using (Font fNum = new Font("Segoe UI", 28, FontStyle.Bold))
            using (SolidBrush br = new SolidBrush(Theme.TextPrimary))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(Score.ToString(), fNum, br, new RectangleF(0, -10, Width, Height), sf);

            using (Font fLbl = new Font("Segoe UI", 9.5f))
            using (SolidBrush br = new SolidBrush(c == Theme.Border ? Theme.TextMuted : c))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(StatusText, fLbl, br, new RectangleF(0, 32, Width, Height), sf);
        }
    }

    class SparklineChart : Control
    {
        public List<double> RouterSeries = new List<double>();
        public List<double> InternetSeries = new List<double>();

        public SparklineChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Card;
        }

        public void AddSample(double routerMs, double internetMs)
        {
            RouterSeries.Add(routerMs);
            InternetSeries.Add(internetMs);
            if (RouterSeries.Count > 36) RouterSeries.RemoveAt(0);
            if (InternetSeries.Count > 36) InternetSeries.RemoveAt(0);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int padL = 42, padR = 16, padT = 28, padB = 22;
            Rectangle plot = new Rectangle(padL, padT, Math.Max(10, Width - padL - padR), Math.Max(10, Height - padT - padB));

            double maxVal = 60;
            foreach (double v in RouterSeries) if (v > maxVal) maxVal = v;
            foreach (double v in InternetSeries) if (v > maxVal) maxVal = v;
            maxVal = Math.Ceiling(maxVal / 20.0) * 20.0;

            using (Font fTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (SolidBrush bTitle = new SolidBrush(Theme.TextPrimary))
                g.DrawString("Live Ping Latency (ms)", fTitle, bTitle, 12, 6);

            using (Font fLeg = new Font("Segoe UI", 8.5f))
            {
                g.FillEllipse(new SolidBrush(Theme.Accent), Width - 180, 10, 8, 8);
                g.DrawString("Router", fLeg, new SolidBrush(Theme.TextMuted), Width - 168, 6);
                g.FillEllipse(new SolidBrush(Theme.Success), Width - 105, 10, 8, 8);
                g.DrawString("Internet", fLeg, new SolidBrush(Theme.TextMuted), Width - 93, 6);
            }

            using (Pen gridPen = new Pen(Theme.Border, 1))
            using (Font fAxis = new Font("Segoe UI", 7.5f))
            using (SolidBrush bAxis = new SolidBrush(Theme.TextMuted))
            {
                gridPen.DashStyle = DashStyle.Dot;
                for (int i = 0; i <= 3; i++)
                {
                    int y = plot.Bottom - (plot.Height * i / 3);
                    g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    g.DrawString(string.Format("{0:0}", maxVal * i / 3.0), fAxis, bAxis, 6, y - 7);
                }
            }

            DrawSeries(g, plot, RouterSeries, maxVal, Theme.Accent);
            DrawSeries(g, plot, InternetSeries, maxVal, Theme.Success);

            if (RouterSeries.Count == 0 && InternetSeries.Count == 0)
            {
                using (Font fEmpty = new Font("Segoe UI", 9f))
                using (SolidBrush bEmpty = new SolidBrush(Theme.TextMuted))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("Click 'Start Live Monitor' or run diagnostics to plot latency", fEmpty, bEmpty, plot, sf);
            }
        }

        private void DrawSeries(Graphics g, Rectangle plot, List<double> data, double maxVal, Color color)
        {
            if (data.Count < 2) return;
            PointF[] pts = new PointF[data.Count];
            for (int i = 0; i < data.Count; i++)
            {
                float x = plot.Left + (plot.Width * i / (float)(Math.Max(1, data.Count - 1)));
                double clamped = data[i] < 0 ? maxVal : Math.Min(maxVal, data[i]);
                float y = plot.Bottom - (float)((clamped / maxVal) * plot.Height);
                pts[i] = new PointF(x, y);
            }
            using (Pen p = new Pen(color, 2.2f))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, pts);
            }
        }
    }

    public class MainForm : Form
    {
        private Panel contentPanel;
        private List<Button> navButtons = new List<Button>();
        private Dictionary<string, Panel> pages = new Dictionary<string, Panel>();
        private NetworkSnapshot currentSnapshot = new NetworkSnapshot();
        private bool isBusy = false;

        private HealthGauge gauge;
        private Label lblDashStatus, lblKpiRouter, lblKpiInet, lblKpiDns, lblKpiIsp;
        private SparklineChart sparkline;
        private System.Windows.Forms.Timer liveTimer;
        private bool liveMonitorRunning = false;
        private Button btnLiveMonitor, btnRunDiag, btnSmartFix;

        private ListView lvChecks, lvTrace, lvWifi;
        private TextBox txtTraceTarget, txtConsole, txtRouterAddr, txtRouterUser, txtRouterPass, txtRouterOut, txtWifiSsid, txtReportPreview;
        private ComboBox cmbAuthMode;
        private CheckBox chkShowPass;
        private Label lblPortalStatus;
        private RouterAuditResult currentRouterAudit = new RouterAuditResult();
        private Label lblOptStatus, lblOptSec, lblOptChan, lblOptMtu, lblOptDns;
        private ListView lvOptRecs;
        private TextBox txtOptSummary;

        public MainForm()
        {
            Text = "NetPulse - Network Diagnostic & Repair Suite";
            Size = new Size(1160, 740);
            MinimumSize = new Size(980, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildLayout();
            SwitchPage("Dashboard");

            liveTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            liveTimer.Tick += LiveTimer_Tick;

            Shown += delegate { RunDiagnosticsAsync(); };
        }

        private void BuildLayout()
        {
            Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 220, BackColor = Theme.Sidebar };
            Controls.Add(sidebar);

            sidebar.Controls.Add(new Label { Text = "NetPulse", Font = new Font("Segoe UI", 17f, FontStyle.Bold), ForeColor = Theme.Accent, Location = new Point(22, 22), AutoSize = true });
            sidebar.Controls.Add(new Label { Text = "PC & Router Diagnostics", Font = new Font("Segoe UI", 8.5f), ForeColor = Theme.TextMuted, Location = new Point(24, 54), AutoSize = true });

            string[] navNames = new string[] { "Dashboard", "Diagnostics", "Router Optimizer", "Repair Center", "Network Login", "Report" };
            int ny = 96;
            foreach (string name in navNames)
            {
                Button btn = new Button
                {
                    Text = "   " + name, Tag = name, Size = new Size(196, 42), Location = new Point(12, ny),
                    FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft,
                    Font = new Font("Segoe UI", 10f), ForeColor = Theme.TextMuted, BackColor = Theme.Sidebar, Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += delegate(object s, EventArgs e) { SwitchPage((string)((Button)s).Tag); };
                sidebar.Controls.Add(btn);
                navButtons.Add(btn);
                ny += 48;
            }

            sidebar.Controls.Add(new Label
            {
                Text = NetworkEngine.IsAdmin() ? "* Running as Administrator" : "o Standard Mode (UAC on fix)",
                ForeColor = NetworkEngine.IsAdmin() ? Theme.Success : Theme.TextMuted,
                Font = new Font("Segoe UI", 8f), Location = new Point(18, 650),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left, AutoSize = true
            });

            contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg, Padding = new Padding(22) };
            Controls.Add(contentPanel);
            contentPanel.BringToFront();

            pages["Dashboard"] = BuildDashboardPage();
            pages["Diagnostics"] = BuildDiagnosticsPage();
            pages["Router Optimizer"] = BuildRouterOptimizerPage();
            pages["Repair Center"] = BuildRepairPage();
            pages["Network Login"] = BuildLoginPage();
            pages["Report"] = BuildReportPage();

            foreach (Panel p in pages.Values)
            {
                p.Dock = DockStyle.Fill;
                p.BackColor = Theme.Bg;
                p.Visible = false;
                contentPanel.Controls.Add(p);
            }
        }

        private void SwitchPage(string name)
        {
            foreach (KeyValuePair<string, Panel> kv in pages) kv.Value.Visible = (kv.Key == name);
            foreach (Button b in navButtons)
            {
                bool active = ((string)b.Tag == name);
                b.BackColor = active ? Theme.Card : Theme.Sidebar;
                b.ForeColor = active ? Theme.Accent : Theme.TextMuted;
                b.Font = new Font("Segoe UI", 10f, active ? FontStyle.Bold : FontStyle.Regular);
            }
            if (name == "Report") RefreshReportPreview();
        }

        private Button MakeBtn(string text, Color bg, Color fg, int w, int h)
        {
            Button b = new Button { Text = text, Size = new Size(w, h), FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = fg, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private Panel MakeCard(int x, int y, int w, int h)
        {
            Panel p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Theme.Card };
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border, 1)) e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            return p;
        }

        private Panel BuildDashboardPage()
        {
            Panel page = new Panel();
            page.Controls.Add(new Label { Text = "Network Overview", Font = new Font("Segoe UI", 18f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 0), AutoSize = true });
            lblDashStatus = new Label { Text = "Initializing network scan...", Font = new Font("Segoe UI", 9.5f), ForeColor = Theme.TextMuted, Location = new Point(2, 34), AutoSize = true };
            page.Controls.Add(lblDashStatus);

            btnRunDiag = MakeBtn("Run Full Diagnostic", Theme.Accent, Color.FromArgb(15, 23, 42), 165, 38);
            btnRunDiag.Location = new Point(525, 4);
            btnRunDiag.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRunDiag.Click += delegate { RunDiagnosticsAsync(); };
            page.Controls.Add(btnRunDiag);

            btnSmartFix = MakeBtn("Smart Auto-Fix", Theme.Success, Color.FromArgb(15, 23, 42), 145, 38);
            btnSmartFix.Location = new Point(700, 4);
            btnSmartFix.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSmartFix.Click += delegate { SwitchPage("Repair Center"); ExecuteRepairAsync("auto_fix", "Full Smart Auto-Fix"); };
            page.Controls.Add(btnSmartFix);

            Panel gaugeCard = MakeCard(0, 68, 240, 220);
            gauge = new HealthGauge { Location = new Point(25, 14) };
            gaugeCard.Controls.Add(gauge);
            page.Controls.Add(gaugeCard);

            lblKpiRouter = AddKpiCard(page, 256, 68, 285, 102, "ROUTER GATEWAY", "Scanning...");
            lblKpiInet = AddKpiCard(page, 557, 68, 285, 102, "INTERNET PING", "Scanning...");
            lblKpiDns = AddKpiCard(page, 256, 186, 285, 102, "DNS LOOKUP", "Scanning...");
            lblKpiIsp = AddKpiCard(page, 557, 186, 285, 102, "PUBLIC IP & HOST", "Scanning...");

            Panel chartCard = MakeCard(0, 308, 842, 260);
            chartCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            sparkline = new SparklineChart { Location = new Point(10, 10), Size = new Size(822, 200), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            chartCard.Controls.Add(sparkline);

            btnLiveMonitor = MakeBtn("Start Live Monitor", Theme.CardAlt, Theme.TextPrimary, 160, 32);
            btnLiveMonitor.Location = new Point(14, 218);
            btnLiveMonitor.Click += delegate { ToggleLiveMonitor(); };
            chartCard.Controls.Add(btnLiveMonitor);

            Button btnOpenRouterQuick = MakeBtn("Open Router Admin", Theme.CardAlt, Theme.Accent, 160, 32);
            btnOpenRouterQuick.Location = new Point(184, 218);
            btnOpenRouterQuick.Click += delegate { OpenRouterInBrowser(); };
            chartCard.Controls.Add(btnOpenRouterQuick);

            page.Controls.Add(chartCard);
            return page;
        }

        private Label AddKpiCard(Panel parent, int x, int y, int w, int h, string title, string value)
        {
            Panel c = MakeCard(x, y, w, h);
            c.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), ForeColor = Theme.TextMuted, Location = new Point(16, 14), AutoSize = true });
            Label v = new Label { Text = value, Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(14, 40), Size = new Size(w - 28, 46) };
            c.Controls.Add(v);
            parent.Controls.Add(c);
            return v;
        }

        private Panel BuildDiagnosticsPage()
        {
            Panel page = new Panel();
            page.Controls.Add(new Label { Text = "Detailed Diagnostics & Traceroute", Font = new Font("Segoe UI", 18f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 0), AutoSize = true });

            Button btnRe = MakeBtn("Re-run Checks", Theme.Accent, Color.FromArgb(15, 23, 42), 140, 34);
            btnRe.Location = new Point(700, 4);
            btnRe.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRe.Click += delegate { RunDiagnosticsAsync(); };
            page.Controls.Add(btnRe);

            lvChecks = new ListView
            {
                Location = new Point(0, 50), Size = new Size(842, 300),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details, FullRowSelect = true, GridLines = true,
                BackColor = Theme.Card, ForeColor = Theme.TextPrimary
            };
            lvChecks.Columns.Add("Category", 90);
            lvChecks.Columns.Add("Check", 175);
            lvChecks.Columns.Add("Status", 75);
            lvChecks.Columns.Add("Metric", 125);
            lvChecks.Columns.Add("Summary", 365);
            page.Controls.Add(lvChecks);

            page.Controls.Add(new Label { Text = "Hop-by-Hop Traceroute", Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 366), AutoSize = true });
            txtTraceTarget = new TextBox { Text = "1.1.1.1", Location = new Point(220, 366), Width = 180, BackColor = Theme.CardAlt, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            page.Controls.Add(txtTraceTarget);

            Button btnTrace = MakeBtn("Run Traceroute", Theme.CardAlt, Theme.Accent, 140, 28);
            btnTrace.Location = new Point(412, 364);
            btnTrace.Click += delegate { RunTracerouteAsync(); };
            page.Controls.Add(btnTrace);

            lvTrace = new ListView
            {
                Location = new Point(0, 402), Size = new Size(842, 220),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                View = View.Details, FullRowSelect = true, GridLines = true,
                BackColor = Theme.Card, ForeColor = Theme.TextPrimary
            };
            lvTrace.Columns.Add("Hop", 60);
            lvTrace.Columns.Add("IP Address", 200);
            lvTrace.Columns.Add("Latency", 120);
            lvTrace.Columns.Add("Status", 440);
            page.Controls.Add(lvTrace);
            return page;
        }

        private Panel BuildRepairPage()
        {
            Panel page = new Panel();
            page.Controls.Add(new Label { Text = "Repair Center", Font = new Font("Segoe UI", 18f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 0), AutoSize = true });
            page.Controls.Add(new Label { Text = "One-click fixes for DNS, DHCP, Winsock, TCP/IP stack, ARP, Proxy, and Adapter resets (prompts UAC when needed).", ForeColor = Theme.TextMuted, Location = new Point(2, 34), AutoSize = true });

            string[,] tools = new string[,] {
                { "Full Smart Auto-Fix", "auto_fix", "Runs the safe repair ladder for detected issues & re-tests" },
                { "Flush & Register DNS", "flush_dns", "ipconfig /flushdns + /registerdns" },
                { "Release & Renew IP", "renew_ip", "Refreshes DHCP lease from router" },
                { "Clear ARP Cache", "clear_arp", "Fixes stale router MAC / IP conflicts" },
                { "Reset Winsock Catalog", "reset_winsock", "Fixes corrupted Windows socket stack" },
                { "Reset TCP/IP Stack", "reset_tcpip", "Deep reset of Windows IPv4/IPv6 stack" },
                { "Set DNS: Cloudflare", "dns_cloudflare", "Sets 1.1.1.1 / 1.0.0.1 on active adapter" },
                { "Set DNS: Google", "dns_google", "Sets 8.8.8.8 / 8.8.4.4 on active adapter" },
                { "Restore Auto DNS (DHCP)", "dns_auto", "Reverts DNS back to router default" },
                { "Reset System Proxy", "reset_proxy", "Disables stuck VPN/HTTP proxy settings" },
                { "Restart Network Adapter", "restart_adapter", "Power-cycles the active Wi-Fi/Ethernet card" },
                { "Reset Windows Firewall", "reset_firewall", "Restores default Windows Firewall rules" }
            };

            int col = 0, row = 0;
            for (int i = 0; i < tools.GetLength(0); i++)
            {
                string title = tools[i, 0];
                string key = tools[i, 1];
                string desc = tools[i, 2];

                Panel card = MakeCard(col * 284, 68 + row * 72, 272, 62);
                Button b = MakeBtn(title, i == 0 ? Theme.Success : Theme.CardAlt, i == 0 ? Color.FromArgb(15, 23, 42) : Theme.TextPrimary, 256, 30);
                b.Location = new Point(8, 6);
                b.Tag = key;
                b.Click += delegate(object s, EventArgs e) { ExecuteRepairAsync((string)((Button)s).Tag, title); };
                card.Controls.Add(b);
                card.Controls.Add(new Label { Text = desc, ForeColor = Theme.TextMuted, Font = new Font("Segoe UI", 7.8f), Location = new Point(10, 39), AutoSize = true });
                page.Controls.Add(card);
                col++; if (col >= 3) { col = 0; row++; }
            }

            page.Controls.Add(new Label { Text = "Repair Console Output", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 366), AutoSize = true });
            txtConsole = new TextBox
            {
                Location = new Point(0, 392), Size = new Size(842, 230),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.ConsoleBg, ForeColor = Color.FromArgb(134, 239, 172),
                Font = new Font("Consolas", 9.2f),
                Text = "Ready. Select a repair tool above to run it and view exact command output.\r\n"
            };
            page.Controls.Add(txtConsole);
            return page;
        }

        private Panel BuildLoginPage()
        {
            Panel page = new Panel();
            page.Controls.Add(new Label { Text = "Network & Router Login", Font = new Font("Segoe UI", 18f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 0), AutoSize = true });

            Panel rCard = MakeCard(0, 50, 842, 240);
            rCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            rCard.Controls.Add(new Label { Text = "Router Admin Access (Browser-header + cookie session engine; credentials stay in memory only)", Font = new Font("Segoe UI", 10.2f, FontStyle.Bold), ForeColor = Theme.Accent, Location = new Point(16, 12), AutoSize = true });

            rCard.Controls.Add(new Label { Text = "Router IP:", ForeColor = Theme.TextMuted, Location = new Point(16, 46), AutoSize = true });
            txtRouterAddr = new TextBox { Text = "", Location = new Point(88, 43), Width = 185, BackColor = Theme.CardAlt, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            rCard.Controls.Add(txtRouterAddr);

            rCard.Controls.Add(new Label { Text = "Auth:", ForeColor = Theme.TextMuted, Location = new Point(282, 46), AutoSize = true });
            cmbAuthMode = new ComboBox { Location = new Point(322, 43), Width = 115, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Theme.CardAlt, ForeColor = Theme.TextPrimary };
            cmbAuthMode.Items.AddRange(new object[] { "Auto-Detect", "HTTP Basic", "HTTP Digest", "HTML Form POST" });
            cmbAuthMode.SelectedIndex = 0;
            rCard.Controls.Add(cmbAuthMode);

            rCard.Controls.Add(new Label { Text = "User:", ForeColor = Theme.TextMuted, Location = new Point(448, 46), AutoSize = true });
            txtRouterUser = new TextBox { Text = "admin", Location = new Point(488, 43), Width = 105, BackColor = Theme.CardAlt, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            rCard.Controls.Add(txtRouterUser);

            rCard.Controls.Add(new Label { Text = "Pass:", ForeColor = Theme.TextMuted, Location = new Point(603, 46), AutoSize = true });
            txtRouterPass = new TextBox { UseSystemPasswordChar = true, Location = new Point(643, 43), Width = 122, BackColor = Theme.CardAlt, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            rCard.Controls.Add(txtRouterPass);

            chkShowPass = new CheckBox { Text = "Show", ForeColor = Theme.TextMuted, Location = new Point(772, 44), AutoSize = true };
            chkShowPass.CheckedChanged += delegate { txtRouterPass.UseSystemPasswordChar = !chkShowPass.Checked; };
            rCard.Controls.Add(chkShowPass);

            Button btnDetect = MakeBtn("Detect Login Type", Theme.CardAlt, Theme.Accent, 145, 32);
            btnDetect.Location = new Point(16, 78);
            btnDetect.Click += delegate { DetectRouterLoginAsync(); };
            rCard.Controls.Add(btnDetect);

            Button btnTestLogin = MakeBtn("Test / Login", Theme.Accent, Color.FromArgb(15, 23, 42), 125, 32);
            btnTestLogin.Location = new Point(170, 78);
            btnTestLogin.Click += delegate { TestRouterLoginAsync(); };
            rCard.Controls.Add(btnTestLogin);

            Button btnAppWin = MakeBtn("App Window Login", Theme.Success, Color.FromArgb(15, 23, 42), 155, 32);
            btnAppWin.Location = new Point(304, 78);
            btnAppWin.Click += delegate { OpenRouterAppWindow(); };
            rCard.Controls.Add(btnAppWin);

            Button btnOpenBrowser = MakeBtn("Browser", Theme.CardAlt, Theme.TextPrimary, 95, 32);
            btnOpenBrowser.Location = new Point(468, 78);
            btnOpenBrowser.Click += delegate { OpenRouterInBrowser(); };
            rCard.Controls.Add(btnOpenBrowser);

            lblPortalStatus = new Label { Text = "Captive Portal: Not checked", ForeColor = Theme.TextMuted, Location = new Point(575, 86), AutoSize = true };
            rCard.Controls.Add(lblPortalStatus);

            txtRouterOut = new TextBox { Location = new Point(16, 120), Size = new Size(808, 108), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Theme.ConsoleBg, ForeColor = Theme.TextPrimary, Font = new Font("Consolas", 8.8f) };
            rCard.Controls.Add(txtRouterOut);
            page.Controls.Add(rCard);

            Panel wCard = MakeCard(0, 304, 842, 318);
            wCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            wCard.Controls.Add(new Label { Text = "Wi-Fi Network Scanner & Profile Connect", Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = Theme.Accent, Location = new Point(16, 12), AutoSize = true });

            Button btnScanWifi = MakeBtn("Scan Nearby Wi-Fi", Theme.CardAlt, Theme.TextPrimary, 160, 30);
            btnScanWifi.Location = new Point(494, 10);
            btnScanWifi.Click += delegate { ScanWifiAsync(); };
            wCard.Controls.Add(btnScanWifi);

            Button btnWinWifi = MakeBtn("Windows Wi-Fi Settings", Theme.CardAlt, Theme.Accent, 160, 30);
            btnWinWifi.Location = new Point(664, 10);
            btnWinWifi.Click += delegate { try { Process.Start("ms-settings:network-wifi"); } catch { } };
            wCard.Controls.Add(btnWinWifi);

            lvWifi = new ListView
            {
                Location = new Point(16, 48), Size = new Size(808, 220),
                View = View.Details, FullRowSelect = true, GridLines = true,
                BackColor = Theme.ConsoleBg, ForeColor = Theme.TextPrimary
            };
            lvWifi.Columns.Add("Network Name (SSID)", 310);
            lvWifi.Columns.Add("Signal", 90);
            lvWifi.Columns.Add("Security", 200);
            lvWifi.Columns.Add("Channel", 80);
            lvWifi.Columns.Add("Radio", 110);
            lvWifi.SelectedIndexChanged += delegate { if (lvWifi.SelectedItems.Count > 0) txtWifiSsid.Text = lvWifi.SelectedItems[0].Text; };
            wCard.Controls.Add(lvWifi);

            wCard.Controls.Add(new Label { Text = "SSID (saved profile):", ForeColor = Theme.TextMuted, Location = new Point(16, 286), AutoSize = true });
            txtWifiSsid = new TextBox { Location = new Point(146, 283), Width = 478, BackColor = Theme.CardAlt, ForeColor = Theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle };
            wCard.Controls.Add(txtWifiSsid);

            Button btnConnWifi = MakeBtn("Connect to Wi-Fi", Theme.Success, Color.FromArgb(15, 23, 42), 180, 32);
            btnConnWifi.Location = new Point(644, 279);
            btnConnWifi.Click += delegate { ConnectWifiAsync(); };
            wCard.Controls.Add(btnConnWifi);

            page.Controls.Add(wCard);
            return page;
        }

        private Panel BuildRouterOptimizerPage()
        {
            Panel page = new Panel();
            page.Controls.Add(new Label { Text = "Router Settings Scanner & Optimizer", Font = new Font("Segoe UI", 18f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 0), AutoSize = true });
            lblOptStatus = new Label { Text = "Scan your router ports, Wi-Fi channel congestion, optimal MTU, fastest DNS, and Double NAT.", ForeColor = Theme.TextMuted, Location = new Point(2, 34), AutoSize = true };
            page.Controls.Add(lblOptStatus);

            Button btnScanRouter = MakeBtn("Scan & Find Best Settings", Theme.Accent, Color.FromArgb(15, 23, 42), 200, 36);
            btnScanRouter.Location = new Point(642, 4);
            btnScanRouter.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnScanRouter.Click += delegate { RunRouterAuditAsync(); };
            page.Controls.Add(btnScanRouter);

            lblOptSec = AddKpiCard(page, 0, 62, 200, 88, "ROUTER SECURITY", "Not scanned");
            lblOptChan = AddKpiCard(page, 214, 62, 200, 88, "BEST WI-FI CHANNEL", "Not scanned");
            lblOptMtu = AddKpiCard(page, 428, 62, 200, 88, "OPTIMAL MTU", "Not scanned");
            lblOptDns = AddKpiCard(page, 642, 62, 200, 88, "FASTEST DNS", "Not scanned");

            Button btnFixMtu = MakeBtn("Apply Optimal MTU", Theme.Success, Color.FromArgb(15, 23, 42), 160, 32);
            btnFixMtu.Location = new Point(0, 162);
            btnFixMtu.Click += delegate { ApplyOptimalMtuAsync(); };
            page.Controls.Add(btnFixMtu);

            Button btnFixDns = MakeBtn("Apply Fastest DNS", Theme.Success, Color.FromArgb(15, 23, 42), 160, 32);
            btnFixDns.Location = new Point(170, 162);
            btnFixDns.Click += delegate { ApplyFastestDnsAsync(); };
            page.Controls.Add(btnFixDns);

            Button btnFixLease = MakeBtn("Fix ARP & DHCP Lease", Theme.CardAlt, Theme.TextPrimary, 175, 32);
            btnFixLease.Location = new Point(340, 162);
            btnFixLease.Click += delegate { SwitchPage("Repair Center"); ExecuteRepairAsync("renew_ip", "Router DHCP Lease & ARP Refresh"); };
            page.Controls.Add(btnFixLease);

            Button btnOpenApp = MakeBtn("Open Router Panel", Theme.CardAlt, Theme.Accent, 160, 32);
            btnOpenApp.Location = new Point(525, 162);
            btnOpenApp.Click += delegate { OpenRouterAppWindow(); };
            page.Controls.Add(btnOpenApp);

            Button btnCopyPlan = MakeBtn("Copy Plan", Theme.CardAlt, Theme.TextPrimary, 147, 32);
            btnCopyPlan.Location = new Point(695, 162);
            btnCopyPlan.Click += delegate
            {
                if (!string.IsNullOrEmpty(currentRouterAudit.RawSummary))
                {
                    Clipboard.SetText(currentRouterAudit.RawSummary);
                    MessageBox.Show("Router optimization plan copied to clipboard.", "NetPulse", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            page.Controls.Add(btnCopyPlan);

            lvOptRecs = new ListView
            {
                Location = new Point(0, 206), Size = new Size(842, 238),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                View = View.Details, FullRowSelect = true, GridLines = true,
                BackColor = Theme.Card, ForeColor = Theme.TextPrimary
            };
            lvOptRecs.Columns.Add("Severity", 75);
            lvOptRecs.Columns.Add("Area", 75);
            lvOptRecs.Columns.Add("Current", 180);
            lvOptRecs.Columns.Add("Best Setting", 205);
            lvOptRecs.Columns.Add("How to Fix", 295);
            page.Controls.Add(lvOptRecs);

            txtOptSummary = new TextBox
            {
                Location = new Point(0, 456), Size = new Size(842, 166),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.ConsoleBg, ForeColor = Color.FromArgb(134, 239, 172),
                Font = new Font("Consolas", 9f),
                Text = "Click 'Scan & Find Best Settings' to audit your router security, Wi-Fi channel interference, MTU, DNS speed, and Double NAT.\r\n"
            };
            page.Controls.Add(txtOptSummary);
            return page;
        }

        private void RunRouterAuditAsync()
        {
            lblOptStatus.Text = "Starting router settings audit...";
            txtOptSummary.Text = "Scanning router ports, Wi-Fi channels, optimal MTU, DNS latency, and NAT topology...\r\n";
            NetworkSnapshot snapCopy = currentSnapshot;
            Task.Run(delegate
            {
                RouterAuditResult res = RouterOptimizerEngine.RunAudit(snapCopy, delegate(string msg)
                {
                    if (!IsDisposed) BeginInvoke(new Action(delegate { lblOptStatus.Text = msg; }));
                });
                if (!IsDisposed)
                {
                    BeginInvoke(new Action(delegate
                    {
                        currentRouterAudit = res;
                        lblOptStatus.Text = string.Format("Audit complete at {0:HH:mm:ss} | Gateway: {1} ({2})", res.Timestamp, res.Gateway, res.RouterModel);
                        lblOptSec.Text = res.SecurityScore + "/100\nSecurity Score";
                        lblOptSec.ForeColor = res.SecurityScore >= 85 ? Theme.Success : (res.SecurityScore >= 60 ? Theme.Warning : Theme.Danger);
                        lblOptChan.Text = "2.4G: Ch " + res.BestChannel24 + "\n5G: Ch " + res.BestChannel5;
                        lblOptMtu.Text = res.OptimalMtu + " bytes\nNo fragmentation";
                        lblOptDns.Text = res.FastestDnsName + "\n" + res.FastestDnsIp1;

                        lvOptRecs.BeginUpdate();
                        lvOptRecs.Items.Clear();
                        foreach (RouterRecommendation rec in res.Recommendations)
                        {
                            ListViewItem it = new ListViewItem(rec.Severity);
                            it.SubItems.Add(rec.Area);
                            it.SubItems.Add(rec.CurrentValue);
                            it.SubItems.Add(rec.BestSetting);
                            it.SubItems.Add(rec.HowToFix);
                            it.ForeColor = rec.Severity == "Critical" ? Theme.Danger :
                                           rec.Severity == "High" ? Theme.Warning :
                                           rec.Severity == "Optimal" ? Theme.Success : Theme.Accent;
                            lvOptRecs.Items.Add(it);
                        }
                        lvOptRecs.EndUpdate();
                        txtOptSummary.Text = res.RawSummary;
                    }));
                }
            });
        }

        private void ApplyOptimalMtuAsync()
        {
            string adapter = currentSnapshot.AdapterName.Replace("\"", "");
            if (adapter == "N/A") { MessageBox.Show("No active adapter detected. Run a diagnostic scan first.", "NetPulse"); return; }
            int mtu = currentRouterAudit.OptimalMtu > 576 ? currentRouterAudit.OptimalMtu : 1500;
            SwitchPage("Repair Center");
            RunRepairBatchAsync("Apply Optimal MTU (" + mtu + ")", new string[] {
                "netsh interface ipv4 set subinterface \"" + adapter + "\" mtu=" + mtu + " store=persistent"
            }, false);
        }

        private void ApplyFastestDnsAsync()
        {
            string adapter = currentSnapshot.AdapterName.Replace("\"", "");
            if (adapter == "N/A") { MessageBox.Show("No active adapter detected. Run a diagnostic scan first.", "NetPulse"); return; }
            string ip1 = currentRouterAudit.FastestDnsIp1;
            string ip2 = currentRouterAudit.FastestDnsIp2;
            string name = currentRouterAudit.FastestDnsName;
            SwitchPage("Repair Center");
            RunRepairBatchAsync("Set Fastest DNS (" + name + " " + ip1 + ")", new string[] {
                "netsh interface ip set dns name=\"" + adapter + "\" static " + ip1,
                "netsh interface ip add dns name=\"" + adapter + "\" " + ip2 + " index=2",
                "ipconfig /flushdns"
            }, false);
        }

        private Panel BuildReportPage()
        {
            Panel page = new Panel();
            page.Controls.Add(new Label { Text = "Clear Network Report", Font = new Font("Segoe UI", 18f, FontStyle.Bold), ForeColor = Theme.TextPrimary, Location = new Point(0, 0), AutoSize = true });

            Button btnCopy = MakeBtn("Copy Summary", Theme.CardAlt, Theme.TextPrimary, 130, 34);
            btnCopy.Location = new Point(400, 4);
            btnCopy.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnCopy.Click += delegate { Clipboard.SetText(NetworkEngine.BuildTextReport(currentSnapshot)); MessageBox.Show("Network report copied to clipboard.", "NetPulse", MessageBoxButtons.OK, MessageBoxIcon.Information); };
            page.Controls.Add(btnCopy);

            Button btnTxt = MakeBtn("Export TXT", Theme.CardAlt, Theme.TextPrimary, 115, 34);
            btnTxt.Location = new Point(540, 4);
            btnTxt.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTxt.Click += delegate { ExportReport("txt"); };
            page.Controls.Add(btnTxt);

            Button btnHtml = MakeBtn("Export HTML Report", Theme.Accent, Color.FromArgb(15, 23, 42), 175, 34);
            btnHtml.Location = new Point(665, 4);
            btnHtml.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHtml.Click += delegate { ExportReport("html"); };
            page.Controls.Add(btnHtml);

            txtReportPreview = new TextBox
            {
                Location = new Point(0, 52), Size = new Size(842, 570),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
                BackColor = Theme.ConsoleBg, ForeColor = Theme.TextPrimary, Font = new Font("Consolas", 9.5f)
            };
            page.Controls.Add(txtReportPreview);
            return page;
        }

        private void RunDiagnosticsAsync()
        {
            if (isBusy) return;
            isBusy = true;
            btnRunDiag.Enabled = false;
            gauge.StatusText = "Scanning...";
            gauge.Invalidate();

            Task.Run(delegate
            {
                NetworkSnapshot snap = NetworkEngine.RunFullDiagnostics(delegate(string msg)
                {
                    if (!IsDisposed) BeginInvoke(new Action(delegate { lblDashStatus.Text = msg; }));
                });
                snap.FixesApplied.AddRange(currentSnapshot.FixesApplied);
                snap.TracerouteHops.AddRange(currentSnapshot.TracerouteHops);
                if (!IsDisposed)
                {
                    BeginInvoke(new Action(delegate
                    {
                        currentSnapshot = snap;
                        ApplySnapshotToUi(snap);
                        isBusy = false;
                        btnRunDiag.Enabled = true;
                    }));
                }
            });
        }

        private void ApplySnapshotToUi(NetworkSnapshot s)
        {
            gauge.Score = s.HealthScore;
            gauge.StatusText = s.HealthLabel;
            gauge.Invalidate();

            lblDashStatus.Text = string.Format("Last scan {0:HH:mm:ss}  |  {1}  |  Issues found: {2}", s.Timestamp, s.AdapterName, s.Issues.Count);
            lblKpiRouter.Text = s.Gateway == "N/A" ? "Disconnected" : string.Format("{0}\n{1:0.#} ms | {2:0}% loss", s.Gateway, s.RouterAvgMs, s.RouterLossPct);
            lblKpiRouter.ForeColor = s.RouterLossPct >= 100 ? Theme.Danger : (s.RouterLossPct > 0 || s.RouterAvgMs > 25 ? Theme.Warning : Theme.TextPrimary);

            lblKpiInet.Text = s.InternetLossPct >= 100 ? "Offline\n100% loss" : string.Format("{0:0.#} ms\n{1:0}% loss | {2:0.#} ms jitter", s.InternetAvgMs, s.InternetLossPct, s.InternetJitterMs);
            lblKpiInet.ForeColor = s.InternetLossPct >= 100 ? Theme.Danger : (s.InternetLossPct > 0 || s.InternetAvgMs > 120 ? Theme.Warning : Theme.TextPrimary);

            lblKpiDns.Text = s.DnsTimeMs < 0 ? "FAILED\n" + s.DnsServers : string.Format("{0:0.#} ms\n{1}", s.DnsTimeMs, s.DnsServers);
            lblKpiDns.ForeColor = s.DnsTimeMs < 0 ? Theme.Danger : (s.DnsTimeMs > 250 ? Theme.Warning : Theme.TextPrimary);

            lblKpiIsp.Text = string.Format("{0}\n{1}", s.PublicIp, s.Isp);
            sparkline.AddSample(s.RouterLossPct >= 100 ? -1 : s.RouterAvgMs, s.InternetLossPct >= 100 ? -1 : s.InternetAvgMs);

            if (!string.IsNullOrEmpty(s.RouterUrl)) txtRouterAddr.Text = s.RouterUrl;
            else if (s.Gateway != "N/A") txtRouterAddr.Text = s.Gateway;

            lblPortalStatus.Text = s.CaptivePortalDetected ? "Captive Portal: LOGIN REQUIRED" : "Captive Portal: None detected";
            lblPortalStatus.ForeColor = s.CaptivePortalDetected ? Theme.Warning : Theme.Success;

            lvChecks.BeginUpdate();
            lvChecks.Items.Clear();
            foreach (CheckResult c in s.Checks)
            {
                ListViewItem it = new ListViewItem(c.Category);
                it.SubItems.Add(c.Name);
                it.SubItems.Add(c.Status.ToString());
                it.SubItems.Add(c.Metric);
                it.SubItems.Add(c.Summary);
                it.ForeColor = c.Status == CheckStatus.Pass ? Theme.Success :
                               c.Status == CheckStatus.Warn ? Theme.Warning :
                               c.Status == CheckStatus.Fail ? Theme.Danger : Theme.Accent;
                lvChecks.Items.Add(it);
            }
            lvChecks.EndUpdate();
            RefreshReportPreview();
        }

        private void ToggleLiveMonitor()
        {
            liveMonitorRunning = !liveMonitorRunning;
            btnLiveMonitor.Text = liveMonitorRunning ? "Stop Live Monitor" : "Start Live Monitor";
            btnLiveMonitor.BackColor = liveMonitorRunning ? Theme.Danger : Theme.CardAlt;
            if (liveMonitorRunning) liveTimer.Start(); else liveTimer.Stop();
        }

        private void LiveTimer_Tick(object sender, EventArgs e)
        {
            string gw = currentSnapshot.Gateway;
            Task.Run(delegate
            {
                double rMs = -1;
                if (!string.IsNullOrEmpty(gw) && gw != "N/A")
                {
                    PingStats ps = NetworkEngine.PingHost(gw, 1);
                    rMs = ps.Received > 0 ? ps.AvgMs : -1;
                }
                PingStats inet = NetworkEngine.PingHost("1.1.1.1", 1);
                double iMs = inet.Received > 0 ? inet.AvgMs : -1;
                if (!IsDisposed) BeginInvoke(new Action(delegate { sparkline.AddSample(rMs, iMs); }));
            });
        }

        private void RunTracerouteAsync()
        {
            string target = txtTraceTarget.Text.Trim();
            if (string.IsNullOrEmpty(target)) target = "1.1.1.1";
            lvTrace.Items.Clear();
            lvTrace.Items.Add(new ListViewItem(new string[] { "...", target, "...", "Running traceroute (up to 15 hops)..." }));
            Task.Run(delegate
            {
                List<TracerouteHop> hops = NetworkEngine.RunTraceroute(target, 15);
                if (!IsDisposed)
                {
                    BeginInvoke(new Action(delegate
                    {
                        currentSnapshot.TracerouteHops = hops;
                        lvTrace.BeginUpdate();
                        lvTrace.Items.Clear();
                        foreach (TracerouteHop h in hops)
                            lvTrace.Items.Add(new ListViewItem(new string[] { h.Hop.ToString(), h.Address, h.RttMs >= 0 ? h.RttMs + " ms" : "*", h.Status }));
                        lvTrace.EndUpdate();
                    }));
                }
            });
        }

        private void ExecuteRepairAsync(string key, string label)
        {
            string adapter = currentSnapshot.AdapterName.Replace("\"", "");
            if (key == "auto_fix")
            {
                List<string> cmds = new List<string> { "ipconfig /flushdns", "netsh interface ip delete arpcache" };
                if (currentSnapshot.ProxyEnabled)
                {
                    cmds.Add("reg add \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings\" /v ProxyEnable /t REG_DWORD /d 0 /f");
                    cmds.Add("netsh winhttp reset proxy");
                }
                if (currentSnapshot.IsApipa || currentSnapshot.RouterLossPct >= 100)
                {
                    cmds.Add("ipconfig /release");
                    cmds.Add("ipconfig /renew");
                }
                if ((currentSnapshot.DnsTimeMs < 0 || currentSnapshot.DnsTimeMs > 250) && adapter != "N/A")
                {
                    cmds.Add("netsh interface ip set dns name=\"" + adapter + "\" static 1.1.1.1");
                    cmds.Add("netsh interface ip add dns name=\"" + adapter + "\" 1.0.0.1 index=2");
                }
                if (currentSnapshot.InternetLossPct >= 100)
                {
                    cmds.Add("netsh winsock reset");
                    cmds.Add("netsh int ip reset");
                }
                RunRepairBatchAsync(label, cmds.ToArray(), true);
                return;
            }

            if (key == "reset_firewall")
            {
                if (MessageBox.Show("This resets Windows Firewall rules to system defaults. Continue?", "Confirm Firewall Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }

            string[] commands;
            switch (key)
            {
                case "flush_dns": commands = new string[] { "ipconfig /flushdns", "ipconfig /registerdns" }; break;
                case "renew_ip": commands = new string[] { "ipconfig /release", "ipconfig /renew" }; break;
                case "clear_arp": commands = new string[] { "netsh interface ip delete arpcache" }; break;
                case "reset_winsock": commands = new string[] { "netsh winsock reset" }; break;
                case "reset_tcpip": commands = new string[] { "netsh int ip reset" }; break;
                case "dns_cloudflare": commands = new string[] { "netsh interface ip set dns name=\"" + adapter + "\" static 1.1.1.1", "netsh interface ip add dns name=\"" + adapter + "\" 1.0.0.1 index=2", "ipconfig /flushdns" }; break;
                case "dns_google": commands = new string[] { "netsh interface ip set dns name=\"" + adapter + "\" static 8.8.8.8", "netsh interface ip add dns name=\"" + adapter + "\" 8.8.4.4 index=2", "ipconfig /flushdns" }; break;
                case "dns_auto": commands = new string[] { "netsh interface ip set dns name=\"" + adapter + "\" dhcp", "ipconfig /flushdns" }; break;
                case "reset_proxy": commands = new string[] { "reg add \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings\" /v ProxyEnable /t REG_DWORD /d 0 /f", "netsh winhttp reset proxy" }; break;
                case "restart_adapter": commands = new string[] { "netsh interface set interface name=\"" + adapter + "\" admin=disabled", "timeout /t 2 /nobreak >nul", "netsh interface set interface name=\"" + adapter + "\" admin=enabled" }; break;
                case "reset_firewall": commands = new string[] { "netsh advfirewall reset" }; break;
                default: return;
            }
            RunRepairBatchAsync(label, commands, false);
        }

        private void RunRepairBatchAsync(string label, string[] commands, bool rescanAfter)
        {
            AppendConsole("[" + DateTime.Now.ToString("HH:mm:ss") + "] Running: " + label + " ...");
            Task.Run(delegate
            {
                string output = NetworkEngine.RunAdminBatch(commands, 30000);
                if (!IsDisposed)
                {
                    BeginInvoke(new Action(delegate
                    {
                        AppendConsole(output);
                        AppendConsole("[" + DateTime.Now.ToString("HH:mm:ss") + "] Finished: " + label + "\r\n");
                        currentSnapshot.FixesApplied.Add(DateTime.Now.ToString("HH:mm:ss") + " - " + label);
                        if (rescanAfter) RunDiagnosticsAsync();
                    }));
                }
            });
        }

        private void AppendConsole(string text)
        {
            txtConsole.AppendText(text + "\r\n");
            txtConsole.SelectionStart = txtConsole.TextLength;
            txtConsole.ScrollToCaret();
        }

        private void OpenRouterInBrowser()
        {
            string raw = txtRouterAddr.Text.Trim();
            if (string.IsNullOrEmpty(raw))
                raw = currentSnapshot.Gateway != "N/A" ? currentSnapshot.Gateway : "";
            if (string.IsNullOrEmpty(raw))
            {
                MessageBox.Show("No router gateway detected yet. Run diagnostics or enter your router IP.", "NetPulse");
                return;
            }
            string url = raw.Contains("://") ? raw : NetworkEngine.BuildGatewayUri(raw, Uri.UriSchemeHttp, 80);
            try { Process.Start(url); }
            catch (Exception ex) { MessageBox.Show("Could not open browser: " + ex.Message, "NetPulse"); }
        }

        private void DetectRouterLoginAsync()
        {
            string addr = txtRouterAddr.Text.Trim();
            txtRouterOut.Text = "Inspecting login method & session headers on " + addr + " ...";
            Task.Run(delegate
            {
                string res = NetworkEngine.DetectRouterLogin(addr);
                if (!IsDisposed) BeginInvoke(new Action(delegate { txtRouterOut.Text = res; }));
            });
        }

        private void OpenRouterAppWindow()
        {
            string raw = txtRouterAddr.Text.Trim();
            if (string.IsNullOrEmpty(raw)) raw = currentSnapshot.Gateway != "N/A" ? currentSnapshot.Gateway : "";
            if (string.IsNullOrEmpty(raw))
            {
                MessageBox.Show("No router gateway detected yet. Run diagnostics or enter your router IP.", "NetPulse");
                return;
            }
            string url = raw.Contains("://") ? raw : NetworkEngine.BuildGatewayUri(raw, Uri.UriSchemeHttp, 80);
            try { txtRouterOut.Text = NetworkEngine.LaunchRouterAppWindow(url); }
            catch (Exception ex) { MessageBox.Show("Could not open router window: " + ex.Message, "NetPulse"); }
        }

        private void TestRouterLoginAsync()
        {
            string addr = txtRouterAddr.Text.Trim();
            string user = txtRouterUser.Text.Trim();
            string pass = txtRouterPass.Text;
            string mode = cmbAuthMode != null && cmbAuthMode.SelectedItem != null ? cmbAuthMode.SelectedItem.ToString() : "Auto-Detect";
            txtRouterOut.Text = "Authenticating (" + mode + ") to " + addr + " with browser headers & session cookies...";
            Task.Run(delegate
            {
                string res = NetworkEngine.TestRouterLogin(addr, user, pass, mode);
                if (!IsDisposed) BeginInvoke(new Action(delegate { txtRouterOut.Text = res; }));
            });
        }

        private void ScanWifiAsync()
        {
            lvWifi.Items.Clear();
            lvWifi.Items.Add(new ListViewItem(new string[] { "Scanning nearby Wi-Fi networks...", "", "", "", "" }));
            Task.Run(delegate
            {
                List<WifiNetwork> list = NetworkEngine.ScanWifiNetworks();
                if (!IsDisposed)
                {
                    BeginInvoke(new Action(delegate
                    {
                        lvWifi.BeginUpdate();
                        lvWifi.Items.Clear();
                        if (list.Count == 0) lvWifi.Items.Add(new ListViewItem(new string[] { "No Wi-Fi networks found (or no wireless adapter)", "", "", "", "" }));
                        else foreach (WifiNetwork w in list) lvWifi.Items.Add(new ListViewItem(new string[] { w.Ssid, w.Signal, w.Auth, w.Channel, w.Radio }));
                        lvWifi.EndUpdate();
                    }));
                }
            });
        }

        private void ConnectWifiAsync()
        {
            string ssid = txtWifiSsid.Text.Trim();
            txtRouterOut.Text = "Connecting to saved Wi-Fi profile '" + ssid + "' ...";
            Task.Run(delegate
            {
                string res = NetworkEngine.ConnectWifiProfile(ssid);
                if (!IsDisposed) BeginInvoke(new Action(delegate { txtRouterOut.Text = res + "\r\n(For new networks requiring a password, use 'Windows Wi-Fi Settings'.)"; }));
            });
        }

        private void RefreshReportPreview()
        {
            if (txtReportPreview != null) txtReportPreview.Text = NetworkEngine.BuildTextReport(currentSnapshot);
        }

        private void ExportReport(string format)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = format == "html" ? "HTML Report (*.html)|*.html" : "Text Report (*.txt)|*.txt";
                sfd.FileName = "NetPulse_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "." + format;
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    string content = format == "html" ? NetworkEngine.BuildHtmlReport(currentSnapshot) : NetworkEngine.BuildTextReport(currentSnapshot);
                    File.WriteAllText(sfd.FileName, content, Encoding.UTF8);
                    if (format == "html") { try { Process.Start(sfd.FileName); } catch { } }
                    else MessageBox.Show("Report saved to:\n" + sfd.FileName, "NetPulse", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
