using System.Windows.Media.Animation;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Reflection;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Linq;
using System.Windows.Shapes;
using Path = System.IO.Path;

[assembly: AssemblyTitle("Z TV")]
[assembly: AssemblyProduct("Z TV")]
[assembly: AssemblyCompany("darkjoyless")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]
[assembly: AssemblyInformationalVersion("1.2")]
class ZTV
{
    Window w;
    TextBox ip, port;
    Button go, test;
    TextBlock hint, notice, state, device;
    RadioButton[] modes;
    Process mirror;
    bool closing;
    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "darkjoyless", "ZTV", "runtime-5.0.1-x64"), err = "";
    string prefs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "darkjoyless", "ZTV", "preferences.txt");
    T Get<T>(string s)
    {
        return (T)w.FindName(s);
    }

    Stream Resource(string s)
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(s);
    }

    static SolidColorBrush Brush(string s)
    {
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
    }

    bool ready, animated, wasOnline;
    Canvas[] ribbons = new Canvas[4];
    void Waves(string name, int count, double width, double height)
    {
        bool wide = name == "art";
        var c = Get<Canvas>(name);
        if (wide)
            c.Margin = new Thickness(180, 0, 0, 0);
        for (int band = 0; band < 2; band++)
        {
            var layer = new Canvas
            {
                Width = width + 105,
                Height = height + 40,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(layer, -52);
            Canvas.SetTop(layer, -20);
            c.Children.Add(layer);
            ribbons[(wide ? 0 : 2) + band] = layer;
            var shape = new StreamGeometry();
            using (var ctx = shape.Open())
            {
                for (int i = 0; i < count; i++)
                {
                    double v = (double)i / count;
                    for (int x = 0; x <= width + 104; x += 2)
                    {
                        double u = (x - 52) / width;
                        double y = band == 0 ? .55 + .25 * Math.Sin(u * 5.55 + v * 1.6) + .38 * v - .27 * u : .42 + .22 * Math.Cos(u * 6.4 + v * 1.9) + .25 * v + .12 * u;
                        Point p = new Point(x, 20 + height * y);
                        if (x == 0)
                            ctx.BeginFigure(p, false, false);
                        else
                            ctx.LineTo(p, true, true);
                    }
                }
            }

            shape.Freeze();
            layer.Children.Add(new System.Windows.Shapes.Path { Data = shape, Stroke = Brush("#FFFFFF"), StrokeThickness = wide ? .8 : .85, Opacity = band == 0 ? (wide ? .23 : .58) : (wide ? .105 : .23) });
            layer.CacheMode = new BitmapCache(1.5);
        }
    }

    DoubleAnimation Motion(double from, double to, int ms, int delay = 0)
    {
        return new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
        {
            BeginTime = TimeSpan.FromMilliseconds(delay),
            EasingFunction = new CubicEase
            {
                EasingMode = EasingMode.EaseOut
            },
            FillBehavior = FillBehavior.Stop
        };
    }

    void Float(UIElement el, int ms, double amount)
    {
        var t = new TranslateTransform();
        el.RenderTransform = t;
        var a = Motion(-amount, amount, ms);
        a.EasingFunction = new SineEase
        {
            EasingMode = EasingMode.EaseInOut
        };
        a.AutoReverse = true;
        a.RepeatBehavior = RepeatBehavior.Forever;
        Timeline.SetDesiredFrameRate(a, 30);
        t.BeginAnimation(TranslateTransform.XProperty, a);
    }

    void Sweep(bool busy)
    {
        var b = Get<Border>("shine");
        var t = new TranslateTransform();
        b.RenderTransform = t;
        b.Opacity = busy ? .65 : 1;
        var a = Motion(-155, 505, busy ? 1350 : 870);
        a.EasingFunction = new SineEase
        {
            EasingMode = EasingMode.EaseInOut
        };
        if (busy)
            a.RepeatBehavior = RepeatBehavior.Forever;
        t.X = 510;
        t.BeginAnimation(TranslateTransform.XProperty, a);
    }

    void Reveal(FrameworkElement e, int delay)
    {
        if (!animated)
            return;
        var t = new TranslateTransform();
        e.RenderTransform = t;
        var a = Motion(0, 1, 305, delay);
        var b = Motion(12, 0, 365, delay);
        if (delay > 0)
        {
            var keys = new DoubleAnimationUsingKeyFrames();
            keys.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            keys.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay))));
            keys.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay + 305)), new CubicEase { EasingMode = EasingMode.EaseOut }));
            keys.FillBehavior = FillBehavior.Stop;
            e.BeginAnimation(UIElement.OpacityProperty, keys);
            t.BeginAnimation(TranslateTransform.YProperty, b);
            return;
        }

        e.BeginAnimation(UIElement.OpacityProperty, a);
        t.BeginAnimation(TranslateTransform.YProperty, b);
    }

    void Interactive(Control el)
    {
        var scale = new ScaleTransform();
        el.RenderTransformOrigin = new Point(.5, .5);
        el.RenderTransform = scale;
        Action<double, int> zoom = (n, ms) =>
        {
            if (!animated)
                return;
            double old = scale.ScaleX;
            scale.ScaleX = scale.ScaleY = n;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Motion(old, n, ms));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Motion(old, n, ms));
        };
        el.MouseEnter += (s, e) => zoom(1.017, 155);
        el.MouseLeave += (s, e) => zoom(1, 180);
        el.PreviewMouseLeftButtonDown += (s, e) => zoom(.961, 85);
        el.PreviewMouseLeftButtonUp += (s, e) => zoom(el.IsMouseOver ? 1.017 : 1, 220);
        var r = el as RadioButton;
        if (r != null)
            r.Checked += (s, e) =>
            {
                if (!animated)
                    return;
                zoom(el.IsMouseOver ? 1.017 : 1, 175);
                el.BeginAnimation(UIElement.OpacityProperty, Motion(.62, 1, 230));
                Reveal(r == low || r == high ? Get<TextBlock>("summary") : hint, 0);
            };
    }

    void Ambient()
    {
        animated = ready && SystemParameters.ClientAreaAnimation && w.WindowState != WindowState.Minimized;
        foreach (var layer in ribbons)
            layer.RenderTransform = Transform.Identity;
        var halo = Get<Ellipse>("halo");
        halo.BeginAnimation(UIElement.OpacityProperty, null);
        if (!animated)
        {
            Get<Border>("shine").RenderTransform = Transform.Identity;
            Get<Border>("shine").Opacity = 0;
            return;
        }

        for (int i = 0; i < 4; i++)
            Float(ribbons[i], new[] { 4900, 6300, 3650, 5200 }[i], new[] { 33, -26, 20, -14 }[i]);
        var pulse = Motion(.07, .25, 1300);
        pulse.AutoReverse = true;
        pulse.RepeatBehavior = RepeatBehavior.Forever;
        pulse.EasingFunction = new SineEase
        {
            EasingMode = EasingMode.EaseInOut
        };
        Timeline.SetDesiredFrameRate(pulse, 24);
        halo.BeginAnimation(UIElement.OpacityProperty, pulse);
        if (state.Text == "Connecting" || state.Text == "Pairing")
            Sweep(true);
    }

    void InitMotion()
    {
        ready = true;
        Ambient();
        foreach (Control el in new Control[]
        {
            low,
            high,
            modes[0],
            modes[1],
            modes[2],
            theme,
            pair,
            reset,
            go,
            save,
            test
        }

        )
            Interactive(el);
        int delay = 0;
        foreach (string id in new[]
        {
            "header",
            "banner",
            "config",
            "tools",
            "actions",
            "notice"
        }

        )
        {
            Reveal(Get<FrameworkElement>(id), delay);
            delay += 54;
        }

        if (animated)
            Sweep(false);
        w.StateChanged += (s, e) => Ambient();
    }

    void Tint(Panel p, Brush next)
    {
        var old = p.Background as LinearGradientBrush;
        var target = next as LinearGradientBrush;
        if (!animated || old == null || target == null)
        {
            p.Background = next;
            return;
        }

        var copy = target.Clone();
        p.Background = copy;
        for (int i = 0; i < copy.GradientStops.Count; i++)
        {
            var stop = copy.GradientStops[i];
            stop.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(old.GradientStops[i].Color, stop.Color, TimeSpan.FromMilliseconds(510)) { FillBehavior = FillBehavior.Stop });
        }
    }

    void Caption(string value)
    {
        Get<TextBlock>("caption").Text = value;
        Get<TextBlock>("play").Text = value.StartsWith("Stop") ? "\uE71A" : value.StartsWith("Start") ? "\uE768" : "\uE895";
    }

    int saveId;
    async void Saved()
    {
        int id = ++saveId;
        save.Content = "✓   Saved";
        if (animated)
            save.BeginAnimation(UIElement.OpacityProperty, Motion(.5, 1, 270));
        await Task.Delay(1700);
        if (id == saveId && !closing)
            save.Content = "Save preferences";
    }

    int Mode()
    {
        return modes[1].IsChecked == true ? 1 : modes[2].IsChecked == true ? 2 : 0;
    }

    int audioApi;

    // An unknown TV is checked on connection. Never carry the previous TV's restrictions to another IP.
    void SetAudioSupport(int api)
    {
        audioApi = api;
        if (api > 0 && AudioMode(Mode(), api) != Mode())
            modes[0].IsChecked = true;
        for (int i = 1; i <= 2; i++)
        {
            bool supported = api == 0 || AudioMode(i, api) == i;
            RadioButton button = modes[i];
            button.IsEnabled = supported;
            button.Opacity = supported ? 1 : .56;
            string name = i == 1 ? "PC only" : "Both";
            string requirement = i == 1 ? "Android 11+" : "Android 13+";
            Get<TextBlock>("soundLabel" + i).Text = supported ? name : name + " · " + requirement;
            Get<TextBlock>("soundIcon" + i).Text = supported ? (i == 1 ? "\uE770" : "\uE767") : "\uE72E";
            button.ToolTip = supported ? null : name + " requires " + requirement + ".";
            ToolTipService.SetShowOnDisabled(button, true);
        }
        Update();
    }

    void Update()
    {
        if (audioApi > 0 && audioApi < 30)
            hint.Text = "TV sound only. PC audio requires Android 11 or later.";
        else if (audioApi >= 30 && audioApi < 33)
            hint.Text = (Mode() == 1 ? "Sound goes to the PC." : "Sound stays on the TV.") + " Dual audio needs Android 13 or later.";
        else
            hint.Text = new[]
            {
                "Sound stays on the TV. The mirror is silent.",
                "Play the TV audio on this PC.",
                "Play on both devices. Requires Android 13+ and a compatible app."
            }[Mode()];
    }

    void TestAudioSupport()
    {
        modes[2].IsChecked = true;
        SetAudioSupport(30);
        if (Mode() != 0 || modes[2].IsEnabled || !modes[1].IsEnabled)
            throw new Exception("Android 11 should allow TV or PC only.");
        Save();
        SetAudioSupport(0);
        Load();
        if (audioApi != 30 || modes[2].IsEnabled || Mode() != 0)
            throw new Exception("Saved TV compatibility was lost.");
        Status("Connected", "Android 11 · Audio compatibility test");
        Render("AudioCheck.png");
        modes[1].IsChecked = true;
        SetAudioSupport(32);
        if (Mode() != 1 || modes[2].IsEnabled) throw new Exception("Android 12 audio");
        SetAudioSupport(29);
        if (Mode() != 0 || modes[1].IsEnabled || modes[2].IsEnabled) throw new Exception("Android 10 audio");
        SetAudioSupport(33);
        modes[2].IsChecked = true;
        if (!modes[2].IsEnabled || Mode() != 2) throw new Exception("Android 13 audio");
        ip.Text = "192.0.2.11";
        if (audioApi != 0 || !modes[1].IsEnabled || !modes[2].IsEnabled) throw new Exception("New TV did not reset audio detection");
        ip.Text = "192.0.2.10";
        modes[0].IsChecked = true;
    }
    void Status(string label, string msg)
    {
        bool pending = state.Text == "Connecting" || state.Text == "Pairing";
        state.Text = label;
        notice.Text = msg;
        PaintStatus();
        if (animated)
        {
            if (label == "Connecting" || label == "Pairing")
                Sweep(true);
            else if (pending && label != "Connected")
                Sweep(false);
            Reveal(state, 0);
        }
    }

    Brush idleBanner, idleScreen;
    LinearGradientBrush Green(string a, string b, string c, double y)
    {
        var g = new LinearGradientBrush()
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, y)
        };
        g.GradientStops.Add(new GradientStop(Brush(a).Color, 0));
        g.GradientStops.Add(new GradientStop(Brush(b).Color, .62));
        g.GradientStops.Add(new GradientStop(Brush(c).Color, 1));
        return g;
    }

    void PaintStatus()
    {
        bool online = state.Text == "Connected" || state.Text == "Mirroring";
        var banner = Get<Grid>("banner");
        var screen = Get<Canvas>("screen");
        if (idleBanner == null)
        {
            idleBanner = banner.Background;
            idleScreen = screen.Background;
        }

        Tint(banner, online ? Green("#08291F", "#095739", "#12A16A", .45) : idleBanner);
        Tint(screen, online ? Green("#062B20", "#13B67A", "#BCFFDB", 1) : idleScreen);
        if (animated && online && !wasOnline)
            Sweep(false);
        wasOnline = online;
        Get<TextBlock>("live").Foreground = Brush(online ? "#B1FFDA" : "#C9C9C9");
        Get<Ellipse>("dot").Fill = Brush(online ? (light ? "#119448" : "#41DF84") : (light ? "#E6B400" : "#FFD43B"));
    }

    void Busy(bool active)
    {
        Get<TextBlock>("live").Text = "WIRELESS DISPLAY";
        Get<StackPanel>("config").IsEnabled = !active;
        save.IsEnabled = reset.IsEnabled = pair.IsEnabled = test.IsEnabled = !active;
        go.IsEnabled = !active;
        Caption(active ? "Connecting…" : "Start mirroring");
    }

    RadioButton low, high;
    TextBox rate;
    Button save, reset, pair, theme;
    bool light;
    const int size = 1920;
    int Fps()
    {
        return low.IsChecked == true ? 30 : 60;
    }

    volatile string frame;
    static string FrameSize(string line)
    {
        if (String.IsNullOrEmpty(line))
            return null;
        var match = Regex.Match(line, @"(?:^|\s)Texture(?: \([^)]+\))?:\s*(\d{2,5})x(\d{2,5})\b", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value + " × " + match.Groups[2].Value : null;
    }

    void ReadLog(object sender, DataReceivedEventArgs e)
    {
        if (e.Data == null)
            return;
        Log(e.Data);
        if (Regex.IsMatch(e.Data, "audio.*(disabled|failed|unsupported|not supported)|disabling audio|failed to (capture|start|initialize) audio", RegexOptions.IgnoreCase)) noSound = true;
        if (e.Data.Contains("ERROR") && err.Length == 0)
            err = e.Data;
        string value = FrameSize(e.Data);
        if (value != null)
            frame = value;
    }

    void Live(string dims, int mode, string detail)
    {
        var badge = Get<TextBlock>("live");
        badge.Text = dims == null ? "WAITING FOR VIDEO" : "LIVE   " + dims;
        string message = detail + "  ·  " + new[]
        {
            "TV only",
            "PC only",
            "Both"
        }[mode];
        if (dims != null)
        {
            int longest = dims.Split('×').Select(x => int.Parse(x.Trim())).Max();
            message += "\nStream: " + dims + " px. ";
            message += longest == size ? "1080p limit reached." : "1080p limit applied.";
        }
        else
            message += "\nWaiting for scrcpy to report the stream size.";
        Status("Mirroring", message);
    }

    // Offline smoke tests use a documentation-only IP and isolated settings.
    void TestVideo()
    {
        File.WriteAllLines(prefs, new[] { "192.0.2.10", "5555", "0", "3840", "120", "12", "False" });
        Load();
        if (Fps() != 60 || !Args("tv", 0, 33).Contains("--max-size=1920 "))
            throw new Exception("Profile migration failed");
        if (FrameSize("INFO: Texture: 1280x720") != "1280 × 720" || FrameSize("INFO: Texture (D3D11VA): 1920x1080") != "1920 × 1080" || FrameSize("Resized to content size: 1920x1080") != null)
            throw new Exception("Frame parser");
        Summary();
        Live("1920 × 1080", 0, "Android 13  ·  192.0.2.10:5555");
        Render("VideoTest.png");
        Summary();
        Get<TextBlock>("live").Text = "WIRELESS DISPLAY";
        Status("Idle", "Enter your TV IP and ADB port. A successful connection saves your settings.");
    }

    void Appearance()
    {
        PaintStatus();
        string[] keys =
        {
            "bg",
            "fg",
            "panel",
            "edge",
            "sub",
            "hover"
        };
        var vals = light ? new[]
        {
            "F7F7F7",
            "101010",
            "EAEAEA",
            "CACACA",
            "545454",
            "DCDCDC"
        }

        : new[]
        {
            "0C0C0C",
            "FAFAFA",
            "1B1B1B",
            "383838",
            "B7B7B7",
            "333333"
        };
        for (int i = 0; i < keys.Length; i++)
            w.Resources[keys[i]] = Brush("#" + vals[i]);
        theme.Content = light ? "\uE708" : "\uE706";
        theme.ToolTip = light ? "Use dark mode" : "Use light mode";
    }

    void Summary()
    {
        Get<TextBlock>("summary").Text = "1080p   ·   " + Fps() + " FPS   ·   " + rate.Text + " Mbps";
    }

    int Number(string value, int max, string name)
    {
        int n;
        if (!int.TryParse(value, out n) || n < 1 || n > max)
            throw new Exception(name + " must be a whole number from 1 to " + max + ".");
        return n;
    }

    void Validate()
    {
        Target(ip.Text.Trim(), port.Text.Trim());
        Number(rate.Text, 200, "Bitrate");
    }

    string verifiedTarget;
    // Do not persist a new address on a failed test or pairing attempt.
    bool Remember(string target)
    {
        verifiedTarget = target;
        try
        {
            Save();
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    void Save()
    {
        if (verifiedTarget != Target(ip.Text.Trim(), port.Text.Trim()))
            throw new InvalidOperationException("Use Test link or Start mirroring to verify this TV before saving.");
        Validate();
        Directory.CreateDirectory(Path.GetDirectoryName(prefs));
        File.WriteAllLines(prefs, new[] { ip.Text.Trim(), port.Text.Trim(), Mode().ToString(), size.ToString(), Fps().ToString(), rate.Text.Trim(), light.ToString(), audioApi.ToString() });
    }

    void Load()
    {
        try
        {
            var a = File.ReadAllLines(prefs);
            if (a.Length != 7 && a.Length != 8)
                return;
            Target(a[0], a[1]);
            Number(a[5], 200, "Bitrate");
            modes[int.Parse(a[2])].IsChecked = true;
            ip.Text = a[0];
            port.Text = a[1];
            if (a[4] == "30")
                low.IsChecked = true;
            else
                high.IsChecked = true;
            rate.Text = a[5];
            light = bool.Parse(a[6]);
            verifiedTarget = Target(a[0], a[1]);
            int cached;
            SetAudioSupport(a.Length == 8 && int.TryParse(a[7], out cached) && cached > 0 ? cached : 0);
        }
        catch
        {
        }
    }

    void Options(bool preview)
    {
        low = Get<RadioButton>("low");
        high = Get<RadioButton>("high");
        rate = Get<TextBox>("rate");
        theme = Get<Button>("theme");
        save = Get<Button>("save");
        reset = Get<Button>("reset");
        pair = Get<Button>("pair");
        if (!preview)
            Load();
        Appearance();
        Summary();
        theme.Click += (s, e) =>
        {
            light = !light;
            Appearance();
            if (animated)
            {
                var t = new RotateTransform();
                var group = new TransformGroup();
                group.Children.Add(theme.RenderTransform is ScaleTransform ? theme.RenderTransform : ((TransformGroup)theme.RenderTransform).Children[0]);
                group.Children.Add(t);
                theme.RenderTransform = group;
                t.BeginAnimation(RotateTransform.AngleProperty, Motion(light ? -75 : 75, 0, 340));
                ((FrameworkElement)w.Content).BeginAnimation(UIElement.OpacityProperty, Motion(.68, 1, 250));
            }
        };
        low.Checked += (s, e) => Summary();
        high.Checked += (s, e) => Summary();
        rate.TextChanged += (s, e) => Summary();
        reset.Click += (s, e) =>
        {
            high.IsChecked = true;
            rate.Text = "12";
            modes[0].IsChecked = true;
            light = false;
            Appearance();
            Summary();
            Status("Idle", "Default quality, sound and theme restored. Save to keep these choices.");
        };
        save.Click += (s, e) =>
        {
            try
            {
                Save();
                Saved();
                notice.Text = "Preferences saved. They will load next time you open Z TV.";
            }
            catch (Exception ex)
            {
                Status("Check settings", ex.Message);
            }
        };
        pair.Click += (s, e) => Pair();
    }

    async void Pair()
    {
        try
        {
            string host = ip.Text.Trim();
            Target(host, "5555");
            var dlg = new Window
            {
                Owner = w,
                Title = "Pair TV",
                Width = 380,
                Height = 315,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = w.Background,
                Foreground = w.Foreground
            };
            var box = new StackPanel
            {
                Margin = new Thickness(22)
            };
            dlg.Content = box;
            box.Children.Add(new TextBlock { Text = "On the TV, open Wireless debugging and choose Pair device with pairing code.", TextWrapping = TextWrapping.Wrap, FontSize = 14 });
            var pp = new TextBox
            {
                MaxLength = 5
            };
            var code = new PasswordBox
            {
                MaxLength = 6,
                Padding = new Thickness(8),
                FontSize = 16
            };
            box.Children.Add(new TextBlock { Text = "Pairing port for " + host, Margin = new Thickness(0, 12, 0, 4) });
            box.Children.Add(pp);
            box.Children.Add(new TextBlock { Text = "Six-digit pairing code", Margin = new Thickness(0, 10, 0, 4) });
            box.Children.Add(code);
            var ok = new Button
            {
                Content = "Pair",
                Height = 37,
                Margin = new Thickness(0, 16, 0, 0),
                IsDefault = true
            };
            ok.Click += (s, e) => dlg.DialogResult = true;
            box.Children.Add(ok);
            if (dlg.ShowDialog() != true)
                return;
            string target = Target(host, pp.Text.Trim());
            string pin = code.Password;
            code.Clear();
            if (!Regex.IsMatch(pin, "^[0-9]{6}$"))
                throw new Exception("Enter the six-digit pairing code shown on the TV.");
            Busy(true);
            Status("Pairing", "Waiting for the TV…");
            string reply = await Task.Run(() =>
            {
                Ensure();
                return Adb("pair " + target, pin);
            });
            if (!reply.ToLowerInvariant().Contains("successfully paired"))
                throw new Exception("Pairing failed. Check the pairing port and get a fresh code.");
            Status("Paired", "Enter the connection port from Wireless debugging in ADB port, then test the link.");
        }
        catch (Exception ex)
        {
            Status("Check setup", ex.Message);
        }
        finally
        {
            Busy(false);
        }
    }

    static bool Equal(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
            return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i])
                return false;
        return true;
    }

    // Verify cached runtime bytes against the embedded archive before launch.
    void Ensure()
    {
        using (var stream = Resource("runtime.zip"))
        using (var zip = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read))
        {
            Directory.CreateDirectory(folder);
            foreach (var item in zip.Entries)
            {
                if (item.Name != item.FullName || String.IsNullOrEmpty(item.Name))
                    throw new Exception("Invalid runtime package.");
                string dest = Path.Combine(folder, item.Name);
                using (var file = item.Open())
                using (var buf = new MemoryStream())
                {
                    file.CopyTo(buf);
                    byte[] bytes = buf.ToArray();
                    if (File.Exists(dest) && new FileInfo(dest).Length == bytes.Length && Equal(File.ReadAllBytes(dest), bytes))
                        continue;
                    string tmp = dest + "." + Guid.NewGuid().ToString("N");
                    File.WriteAllBytes(tmp, bytes);
                    if (File.Exists(dest))
                        File.Replace(tmp, dest, null);
                    else
                        File.Move(tmp, dest);
                }
            }
        }
    }

    ProcessStartInfo Tool(string name, string args)
    {
        var info = new ProcessStartInfo(Path.Combine(folder, name + ".exe"), args)
        {
            WorkingDirectory = folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        info.EnvironmentVariables["SDL_APP_ID"] = Taskbar.AppId;
        info.EnvironmentVariables["ADB"] = Path.Combine(folder, "adb.exe");
        info.EnvironmentVariables["SCRCPY_SERVER_PATH"] = Path.Combine(folder, "scrcpy-server");
        info.EnvironmentVariables["SCRCPY_ICON_PATH"] = Path.Combine(folder, "mark.png");
        return info;
    }

    string Adb(string args, string pin = null)
    {
        var info = Tool("adb", args);
        info.RedirectStandardInput = pin != null;
        using (var p = Process.Start(info))
        {
            if (pin != null)
            {
                p.StandardInput.WriteLine(pin);
                p.StandardInput.Close();
            }

            var o = p.StandardOutput.ReadToEndAsync();
            var e = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(12000))
            {
                try
                {
                    p.Kill();
                }
                catch
                {
                }

                throw new Exception("Connection timed out. Check the IP address and debugging port on the TV.");
            }

            if (!Task.WaitAll(new Task[] { o, e }, 2500))
                throw new Exception("ADB is still starting. Try Test link again.");
            return (o.Result + " " + e.Result).Trim();
        }
    }

    static string Target(string host, string p)
    {
        int num;
        if (!Regex.IsMatch(host, @"^(0|[1-9][0-9]{0,2})(\.(0|[1-9][0-9]{0,2})){3}$") || host.Split('.').Any(x => int.Parse(x) > 255) || !int.TryParse(p, out num) || num < 1 || num > 65535)
            throw new Exception("Enter an IPv4 address and a port from 1 to 65535.");
        return host + ":" + num;
    }

    // A successful ADB handshake alone does not mean that video is available.
    static int AudioMode(int requested, int api)
    {
        if ((requested == 2 && api < 33) || (requested == 1 && api < 30))
            return 0;
        return requested;
    }

    string Args(string target, int mode, int api, bool recovery = false)
    {
        string audio = new[] {" --no-audio", "", " --audio-dup"}[AudioMode(mode, api)];
        string video = recovery ? " --max-size=1920 --video-bit-rate=8M --max-fps=30 --video-codec=h264 --no-control"
            : " --max-size=" + size + " --video-bit-rate=" + Number(rate.Text, 200, "Bitrate") + "M --max-fps=" + Fps();
        return "-s " + target + audio + video + " --window-title=\"Z TV | Display\"";
    }

    readonly object logLock = new object();
    readonly System.Collections.Generic.Queue<string> diagnostics = new System.Collections.Generic.Queue<string>();
    volatile bool noSound;
    bool stopRequested;

    void Log(string line)
    {
        lock (logLock)
        {
            if (diagnostics.Count >= 100)
                diagnostics.Dequeue();
            diagnostics.Enqueue(line);
        }
    }

    void ShowDetails()
    {
        string lines;
        lock (logLock)
            lines = string.Join(Environment.NewLine, diagnostics);
        if (string.IsNullOrEmpty(lines)) return;
        var report = new TextBox {
            Text = lines, IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(15),
            FontFamily = new FontFamily("Consolas"), FontSize = 13
        };
        new Window { Title = "Z TV | Connection details", Owner = w, Width = 670, Height = 440,
            Content = report, Background = w.Background, WindowStartupLocation = WindowStartupLocation.CenterOwner }.ShowDialog();
    }

    async Task StartVideo(string target, int mode, int api, string detail)
    {
        int effective = AudioMode(mode, api);
        stopRequested = false;
        go.IsEnabled = true;
        Caption("Stop mirroring");
        for (int attempt=0; attempt<2; attempt++)
        {
            bool recovery = attempt != 0;
            if (recovery) effective = 0;
            string args = Args(target, effective, api, recovery);
            Log("scrcpy " + args);
            Status("Connecting", recovery ? "No video received. Retrying with TV audio and 30 FPS..." :
                "TV linked. Waiting for the first video frame...");
            err = "";
            frame = null;
            noSound = false;
            bool received = false;
            bool stalled = false;
            using (var proc = new Process {StartInfo = Tool("scrcpy", args)})
            {
                proc.ErrorDataReceived += ReadLog;
                proc.OutputDataReceived += ReadLog;
                proc.Start();
                mirror = proc;
                try
                {
                    proc.BeginErrorReadLine();
                    proc.BeginOutputReadLine();
                    var timer = Stopwatch.StartNew();
                    int groupAttempts = 0;
                    bool grouped = false;
                    string shown = null;
                    int lastAudio = -1;
                    while (!proc.HasExited)
                    {
                        proc.Refresh();
                        string current = frame;
                        IntPtr handle = proc.MainWindowHandle;
                        if (!stopRequested && current != null && handle != IntPtr.Zero)
                        {
                            if (!received)
                            {
                                received = true;
                                if (!Remember(target)) detail += " · Settings not saved";
                            }
                            int sound = noSound ? 0 : effective;
                            if (current != shown || sound != lastAudio)
                            {
                                shown = current;
                                lastAudio = sound;
                                Live(current, sound, detail);
                                if (recovery) notice.Text = "Video restored at 30 FPS, 8 Mbps. Sound stays on the TV.";
                                else if (sound != mode) notice.Text = "Video connected. Audio forwarding unavailable. Sound stays on the TV.";
                            }
                            if (!grouped && groupAttempts++ < 3)
                            {
                                try { grouped = Taskbar.Group(new System.Windows.Interop.WindowInteropHelper(w).Handle, handle); }
                                catch(Exception ex) { Log("Taskbar grouping: " + ex.Message); grouped = true; }
                            }
                        }
                        if (!received && timer.Elapsed.TotalSeconds > 18)
                        {
                            stalled = true;
                            Log("Timed out waiting for the video window and first frame.");
                            if (!proc.HasExited) proc.Kill();
                            break;
                        }
                        await Task.Delay(150);
                        if (closing) return;
                    }
                    proc.WaitForExit();
                    Log("scrcpy exit code: " + proc.ExitCode);
                    if (stopRequested || (received && proc.ExitCode == 0))
                    {
                        Status("Idle", "Mirroring stopped. You can change audio output now.");
                        return;
                    }
                    if (received || recovery)
                    {
                        Status("Stopped", (stalled ? "No video frame arrived." :
                            err.Length == 0 ? "scrcpy exited with code " + proc.ExitCode + "." :
                            err.Substring(0, Math.Min(90,err.Length))) + " Click here for details.");
                        return;
                    }
                }
                finally
                {
                    mirror = null;
                    if (!proc.HasExited) { try { proc.Kill(); } catch (InvalidOperationException) {} }
                }
            }
        }
    }

    async void Connect(bool start)
    {
        if (mirror != null)
        {
            Stop();
            return;
        }

        try
        {
            lock (logLock) diagnostics.Clear();
            string target = Target(ip.Text.Trim(), port.Text.Trim());

            Validate();
            Busy(true);
            Status("Connecting", "Approve debugging on the TV if prompted.");
            string[] data = await Task.Run(() =>
            {
                Ensure();
                string result = Adb("connect " + target);
                string prefix = "-s " + target + " ";
                string check = Adb(prefix + "get-state");
                if ((check + result).ToLower().Contains("unauthorized") || result.Contains("authenticate"))
                    throw new Exception("Approve this computer on your TV, then try again. If pairing is required, use Pair TV first.");
                if (!check.StartsWith("device"))
                    throw new Exception("TV unavailable. Check network debugging and the connection port on the TV, then try again.");
                return new[]
                {
                    Adb(prefix + "shell getprop ro.build.version.sdk"),
                    Adb(prefix + "shell getprop ro.build.version.release"),
                    Adb(prefix + "shell getprop ro.product.model")
                };
            });
            if (closing)
                return;
            int api;
            if (!int.TryParse(data[0], out api))
                throw new Exception("Could not read the Android version. Check TV authorization.");
            SetAudioSupport(api);
            int mode = Mode();
            if (data[2].Length > 0 && data[2].Length < 60)
                device.Text = data[2];
            string detail = "Android " + data[1] + "  ·  " + target;
            if (!start)
            {
                bool saved = Remember(target);
                Busy(false);
                Status("Connected", detail + (saved ? "  ·  ADB verified. Settings saved." : "  ·  Could not save settings."));
                return;
            }

            try { await StartVideo(target, mode, api, detail); }
            finally { Busy(false); }
        }
        catch (Exception ex)
        {
            Busy(false);
            Status("Check setup", ex.Message);
        }
    }

    void Stop()
    {
        var p = mirror;
        if (p == null)
            return;
        stopRequested = true;
        Status("Stopping", "Closing the TV window…");
        go.IsEnabled = false;
        try
        {
            if (!p.HasExited)
            {
                if (!p.CloseMainWindow())
                    p.Kill();
                else
                    Task.Run(() =>
                    {
                        try
                        {
                            if (!p.WaitForExit(2000))
                                p.Kill();
                        }
                        catch
                        {
                        }
                    });
            }
        }
        catch
        {
        }
    }

    void Run(bool preview)
    {
        w = (Window)XamlReader.Load(Resource("ui.xaml"));
        w.MaxHeight = SystemParameters.WorkArea.Height;
        var img = new BitmapImage();
        img.BeginInit();
        img.StreamSource = Resource("logo.png");
        img.EndInit();
        Get<Image>("logo").Source = img;
        w.Icon = BitmapFrame.Create(Resource("z.ico"));
        Get<TextBlock>("version").Text = "v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
        Waves("art", 21, 306, 144);
        Waves("screen", 15, 136, 71);
        ip = Get<TextBox>("ip");
        port = Get<TextBox>("port");
        hint = Get<TextBlock>("hint");
        notice = Get<TextBlock>("notice");
        notice.Cursor = System.Windows.Input.Cursors.Hand;
        notice.ToolTip = "Click to see the latest mirroring details.";
        notice.MouseLeftButtonUp += (s,e) => ShowDetails();
        state = Get<TextBlock>("state");
        device = Get<TextBlock>("device");
        go = Get<Button>("go");
        test = Get<Button>("test");
        modes = new[]
        {
            Get<RadioButton>("mode0"),
            Get<RadioButton>("mode1"),
            Get<RadioButton>("mode2")
        };
        Options(preview);
        foreach (var r in modes)
            r.Checked += (s, e) => Update();
        Update();
        Action changed = () =>
        {
            Status("Idle", "Test the new address or start mirroring.");
            device.Text = "Android TV";
            SetAudioSupport(0);
        };
        ip.TextChanged += (s, e) => changed();
        port.TextChanged += (s, e) => changed();
        go.Click += (s, e) => Connect(true);
        test.Click += (s, e) => Connect(false);
        w.Closing += (s, e) =>
        {
            closing = true;
            Stop();
        };
        if (preview)
        {
            folder = Path.GetFullPath("test-runtime");
            prefs = Path.GetFullPath("test-prefs.txt");
            Ensure();
            Ensure();
            using (var p = Process.Start(Tool("scrcpy", "--version")))
            {
                string v = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                if (!v.Contains("5.0.1"))
                    throw new Exception("Runtime failed " + v);
                File.WriteAllText("version.txt", v);
            }

            if (!Args(Target("192.0.2.10", "5555"), 0, 29).Contains("--no-audio") || !Args("tv", 2, 33).Contains("--audio-dup") || Args("tv", 1, 31).Contains("--no-audio"))
                throw new Exception("Audio test failed");
            int passed = 0;
            try
            {
                Target("999.1.2.3", "5555");
            }
            catch
            {
                passed++;
            }

            try
            {
                Target("10.0.0.1", "65536");
            }
            catch
            {
                passed++;
            }

            if (!Args("tv", 2, 32).Contains("--no-audio") || !Args("tv", 1, 29).Contains("--no-audio") ||
                Args("tv",2,33).Contains("--require-audio") || !Args("tv",0,33,true).Contains("--max-fps=30"))
                throw new Exception("Audio fallback failed");
            if (passed != 2)
                throw new Exception("Invalid input accepted");
            if (!Args("tv", 0, 33).Contains("--max-size=1920 --video-bit-rate=12M --max-fps=60"))
                throw new Exception("Incorrect defaults");
            if (ip.Text != "" || port.Text != "")
                throw new Exception("Expected empty connection fields");
            Render("Welcome.png");
            ip.Text = "192.0.2.10";
            port.Text = "5555";
            bool blocked = false;
            try
            {
                Save();
            }
            catch (InvalidOperationException)
            {
                blocked = true;
            }

            if (!blocked)
                throw new Exception("Unverified address saved");
            if (!Remember(Target(ip.Text, port.Text)))
                throw new Exception("Auto-save failed");
            ip.Text = "";
            port.Text = "";
            Load();
            if (ip.Text != "192.0.2.10" || port.Text != "5555")
                throw new Exception("Address restore failed");
            TestAudioSupport();
            TestVideo();
            CheckIndicators();
            Render("Dark.png");
            light = true;
            low.IsChecked = true;
            rate.Text = "8";
            modes[1].IsChecked = true;
            Save();
            light = false;
            high.IsChecked = true;
            rate.Text = "1";
            modes[0].IsChecked = true;
            Load();
            Appearance();
            Summary();
            if (!light || Mode() != 1 || !Args("tv", 1, 33).Contains("--max-size=1920 --video-bit-rate=8M --max-fps=30"))
                throw new Exception("Settings failed");
            CheckIndicators();
            Render("Light.png");
            File.WriteAllText("passed.txt", "OK");
            return;
        }

        w.Loaded += (s, e) => InitMotion();
        w.ShowDialog();
    }

    void CheckIndicators()
    {
        string previous = notice.Text;
        foreach (string label in new[]
        {
            "Idle",
            "Connecting",
            "Connected",
            "Mirroring"
        }

        )
        {
            Status(label, previous);
            var col = ((SolidColorBrush)Get<Ellipse>("dot").Fill).Color;
            bool green = label == "Connected" || label == "Mirroring";
            if (green == (Get<Grid>("banner").Background == idleBanner))
                throw new Exception("Banner " + label);
            if (!(green ? col.G > col.R && col.G > col.B : col.R > col.G && col.G > col.B))
                throw new Exception("Indicator failed: " + label);
            Render((light ? "Light" : "Dark") + label + ".png");
        }

        Status("Idle", previous);
    }

    void Render(string fileName)
    {
        var view = (FrameworkElement)w.Content;
        view.Measure(new Size(548, 759));
        view.Arrange(new Rect(0, 0, 548, 759));
        view.UpdateLayout();
        var bmp = new RenderTargetBitmap(548, 759, 96, 96, PixelFormats.Pbgra32);
        var back = new DrawingVisual();
        using (var dc = back.RenderOpen())
            dc.DrawRectangle(w.Background, null, new Rect(0, 0, 548, 759));
        bmp.Render(back);
        bmp.Render(view);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using (var file = File.Create(fileName))
            encoder.Save(file);
        return;
    }

    [STAThread]
    static void Main(string[] args)
    {
        bool preview = args.Contains("--preview");
        try
        {
            Taskbar.Initialize();
            new ZTV().Run(preview);
        }
        catch (Exception e)
        {
            if (preview)
                File.WriteAllText("problem.txt", e.ToString());
            else
                MessageBox.Show(e.Message, "Z TV");
        }
    }
}


