using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NetPulseSetup
{
    public class SetupForm : Form
    {
        private CheckBox chkDesktop;
        private CheckBox chkStartMenu;
        private CheckBox chkLaunch;
        private ProgressBar progress;
        private Label lblStatus;
        private Button btnInstall;
        private Button btnUninstall;
        private string installDir;
        private string appExe;
        private string uninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NetPulse";

        public SetupForm(bool uninstallMode)
        {
            installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "NetPulse");
            appExe = Path.Combine(installDir, "NetPulse.exe");

            Text = uninstallMode ? "Uninstall NetPulse" : "NetPulse Setup Installer";
            Size = new Size(490, 340);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 9.5f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Controls.Add(new Label
            {
                Text = "NetPulse Installer",
                Font = new Font("Segoe UI", 17f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(26, 20),
                AutoSize = true
            });

            Controls.Add(new Label
            {
                Text = "PC & Router Network Diagnostic, Repair & Reporting Suite",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(28, 54),
                AutoSize = true
            });

            Controls.Add(new Label
            {
                Text = "Install location:\n" + installDir,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(28, 86),
                Size = new Size(430, 38)
            });

            chkStartMenu = new CheckBox { Text = "Create Start Menu shortcut", Checked = true, Location = new Point(30, 136), AutoSize = true };
            chkDesktop = new CheckBox { Text = "Create Desktop shortcut", Checked = true, Location = new Point(30, 162), AutoSize = true };
            chkLaunch = new CheckBox { Text = "Launch NetPulse after installation", Checked = true, Location = new Point(30, 188), AutoSize = true };
            Controls.Add(chkStartMenu);
            Controls.Add(chkDesktop);
            Controls.Add(chkLaunch);

            progress = new ProgressBar { Location = new Point(28, 222), Size = new Size(420, 16), Visible = false };
            Controls.Add(progress);

            lblStatus = new Label { Text = "", ForeColor = Color.FromArgb(148, 163, 184), Location = new Point(28, 244), Size = new Size(420, 20) };
            Controls.Add(lblStatus);

            btnInstall = new Button
            {
                Text = Directory.Exists(installDir) ? "Reinstall / Update" : "Install NetPulse",
                Size = new Size(165, 36), Location = new Point(283, 258),
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(56, 189, 248),
                ForeColor = Color.FromArgb(15, 23, 42), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand
            };
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Click += delegate { DoInstall(); };
            Controls.Add(btnInstall);

            btnUninstall = new Button
            {
                Text = "Uninstall",
                Size = new Size(110, 36), Location = new Point(28, 258),
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(39, 52, 73),
                ForeColor = Color.FromArgb(248, 113, 113), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand,
                Visible = File.Exists(appExe) || uninstallMode
            };
            btnUninstall.FlatAppearance.BorderSize = 0;
            btnUninstall.Click += delegate { DoUninstall(); };
            Controls.Add(btnUninstall);

            if (uninstallMode)
            {
                Shown += delegate
                {
                    if (MessageBox.Show("Remove NetPulse from this PC?", "Uninstall NetPulse", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        DoUninstall();
                };
            }
        }

        private void ExtractResource(string resName, string outPath)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s == null) throw new Exception("Embedded resource not found: " + resName);
                using (FileStream fs = File.Create(outPath))
                {
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                }
            }
        }

        private void CreateShortcut(string lnkPath, string targetPath, string desc, string iconPath)
        {
            string ps = "$s = (New-Object -ComObject WScript.Shell).CreateShortcut('" + lnkPath.Replace("'", "''") + "');" +
                        "$s.TargetPath = '" + targetPath.Replace("'", "''") + "';" +
                        "$s.WorkingDirectory = '" + Path.GetDirectoryName(targetPath).Replace("'", "''") + "';" +
                        "$s.Description = '" + desc.Replace("'", "''") + "';" +
                        "$s.IconLocation = '" + iconPath.Replace("'", "''") + ",0';" +
                        "$s.Save()";
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi)) { p.WaitForExit(8000); }
        }

        private void DoInstall()
        {
            try
            {
                btnInstall.Enabled = false;
                progress.Visible = true;
                progress.Value = 15;
                lblStatus.Text = "Creating installation folder...";
                Application.DoEvents();

                Directory.CreateDirectory(installDir);

                // Close running instance if any
                foreach (Process p in Process.GetProcessesByName("NetPulse"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }

                progress.Value = 40;
                lblStatus.Text = "Extracting NetPulse application...";
                Application.DoEvents();
                ExtractResource("NetPulse.exe", appExe);
                string icoPath = Path.Combine(installDir, "netpulse.ico");
                ExtractResource("netpulse.ico", icoPath);

                // Save copy of installer as uninstaller helper
                string uninstExe = Path.Combine(installDir, "NetPulseSetup.exe");
                try
                {
                    if (!string.Equals(Application.ExecutablePath, uninstExe, StringComparison.OrdinalIgnoreCase))
                        File.Copy(Application.ExecutablePath, uninstExe, true);
                }
                catch { }

                progress.Value = 70;
                lblStatus.Text = "Creating shortcuts...";
                Application.DoEvents();
                if (chkStartMenu.Checked)
                {
                    string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "NetPulse.lnk");
                    CreateShortcut(sm, appExe, "NetPulse Network Diagnostic & Repair Suite", icoPath);
                }
                if (chkDesktop.Checked)
                {
                    string dk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NetPulse.lnk");
                    CreateShortcut(dk, appExe, "NetPulse Network Diagnostic & Repair Suite", icoPath);
                }

                progress.Value = 90;
                lblStatus.Text = "Registering in Windows Installed Apps...";
                Application.DoEvents();
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(uninstKey))
                {
                    k.SetValue("DisplayName", "NetPulse Network Diagnostics");
                    k.SetValue("DisplayVersion", "1.0.0");
                    k.SetValue("Publisher", "NetPulse");
                    k.SetValue("DisplayIcon", icoPath);
                    k.SetValue("InstallLocation", installDir);
                    k.SetValue("UninstallString", "\"" + uninstExe + "\" /uninstall");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }

                progress.Value = 100;
                lblStatus.Text = "Installation complete!";
                btnUninstall.Visible = true;
                btnInstall.Enabled = true;

                if (chkLaunch.Checked)
                {
                    try { Process.Start(appExe); } catch { }
                    Close();
                }
                else
                {
                    MessageBox.Show("NetPulse was installed successfully!\nYou can launch it from the Start Menu or Desktop.", "NetPulse Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                btnInstall.Enabled = true;
                lblStatus.Text = "Install failed.";
                MessageBox.Show("Installation error:\n" + ex.Message, "NetPulse Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DoUninstall()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("NetPulse"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }

                string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "NetPulse.lnk");
                string dk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "NetPulse.lnk");
                try { if (File.Exists(sm)) File.Delete(sm); } catch { }
                try { if (File.Exists(dk)) File.Delete(dk); } catch { }

                try { Registry.CurrentUser.DeleteSubKeyTree(uninstKey, false); } catch { }

                try { if (File.Exists(appExe)) File.Delete(appExe); } catch { }
                string icoPath = Path.Combine(installDir, "netpulse.ico");
                try { if (File.Exists(icoPath)) File.Delete(icoPath); } catch { }

                MessageBox.Show("NetPulse has been uninstalled.", "NetPulse Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uninstall error:\n" + ex.Message, "NetPulse Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool uninstall = false;
            foreach (string a in args)
                if (a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) || a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
                    uninstall = true;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(uninstall));
        }
    }
}
