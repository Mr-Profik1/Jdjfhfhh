using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        ClientSize = new Size(800, 450);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Panel_;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        DoubleBuffered = true;

        AddLabel("СЕРВЕРЫ", 440, 24);
        list.SetBounds(440, 48, 336, 156);
        list.DrawMode = DrawMode.OwnerDrawFixed;
        list.ItemHeight = 52;
        list.BorderStyle = BorderStyle.None;
        list.BackColor = Panel_;
        list.DrawItem += DrawServer;

        Button add = MakeButton("+ Добавить", 440, 212, 164);
        add.Click += delegate { AddServer(); };
        Button remove = MakeButton("Удалить", 612, 212, 164);
        remove.Click += delegate
        {
            if (list.SelectedIndex >= 0) { list.Items.RemoveAt(list.SelectedIndex); Save(); }
        };

        AddLabel("НИК (Имя_Фамилия)", 440, 258);
        Style(nick, 440, 282, 336);

        AddLabel("КЛИЕНТ ИГРЫ (samp.exe)", 440, 318);
        Style(client, 440, 342, 240);
        Button browse = MakeButton("Выбрать", 688, 338, 88);
        browse.Click += delegate
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = "Программы (*.exe)|*.exe";
            if (d.ShowDialog() == DialogResult.OK) { client.Text = d.FileName; Save(); }
        };

        Button join = MakeButton("ИГРАТЬ", 440, 386, 336);
        join.Height = 48;
        join.BackColor = Accent;
        join.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        join.Click += delegate { Join(); };

        Controls.Add(list);
        FormClosing += delegate { Save(); };
        Load_();
    }

    static readonly Color Panel_ = Color.FromArgb(18, 18, 24);
    static readonly Color Card = Color.FromArgb(34, 34, 44);
    static readonly Color Accent = Color.FromArgb(220, 40, 55);

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle art = new Rectangle(0, 0, 416, 450);
        using (LinearGradientBrush sky = new LinearGradientBrush(art, Color.FromArgb(20, 14, 48), Color.FromArgb(150, 36, 66), 90f))
            g.FillRectangle(sky, art);
        using (SolidBrush moon = new SolidBrush(Color.FromArgb(255, 232, 190)))
            g.FillEllipse(moon, 300, 40, 64, 64);

        Random r = new Random(7);
        using (SolidBrush house = new SolidBrush(Color.FromArgb(14, 12, 24)))
        using (SolidBrush window = new SolidBrush(Color.FromArgb(255, 200, 90)))
        {
            for (int x = 0; x < 416; x += 52)
            {
                int h = r.Next(90, 220), top = 450 - h;
                g.FillRectangle(house, x, top, Math.Min(48, 416 - x), h);
                for (int wy = top + 12; wy < 432; wy += 20)
                    for (int wx = x + 8; wx < x + 40; wx += 14)
                        if (r.Next(4) == 0) g.FillRectangle(window, wx, wy, 6, 8);
            }
        }

        using (Font big = new Font("Segoe UI", 40, FontStyle.Bold))
        using (Font small = new Font("Segoe UI", 11))
        using (SolidBrush red = new SolidBrush(Accent))
        {
            g.DrawString("CRMP", big, Brushes.White, 24, 30);
            g.FillRectangle(red, 32, 112, 90, 5);
            g.DrawString("ролевой лаунчер для своих", small, Brushes.White, 28, 126);
        }
    }

    void DrawServer(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        Server s = (Server)list.Items[e.Index];
        bool on = (e.State & DrawItemState.Selected) != 0;
        Rectangle card = new Rectangle(e.Bounds.X, e.Bounds.Y + 2, e.Bounds.Width, e.Bounds.Height - 4);
        using (SolidBrush back = new SolidBrush(Panel_)) e.Graphics.FillRectangle(back, e.Bounds);
        using (SolidBrush fill = new SolidBrush(Card)) e.Graphics.FillRectangle(fill, card);
        if (on) using (SolidBrush red = new SolidBrush(Accent)) e.Graphics.FillRectangle(red, card.X, card.Y, 5, card.Height);
        using (Font bold = new Font("Segoe UI", 11, FontStyle.Bold))
            e.Graphics.DrawString(s.Name, bold, Brushes.White, card.X + 16, card.Y + 4);
        e.Graphics.DrawString(s.Address, Font, Brushes.Gray, card.X + 16, card.Y + 25);
    }

    void Style(TextBox t, int x, int y, int w)
    {
        t.BorderStyle = BorderStyle.FixedSingle;
        t.BackColor = Card;
        t.ForeColor = Color.White;
        t.SetBounds(x, y, w, 26);
        Controls.Add(t);
    }

    void AddLabel(string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.AutoSize = true;
        l.ForeColor = Color.Silver;
        l.Location = new Point(x, y);
        Controls.Add(l);
    }

    Button MakeButton(string text, int x, int y, int w)
    {
        Button b = new Button();
        b.Text = text;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = Card;
        b.Cursor = Cursors.Hand;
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
