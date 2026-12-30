using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

class Server
{
    public string Name;
    public string Address;
    public override string ToString() { return Name + "  (" + Address + ")"; }
}

class Launcher : Form
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CrmpLauncher");
    static readonly string ServersFile = Path.Combine(Dir, "servers.txt");
    static readonly string SettingsFile = Path.Combine(Dir, "settings.txt");

    ListBox list = new ListBox();
    TextBox nick = new TextBox();
    TextBox client = new TextBox();

    Launcher()
    {
        Text = "CRMP Launcher";
        ClientSize = new Size(440, 380);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 26, 32);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        AddLabel("Ник (Имя_Фамилия):", 20, 15);
        nick.SetBounds(20, 38, 400, 26);

        AddLabel("Серверы:", 20, 72);
        list.SetBounds(20, 95, 400, 130);

        Button add = MakeButton("Добавить сервер", 20, 232, 195);
        add.Click += delegate { AddServer(); };
        Button remove = MakeButton("Удалить", 225, 232, 195);
        remove.Click += delegate
        {
            if (list.SelectedIndex >= 0) { list.Items.RemoveAt(list.SelectedIndex); Save(); }
        };

        AddLabel("Клиент игры (samp.exe):", 20, 275);
        client.SetBounds(20, 298, 300, 26);
        Button browse = MakeButton("Выбрать", 330, 296, 90);
        browse.Click += delegate
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = "Программы (*.exe)|*.exe";
            if (d.ShowDialog() == DialogResult.OK) { client.Text = d.FileName; Save(); }
        };

        Button join = MakeButton("ЗАЙТИ НА СЕРВЕР", 20, 332, 400);
        join.BackColor = Color.FromArgb(40, 120, 220);
        join.Click += delegate { Join(); };

        Controls.Add(nick);
        Controls.Add(list);
        Controls.Add(client);
        FormClosing += delegate { Save(); };
        Load_();
    }

    void AddLabel(string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.AutoSize = true;
        l.Location = new Point(x, y);
        Controls.Add(l);
    }

    Button MakeButton(string text, int x, int y, int w)
    {
        Button b = new Button();
        b.Text = text;
        b.FlatStyle = FlatStyle.Flat;
        b.BackColor = Color.FromArgb(48, 52, 64);
        b.SetBounds(x, y, w, 32);
        Controls.Add(b);
        return b;
    }

    void Load_()
    {
        if (File.Exists(ServersFile))
        {
            foreach (string line in File.ReadAllLines(ServersFile, Encoding.UTF8))
            {
                string[] p = line.Split('|');
                if (p.Length == 2) list.Items.Add(new Server { Name = p[0], Address = p[1] });
            }
        }
        else list.Items.Add(new Server { Name = "Мой первый сервер", Address = "127.0.0.1:7777" });

        if (File.Exists(SettingsFile))
        {
            string[] s = File.ReadAllLines(SettingsFile, Encoding.UTF8);
            if (s.Length > 0) nick.Text = s[0];
            if (s.Length > 1) client.Text = s[1];
        }
        if (list.Items.Count > 0) list.SelectedIndex = 0;
    }

    void Save()
    {
        Directory.CreateDirectory(Dir);
        List<string> lines = new List<string>();
        foreach (Server s in list.Items) lines.Add(s.Name + "|" + s.Address);
        File.WriteAllLines(ServersFile, lines.ToArray(), Encoding.UTF8);
        File.WriteAllLines(SettingsFile, new string[] { nick.Text, client.Text }, Encoding.UTF8);
    }

    static bool ValidAddress(string a)
    {
        Match m = Regex.Match(a, @"^[A-Za-z0-9.\-]+:(\d{1,5})$");
        if (!m.Success) return false;
        int port = int.Parse(m.Groups[1].Value);
        return port > 0 && port <= 65535;
    }

    void AddServer()
    {
        Form f = new Form();
        f.Text = "Новый сервер";
        f.ClientSize = new Size(300, 160);
        f.FormBorderStyle = FormBorderStyle.FixedDialog;
        f.StartPosition = FormStartPosition.CenterParent;
        f.MaximizeBox = false;
        f.MinimizeBox = false;
        Label l1 = new Label { Text = "Название", Left = 15, Top = 10, AutoSize = true };
        TextBox name = new TextBox { Left = 15, Top = 32, Width = 270 };
        Label l2 = new Label { Text = "Адрес (ip:порт)", Left = 15, Top = 62, AutoSize = true };
        TextBox addr = new TextBox { Left = 15, Top = 84, Width = 270 };
        Button ok = new Button { Text = "Добавить", Left = 185, Top = 118, Width = 100, Height = 30, DialogResult = DialogResult.OK };
        f.Controls.AddRange(new Control[] { l1, name, l2, addr, ok });
        f.AcceptButton = ok;
        if (f.ShowDialog(this) != DialogResult.OK) return;

        string a = addr.Text.Trim();
        if (!ValidAddress(a)) { MessageBox.Show("Адрес нужен в виде 123.45.67.89:7777"); return; }
        string n = name.Text.Replace("|", "").Trim();
        list.Items.Add(new Server { Name = n.Length > 0 ? n : a, Address = a });
        list.SelectedIndex = list.Items.Count - 1;
        Save();
    }

    void Join()
    {
        Server s = list.SelectedItem as Server;
        if (s == null) { MessageBox.Show("Выбери сервер"); return; }
        if (!Regex.IsMatch(nick.Text, @"^[A-Za-z0-9_\[\]\.]{3,20}$")) { MessageBox.Show("Ник: 3-20 символов, латиница, цифры и _"); return; }
        if (!ValidAddress(s.Address)) { MessageBox.Show("Неверный адрес сервера"); return; }
        if (!File.Exists(client.Text)) { MessageBox.Show("Сначала выбери samp.exe из папки игры"); return; }
        Save();
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\SAMP"))
                k.SetValue("PlayerName", nick.Text);
            ProcessStartInfo p = new ProcessStartInfo(client.Text, s.Address);
            p.WorkingDirectory = Path.GetDirectoryName(client.Text);
            Process.Start(p);
        }
        catch (Exception e) { MessageBox.Show("Не получилось запустить: " + e.Message); }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new Launcher());
    }
}
