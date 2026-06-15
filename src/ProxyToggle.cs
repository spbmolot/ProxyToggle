// ProxyToggle - переключатель системного прокси Windows из трея
// Левый клик по иконке = вкл/выкл прокси. Правый клик = меню.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

class ProxyToggleApp : ApplicationContext
{
    // ===== НАСТРОЙКИ =====
    // Адрес прокси по умолчанию (используется, если рядом нет файла proxy.txt).
    // Можно поменять здесь и пересобрать, ЛИБО просто отредактировать proxy.txt.
    const string DEFAULT_PROXY = "127.0.0.1:8080";
    // =====================

    // Адрес читается из файла proxy.txt рядом с exe (если есть), иначе DEFAULT_PROXY
    static string ProxyServer()
    {
        try
        {
            string dir = System.IO.Path.GetDirectoryName(Application.ExecutablePath);
            string cfg = System.IO.Path.Combine(dir, "proxy.txt");
            if (System.IO.File.Exists(cfg))
            {
                string s = System.IO.File.ReadAllText(cfg).Trim();
                if (s.Length > 0) return s;
            }
            else
            {
                // Создаём шаблон при первом запуске, чтобы было понятно куда вписывать
                System.IO.File.WriteAllText(cfg, DEFAULT_PROXY);
            }
        }
        catch { }
        return DEFAULT_PROXY;
    }

    const string REG_PATH = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";

    NotifyIcon tray;
    MenuItem statusItem;
    MenuItem toggleItem;

    [DllImport("wininet.dll", SetLastError = true)]
    static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
    const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
    const int INTERNET_OPTION_REFRESH = 37;

    public ProxyToggleApp()
    {
        tray = new NotifyIcon();
        tray.Visible = true;
        tray.MouseClick += OnTrayClick;

        statusItem = new MenuItem("...") { Enabled = false };
        toggleItem = new MenuItem("Переключить", (s, e) => Toggle());
        var exitItem = new MenuItem("Выход", (s, e) => ExitApp());
        tray.ContextMenu = new ContextMenu(new[] { statusItem, toggleItem, new MenuItem("-"), exitItem });

        UpdateUI();
    }

    void OnTrayClick(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Toggle();
    }

    bool IsProxyEnabled()
    {
        using (var key = Registry.CurrentUser.OpenSubKey(REG_PATH))
        {
            if (key == null) return false;
            object v = key.GetValue("ProxyEnable");
            return v != null && Convert.ToInt32(v) == 1;
        }
    }

    void Toggle()
    {
        bool enable = !IsProxyEnabled();
        using (var key = Registry.CurrentUser.OpenSubKey(REG_PATH, true))
        {
            if (enable)
            {
                key.SetValue("ProxyServer", ProxyServer(), RegistryValueKind.String);
                key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
            }
            else
            {
                key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
            }
        }
        // Сообщаем системе, что настройки изменились (применяется сразу, без перезагрузки)
        InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
        InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);

        UpdateUI();
        tray.ShowBalloonTip(1500, "ProxyToggle",
            enable ? "Прокси ВКЛЮЧЁН (" + ProxyServer() + ")" : "Прокси выключен",
            enable ? ToolTipIcon.Info : ToolTipIcon.None);
    }

    void UpdateUI()
    {
        bool on = IsProxyEnabled();
        tray.Icon = MakeIcon(on);
        tray.Text = on ? "Прокси: ВКЛ (" + ProxyServer() + ")" : "Прокси: выкл";
        statusItem.Text = on ? "● Прокси включён" : "○ Прокси выключен";
        toggleItem.Text = on ? "Выключить прокси" : "Включить прокси";
    }

    // Рисуем иконку: зелёный кружок = вкл, серый = выкл
    Icon MakeIcon(bool on)
    {
        using (var bmp = new Bitmap(32, 32))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            Color main = on ? Color.FromArgb(46, 204, 113) : Color.FromArgb(130, 130, 130);
            using (var brush = new SolidBrush(main))
                g.FillEllipse(brush, 3, 3, 26, 26);
            using (var pen = new Pen(Color.White, 3))
            {
                if (on)
                {
                    // галочка
                    g.DrawLines(pen, new[] { new Point(9, 16), new Point(14, 21), new Point(23, 11) });
                }
                else
                {
                    // вертикальная чёрточка (символ питания)
                    g.DrawLine(pen, 16, 9, 16, 17);
                }
            }
            IntPtr h = bmp.GetHicon();
            return Icon.FromHandle(h);
        }
    }

    void ExitApp()
    {
        tray.Visible = false;
        tray.Dispose();
        Application.Exit();
    }

    [STAThread]
    static void Main()
    {
        // Не даём запустить вторую копию
        bool created;
        using (var mutex = new System.Threading.Mutex(true, "ProxyToggle_SingleInstance", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.Run(new ProxyToggleApp());
        }
    }
}
