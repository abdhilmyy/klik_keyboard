using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Klik Keyboard")]
[assembly: System.Reflection.AssemblyVersion("1.10.2.0")]

[assembly: System.Reflection.AssemblyCompany("M.ABD.H Corporation")]
[assembly: System.Reflection.AssemblyProduct("Klik Keyboard")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (c) 2026 M.ABD.H Corporation")]

class App : Form
{
    delegate IntPtr Hook(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, Hook fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct Format { public ushort tag, channels; public uint rate, bytes; public ushort align, bits, extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header { public IntPtr data; public uint length, recorded; public IntPtr user; public uint flags, loops; public IntPtr next, reserved; }
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int dev, ref Format f, IntPtr cb, IntPtr inst, int flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

    // Keep six audio voices ready so rapid keystrokes can overlap.
    const int Voices = 6, MaxBytes = 32000, SoundCount = 54;
    static readonly int Size_ = Marshal.SizeOf(typeof(Header));
    IntPtr[] dev = new IntPtr[Voices], hdr = new IntPtr[Voices], buf = new IntPtr[Voices];
    int voice, sound;
    int[] order;
    bool ready;

    struct SwitchProfile
    {
        public double click, body, ring, clickTime, bodyTime;
        public int clickHz, bodyHz, ringHz;

        public SwitchProfile(double click, double body, double ring, double clickTime, double bodyTime,
            int clickHz, int bodyHz, int ringHz)
        {
            this.click = click; this.body = body; this.ring = ring;
            this.clickTime = clickTime; this.bodyTime = bodyTime;
            this.clickHz = clickHz; this.bodyHz = bodyHz; this.ringHz = ringHz;
        }
    }

    static readonly int[] SwitchSoundIds = { 0, 5, 20, 21, 22, 23,
        30,31,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47,48,49,50,51,52,53 };
    static readonly SwitchProfile[] SwitchProfiles = {
        new SwitchProfile(.88,.52,.24,.0015,.0045,3300,430,1850), // Mechanical Blue
        new SwitchProfile(.10,.62,.10,.0015,.0045,2200,310,950), // Red
        new SwitchProfile(.35,.62,.15,.0020,.0045,2600,380,1300), // Brown
        new SwitchProfile(.92,.82,.38,.0010,.0035,2600,520,1450), // Buckling Spring
        new SwitchProfile(.08,.80,.14,.0015,.0040,1900,300,900), // Creamy Linear
        new SwitchProfile(.18,.58,.20,.0020,.0040,2100,450,1250), // Topre
        new SwitchProfile(.10,.82,.12,.0015,.0050,2000,270,850), // MX Black
        new SwitchProfile(.34,.72,.18,.0020,.0045,2500,420,1200), // MX Clear
        new SwitchProfile(.96,.72,.34,.0010,.0035,3000,470,1700), // MX Green
        new SwitchProfile(.82,.64,.30,.0012,.0038,3200,410,1800), // MX White
        new SwitchProfile(.06,.48,.06,.0020,.0050,1700,250,650), // Silent Red
        new SwitchProfile(.05,.62,.06,.0020,.0050,1600,240,600), // Silent Black
        new SwitchProfile(.14,.55,.16,.0015,.0035,2700,360,1450), // Speed Silver
        new SwitchProfile(.10,.76,.17,.0015,.0040,2100,330,1050), // Gateron Yellow
        new SwitchProfile(.10,.70,.14,.0015,.0040,1950,320,950), // Gateron Milky Red
        new SwitchProfile(.50,.68,.22,.0020,.0045,2700,420,1450), // Baby Kangaroo
        new SwitchProfile(.94,.74,.34,.0010,.0035,3400,480,1850), // Box White
        new SwitchProfile(1.0,.82,.42,.0010,.0035,3600,500,1950), // Box Jade
        new SwitchProfile(.11,.68,.12,.0015,.0040,2000,320,900), // Box Red
        new SwitchProfile(.40,.68,.19,.0020,.0045,2500,390,1250), // Box Brown
        new SwitchProfile(.57,.66,.25,.0015,.0038,2850,400,1550), // Speed Copper
        new SwitchProfile(.90,.72,.32,.0010,.0035,3150,460,1750), // Outemu Blue
        new SwitchProfile(.91,.70,.33,.0010,.0035,3250,450,1800), // Razer Green
        new SwitchProfile(.09,.58,.11,.0015,.0040,1900,290,850), // Razer Yellow
        new SwitchProfile(.72,.58,.28,.0010,.0035,2800,500,1600), // Alps Blue
        new SwitchProfile(.45,.70,.20,.0020,.0045,2650,410,1350), // Zealios
        new SwitchProfile(.54,.74,.24,.0018,.0042,2750,430,1450), // Holy Panda
        new SwitchProfile(.42,.64,.20,.0015,.0035,2450,390,1200), // Romer-G
        new SwitchProfile(.04,.78,.08,.0015,.0045,1700,260,650), // Lekker
        new SwitchProfile(.08,.54,.12,.0012,.0030,2100,340,1000) // Choc Red
    };

    void OpenAudio()
    {
        Format f = new Format();
        f.tag = 1; f.channels = 1; f.rate = 44100; f.bytes = 88200; f.align = 2; f.bits = 16;
        for (int i = 0; i < Voices; i++)
        {
            if (waveOutOpen(out dev[i], -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0)
            { MessageBox.Show("Could not open the audio device."); return; }
            hdr[i] = Marshal.AllocHGlobal(Size_);
            buf[i] = Marshal.AllocHGlobal(MaxBytes);
        }
        ready = true;
    }

    ComboBox list = new ComboBox();
    TrackBar vol = new TrackBar();
    CheckBox on = new CheckBox();
    NotifyIcon tray = new NotifyIcon();
    Hook proc, mouseProc;
    IntPtr hook, mouseHook;
    CheckBox mouse = new CheckBox();
    Dictionary<int, bool> held = new Dictionary<int, bool>();

    App()
    {
        Text = "Klik Keyboard";
        ClientSize = new Size(320, 378);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        Icon = LoadIcon(SystemInformation.IconSize);

        on.Text = "Sound enabled"; on.Checked = true; on.SetBounds(20, 12, 200, 26);
        Label a = new Label(); a.Text = "Choose a sound"; a.SetBounds(20, 104, 200, 22);
        list.DropDownStyle = ComboBoxStyle.DropDownList; list.SetBounds(20, 128, 280, 28);
        list.KeyPress += delegate(object o, KeyPressEventArgs e) { if (!char.IsControl(e.KeyChar)) e.Handled = true; };
        Label b = new Label(); b.Text = "Volume"; b.SetBounds(20, 166, 200, 22);
        vol.Maximum = 100; vol.Value = 60; vol.TickFrequency = 10; vol.SetBounds(14, 190, 292, 45);
        TextBox test = new TextBox(); test.SetBounds(20, 274, 280, 28);
        Label c = new Label(); c.Text = "Auto-saved. Closing keeps it running.";
        c.ForeColor = Color.Gray; c.SetBounds(20, 306, 300, 22);
        Controls.AddRange(new Control[] { on, a, list, b, vol, test, c, mouse });
        mouse.Text = "Also play on mouse clicks"; mouse.SetBounds(20, 238, 280, 26);

        sound = Math.Max(0, Math.Min(SoundCount - 1, (int)Reg("sound", 0)));
        vol.Value = Math.Max(0, Math.Min(100, (int)Reg("volume", 60)));
        on.Checked = (int)Reg("enabled", 1) == 1;
        mouse.Checked = (int)Reg("mouse", 0) == 1;
        mouse.CheckedChanged += delegate { Save(); };
        list.SelectedIndexChanged += delegate { Save(); };
        vol.ValueChanged += delegate { Save(); };
        on.CheckedChanged += delegate { Save(); };
        // The X button hides the window; exit from the tray menu.
        FormClosing += delegate(object o, FormClosingEventArgs e) {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };

        list.SelectedIndexChanged += delegate { Build(); Play(); };
        vol.ValueChanged += delegate { Build(); };

        tray.Icon = LoadIcon(SystemInformation.SmallIconSize); tray.Visible = true; tray.Text = "Klik Keyboard";
        ContextMenu m = new ContextMenu();
        m.MenuItems.Add("Open", delegate { Open(); });
        m.MenuItems.Add("On / Off", delegate { on.Checked = !on.Checked; });
        m.MenuItems.Add("Exit", delegate { Application.Exit(); });
        tray.ContextMenu = m;
        tray.DoubleClick += delegate { Open(); };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) Hide(); };

        Label g = new Label(); g.SetBounds(20, 342, 90, 22);
        ComboBox lang = new ComboBox(); lang.DropDownStyle = ComboBoxStyle.DropDownList;
        lang.SetBounds(120, 338, 180, 28);
        lang.Items.AddRange(new object[] { "English", "Bahasa Indonesia" });
        lang.SelectedIndex = (int)Reg("lang", 0) == 1 ? 1 : 0;
        Controls.Add(g); Controls.Add(lang);
        // Sound category IDs: Game, Keyboard, Mechanical 1, Mechanical 2, Music, Nature & Objects.
        int[] cats = { 2,1,1,5,0, 2,5,5,0,4, 0,4,4,4,4, 5,5,4,5,5, 2,2,2,2,0, 0,0,0,4,5,
            2,2,2,2,2,2,2,2,2,3,3,3,3,3,3,3,3,3,3,3,3,3,3,3 };
        string[] names = null;
        bool busy = false;
        Label h = new Label(); h.SetBounds(20, 46, 200, 22);
        ComboBox group = new ComboBox(); group.DropDownStyle = ComboBoxStyle.DropDownList; group.SetBounds(20, 70, 280, 28);
        group.KeyPress += delegate(object o, KeyPressEventArgs e) { if (!char.IsControl(e.KeyChar)) e.Handled = true; };
        Action fill = delegate {
            list.Items.Clear();
            var ids = new List<int>();
            var sorted = new List<string>();
            for (int k = 0; k < cats.Length; k++) if (cats[k] == group.SelectedIndex) { ids.Add(k); sorted.Add(names[k]); }
            int[] o = ids.ToArray(); string[] t = sorted.ToArray();
            Array.Sort(t, o, StringComparer.OrdinalIgnoreCase);
            order = o;
            list.Items.AddRange(t);
            list.SelectedIndex = Math.Max(0, Array.IndexOf(order, sound));
        };
        group.SelectedIndexChanged += delegate { if (!busy && group.SelectedIndex >= 0) fill(); };
        Controls.Add(h); Controls.Add(group);
        Action apply = delegate {
            bool id = lang.SelectedIndex == 1;
            on.Text = id ? "Suara aktif" : "Sound enabled";
            a.Text = id ? "Pilih suara" : "Choose a sound";
            mouse.Text = id ? "Bunyi juga saat klik mouse" : "Also play on mouse clicks";
            c.Text = id ? "Otomatis tersimpan. Tutup = tetap jalan." : "Auto-saved. Closing keeps it running.";
            g.Text = id ? "Bahasa" : "Language";
            m.MenuItems[0].Text = id ? "Buka" : "Open";
            m.MenuItems[1].Text = id ? "Aktif / Mati" : "On / Off";
            m.MenuItems[2].Text = id ? "Keluar" : "Exit";
            list.Items.Clear();
            // Array indexes are persisted sound IDs; sort each category alphabetically.
            names = id
                ? new string[] { "Mechanical Blue (cetek)", "Thock (empuk, dalam)", "Mesin Tik", "Bubble Pop", "Retro 8-bit",
                    "Red Switch (halus)", "Tetes Air", "Ketukan Kayu", "Laser", "Marimba",
                    "Koin", "Hi-Hat", "Drum Kick", "Drum Snare", "Lonceng", "Gelas", "Tepuk Tangan", "Cowbell", "Jangkrik", "Pegas (boing)",
                    "Brown Switch", "Buckling Spring", "Creamy Linear", "Topre 45g", "Lompat", "Power Up", "Blip", "Ledakan", "Drum Tom", "Kodok",
                    "Cherry MX Black", "Cherry MX Clear", "Cherry MX Green", "Cherry MX White", "Cherry MX Silent Red", "Cherry MX Silent Black",
                    "Cherry MX Speed Silver", "Gateron Yellow Pro", "Gateron Milky Red", "Gateron Baby Kangaroo",
                    "Kailh Box White", "Kailh Box Jade", "Kailh Box Red", "Kailh Box Brown", "Kailh Speed Copper",
                    "Outemu Blue", "Razer Green", "Razer Yellow", "Alps SKCM Blue", "Zealios V2", "Holy Panda",
                    "Logitech Romer-G Tactile", "Wooting Lekker Linear", "Kailh Choc Red" }
                : new string[] { "Mechanical Blue (clicky)", "Thock (soft, deep)", "Typewriter", "Bubble Pop", "Retro 8-bit",
                    "Red Switch (quiet)", "Water Drop", "Wood Knock", "Laser", "Marimba",
                    "Coin", "Hi-Hat", "Kick Drum", "Snare Drum", "Bell", "Glass", "Clap", "Cowbell", "Cricket", "Spring (boing)",
                    "Brown Switch", "Buckling Spring", "Creamy Linear", "Topre 45g", "Jump", "Power Up", "Blip", "Explosion", "Tom Drum", "Frog",
                    "Cherry MX Black", "Cherry MX Clear", "Cherry MX Green", "Cherry MX White", "Cherry MX Silent Red", "Cherry MX Silent Black",
                    "Cherry MX Speed Silver", "Gateron Yellow Pro", "Gateron Milky Red", "Gateron Baby Kangaroo",
                    "Kailh Box White", "Kailh Box Jade", "Kailh Box Red", "Kailh Box Brown", "Kailh Speed Copper",
                    "Outemu Blue", "Razer Green", "Razer Yellow", "Alps SKCM Blue", "Zealios V2", "Holy Panda",
                    "Logitech Romer-G Tactile", "Wooting Lekker Linear", "Kailh Choc Red" };
            busy = true;
            group.Items.Clear();
            group.Items.AddRange(id ? new object[] { "Game", "Keyboard Biasa", "Mechanical 1", "Mechanical 2", "Musik", "Alam & Benda" }
                : new object[] { "Game", "Keyboard", "Mechanical 1", "Mechanical 2", "Music", "Nature & Objects" });
            group.SelectedIndex = cats[sound];
            busy = false;
            h.Text = id ? "Kategori" : "Category";
            fill();
        };
        apply();
        lang.SelectedIndexChanged += delegate { apply(); Save("lang", lang.SelectedIndex); };
        OpenAudio();
        Action percent = delegate { b.Text = "Volume: " + vol.Value + "%"; };
        percent();
        vol.ValueChanged += delegate { percent(); };
        Build();
        proc = OnKey;
        hook = SetWindowsHookEx(13, proc, GetModuleHandle(Process.GetCurrentProcess().MainModule.ModuleName), 0);
        mouseProc = OnMouse;
        mouseHook = SetWindowsHookEx(14, mouseProc, GetModuleHandle(Process.GetCurrentProcess().MainModule.ModuleName), 0);
        if (hook == IntPtr.Zero) MessageBox.Show("Could not install the keyboard hook.");
        FormClosed += delegate { UnhookWindowsHookEx(hook); UnhookWindowsHookEx(mouseHook); tray.Dispose();
            for (int i = 0; i < Voices; i++) if (dev[i] != IntPtr.Zero) { waveOutReset(dev[i]); waveOutClose(dev[i]); } };
    }

    const string Key = @"Software\KlikKeyboard";
    static object Reg(string name, int def)
    {
        object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\" + Key, name, def);
        return v is int ? v : def;
    }
    static Icon LoadIcon(Size size)
    {
        using (var st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
            return new Icon(st, size);
    }

    static void Save(string name, int value)
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(name, value);
    }

    void Save()
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Key))
        {
            if (order != null && list.SelectedIndex >= 0) sound = order[list.SelectedIndex];
            k.SetValue("sound", sound);
            k.SetValue("volume", vol.Value);
            k.SetValue("enabled", on.Checked ? 1 : 0);
            k.SetValue("mouse", mouse.Checked ? 1 : 0);
        }
    }

    bool hidden;
    protected override void SetVisibleCore(bool value)
    {
        if (hidden) { hidden = false; CreateHandle(); value = false; }
        base.SetVisibleCore(value);
    }

    void Open() { Show(); WindowState = FormWindowState.Normal; Activate(); }

    // Detect key presses and releases only; no keystrokes are stored or transmitted.
    IntPtr OnKey(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            int vk = Marshal.ReadInt32(l);
            int msg = w.ToInt32();
            if (msg == 0x100 || msg == 0x104)
            {
                // Held keys repeat their sound, except for Shift/Ctrl/Alt/Windows.
                bool modifier = (vk >= 0x10 && vk <= 0x12) || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;
                if (on.Checked && !(modifier && held.ContainsKey(vk))) Play();
                held[vk] = true;
            }
            else held.Remove(vk);
        }
        return CallNextHookEx(hook, code, w, l);
    }

    // Detect button presses only; ignore mouse movement and scrolling.
    IntPtr OnMouse(int code, IntPtr w, IntPtr l)
    {
        int msg = w.ToInt32();
        if (code >= 0 && (msg == 0x201 || msg == 0x204 || msg == 0x207 || msg == 0x20B)
            && on.Checked && mouse.Checked) Play();
        return CallNextHookEx(mouseHook, code, w, l);
    }

    void Play()
    {
        if (!ready || vol.Value == 0) return;
        waveOutReset(dev[voice]);
        waveOutWrite(dev[voice], hdr[voice], Size_);
        voice = (voice + 1) % Voices;
    }

    // Synthesize sounds directly, without requiring audio files.
    void Build()
    {
        const int rate = 44100;
        if (list.SelectedIndex < 0 || order == null) return;
        int type = sound = order[list.SelectedIndex];
        double[] lengths = { 0.07, 0.07, 0.06, 0.11, 0.05, 0.07, 0.12, 0.07, 0.1, 0.18,
            0.15, 0.06, 0.14, 0.11, 0.18, 0.12, 0.09, 0.12, 0.1, 0.18, 0.065, 0.12, 0.07, 0.07,
            0.14, 0.18, 0.05, 0.18, 0.16, 0.14,
            0.07,0.07,0.07,0.07,0.065,0.065,0.06,0.07,0.07,0.075,0.07,0.075,
            0.07,0.07,0.06,0.07,0.07,0.06,0.075,0.07,0.07,0.065,0.06,0.055 };
        int n = (int)(rate * lengths[type]);
        int switchIndex = Array.IndexOf(SwitchSoundIds, type);
        SwitchProfile switchProfile = switchIndex >= 0 ? SwitchProfiles[switchIndex] : new SwitchProfile();
        Random r = new Random(switchIndex >= 0 ? 7 + type : 7);
        double low = 0, phase = 0;
        byte[] pcm = new byte[n * 2];
        double[] wave = new double[n];
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / rate, noise = r.NextDouble() * 2 - 1, s;
            low += 0.12 * (noise - low);
            if (switchIndex >= 0)
            {
                double clickAge = t - switchProfile.clickTime;
                double bodyAge = t - switchProfile.bodyTime;
                double clickEnv = clickAge >= 0 ? Math.Exp(-clickAge * 520) : 0;
                double bodyEnv = bodyAge >= 0 ? Math.Exp(-bodyAge * 105) : 0;
                double click = switchProfile.click * clickEnv
                    * (0.72 * (noise - low) + 0.28 * Math.Sin(2 * Math.PI * switchProfile.clickHz * clickAge));
                double body = switchProfile.body * bodyEnv
                    * (0.42 * low + 0.38 * Math.Sin(2 * Math.PI * switchProfile.bodyHz * bodyAge)
                    + 0.20 * Math.Sin(2 * Math.PI * switchProfile.bodyHz * 2.15 * bodyAge));
                double ring = switchProfile.ring * Math.Sin(2 * Math.PI * switchProfile.ringHz * t) * Math.Exp(-t * 72);
                s = click + body + ring;
            }
            else if (type == 1)
                s = 0.8 * Math.Sin(2 * Math.PI * 160 * t) * Math.Exp(-t * 70) + 1.2 * low * Math.Exp(-t * 110);
            else if (type == 2)
                s = noise * Math.Exp(-t * 250) + 0.4 * Math.Sin(2 * Math.PI * 1200 * t) * Math.Exp(-t * 90);
            else if (type == 3)
            {
                phase += 2 * Math.PI * (450 + 12000 * t) / rate;
                s = (Math.Sin(phase) + 0.3 * Math.Sin(2 * phase)) * Math.Min(1, t * 1000) * Math.Exp(-t * 25);
            }
            else if (type == 4)
                s = (Math.Sin(2 * Math.PI * (t < 0.025 ? 660 : 990) * t) > 0 ? 0.4 : -0.4);
            else if (type == 6)
            {
                phase += 2 * Math.PI * (1400 - 700 * Math.Exp(-t * 40)) / rate;
                s = Math.Sin(phase) * Math.Min(1, t * 700) * Math.Exp(-t * 30);
            }
            else if (type == 7)
                s = (Math.Sin(2 * Math.PI * 800 * t) + 0.6 * Math.Sin(2 * Math.PI * 1850 * t)) * Math.Exp(-t * 90);
            else if (type == 8)
            {
                phase += 2 * Math.PI * (300 + 2200 * Math.Exp(-t * 35)) / rate;
                s = Math.Sin(phase) * (1 - (double)i / n);
            }
            else if (type == 10)
            {
                double f = t < 0.05 ? 988 : 1319;
                s = (Math.Sin(2 * Math.PI * f * t) + 0.3 * Math.Sin(6 * Math.PI * f * t)) * Math.Exp(-Math.Max(0, t - 0.05) * 25);
            }
            else if (type == 11)
                s = (noise - low) * Math.Exp(-t * 70);
            else if (type == 12)
            {
                phase += 2 * Math.PI * (50 + 120 * Math.Exp(-t * 40)) / rate;
                s = Math.Sin(phase) * Math.Exp(-t * 25) + 0.5 * noise * Math.Exp(-t * 600);
            }
            else if (type == 13)
                s = 0.7 * noise * Math.Exp(-t * 45) + 0.6 * Math.Sin(2 * Math.PI * 190 * t) * Math.Exp(-t * 50);
            else if (type == 14)
                s = (Math.Sin(2 * Math.PI * 880 * t) + 0.6 * Math.Sin(2 * Math.PI * 2217 * t) + 0.3 * Math.Sin(2 * Math.PI * 3520 * t)) * Math.Exp(-t * 18);
            else if (type == 15)
                s = (Math.Sin(2 * Math.PI * 2637 * t) + 0.5 * Math.Sin(2 * Math.PI * 4186 * t)) * Math.Exp(-t * 35);
            else if (type == 16)
                s = (noise - low) * (t < 0.036 ? Math.Exp(-(t % 0.012) * 300) : Math.Exp(-(t - 0.036) * 70));
            else if (type == 17)
                s = ((Math.Sin(2 * Math.PI * 560 * t) > 0 ? 0.5 : -0.5) + (Math.Sin(2 * Math.PI * 845 * t) > 0 ? 0.5 : -0.5)) * Math.Exp(-t * 30);
            else if (type == 18)
                s = Math.Sin(2 * Math.PI * 4200 * t) * (Math.Sin(2 * Math.PI * 60 * t) > 0 ? 1 : 0) * Math.Exp(-t * 10);
            else if (type == 19)
            {
                phase += 2 * Math.PI * (220 + 120 * Math.Sin(2 * Math.PI * 28 * t) * Math.Exp(-t * 8)) / rate;
                s = (Math.Sin(phase) + 0.4 * Math.Sin(2 * phase)) * Math.Exp(-t * 14);
            }
            else if (type == 24)
            {
                phase += 2 * Math.PI * (250 + 3000 * t) / rate;
                s = Math.Sin(phase) > 0 ? 0.4 : -0.4;
            }
            else if (type == 25)
            {
                int[] notes = { 523, 659, 784, 1047 };
                s = Math.Sin(2 * Math.PI * notes[Math.Min(3, (int)(t / 0.045))] * t) > 0 ? 0.4 : -0.4;
            }
            else if (type == 26)
                s = Math.Sin(2 * Math.PI * 1500 * t) * Math.Exp(-t * 40);
            else if (type == 27)
                s = low * Math.Exp(-t * 18);
            else if (type == 28)
            {
                phase += 2 * Math.PI * (100 + 80 * Math.Exp(-t * 30)) / rate;
                s = Math.Sin(phase) * Math.Exp(-t * 18);
            }
            else if (type == 29)
                s = (Math.Sin(2 * Math.PI * 500 * t) + 0.4 * Math.Sin(2 * Math.PI * 1000 * t)) * (Math.Sin(2 * Math.PI * 45 * t) > 0 ? 1 : 0.1) * Math.Sin(Math.PI * i / n);
            else
                s = (Math.Sin(2 * Math.PI * 523 * t) + 0.3 * Math.Sin(2 * Math.PI * 2092 * t) * Math.Exp(-t * 40)) * Math.Exp(-t * 22);
            wave[i] = s;
        }
        // Normalize the volume and fade the tail to avoid clicks or crackling.
        double peak = 0.001;
        foreach (double x in wave) peak = Math.Max(peak, Math.Abs(x));
        // Per-sound gains were measured with A-weighting over a 200 ms window.
        double[] gain = { 1.137, 1.987, 0.916, 0.307, 0.121, 1.27, 0.266, 0.604, 0.181, 0.379,
            0.112, 0.715, 2.166, 0.871, 0.308, 0.331, 0.558, 0.305, 0.204, 0.496,
            0.908, 0.667, 0.865, 0.996, 0.09, 0.064, 0.281, 0.435, 1.077, 0.285,
            0.90,0.92,0.90,0.92,0.94,0.95,0.92,0.92,0.94,0.90,0.88,0.86,
            0.92,0.91,0.94,0.90,0.90,0.94,0.93,0.91,0.90,0.91,0.94,0.94 };
        for (int i = 0; i < n; i++)
        {
            double s = wave[i] / peak * gain[type] * Math.Min(1, (n - i) / 200.0);
            // Soft-limit peaks above 0.7 instead of hard clipping.
            if (Math.Abs(s) > 0.7) s = Math.Sign(s) * (0.7 + 0.3 * Math.Tanh((Math.Abs(s) - 0.7) / 0.3));
            s *= vol.Value / 100.0;
            short v = (short)(Math.Max(-1, Math.Min(1, s)) * 32000);
            pcm[i * 2] = (byte)v; pcm[i * 2 + 1] = (byte)(v >> 8);
        }
        if (!ready) return;
        for (int i = 0; i < Voices; i++)
        {
            waveOutReset(dev[i]);
            waveOutUnprepareHeader(dev[i], hdr[i], Size_);
            Marshal.Copy(pcm, 0, buf[i], pcm.Length);
            Header h = new Header(); h.data = buf[i]; h.length = (uint)pcm.Length;
            Marshal.StructureToPtr(h, hdr[i], false);
            waveOutPrepareHeader(dev[i], hdr[i], Size_);
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        bool first;
        var mutex = new System.Threading.Mutex(true, "KlikKeyboardApp", out first);
        var show = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "KlikKeyboardShow");
        if (!first) { show.Set(); return; }
        Application.EnableVisualStyles();
        App app = new App();
        app.hidden = Array.IndexOf(args, "/background") >= 0;
        app.HandleCreated += delegate {
            System.Threading.ThreadPool.RegisterWaitForSingleObject(show,
                delegate { app.BeginInvoke(new MethodInvoker(app.Open)); }, null, -1, false); };
        Application.Run(app);
        app.tray.Dispose();
        GC.KeepAlive(mutex);
    }
}
