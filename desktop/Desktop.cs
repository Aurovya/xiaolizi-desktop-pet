using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lizi
{
    sealed class Companion : FrameworkElement
    {
        public readonly Chestnut Art = new Chestnut();
        public Mood Mode;
        public double Time, Age, LeftToPlay, LookX, LookY;

        protected override void OnRender(DrawingContext c)
        {
            c.PushTransform(new ScaleTransform(ActualWidth / 256, ActualHeight / 248));
            Art.Draw(c, Mode, Time, Age, LeftToPlay, LookX, LookY);
            c.Pop();
        }
    }

    sealed class Desktop : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        struct ScreenPoint { public int X, Y; }
        [DllImport("user32.dll")]
        static extern bool GetCursorPos(out ScreenPoint point);

        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Companion pet = new Companion();
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly DispatcherTimer holdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        readonly Random random = new Random();
        double started, until, next;
        double lastDragX, lastFlipTime = -10;
        int lastDragDir, dragFlipCount, peekSide, lastRandomIdx = -1;
        bool dragging, manualSleep, held, holdByMouth;
        Point press;
        Mood pressedPart;
        double initialX, initialY;
        const double DefaultSize = 132;
        const string NameText = "栗子";

        static readonly Mood[] AllActions = {
            Mood.Feed, Mood.Petting, Mood.Jump, Mood.Celebrate, Mood.Work, Mood.Sleep,
            Mood.Wave, Mood.Love, Mood.LeftEar, Mood.RightEar, Mood.TailWag, Mood.Chin,
            Mood.Blush, Mood.StoreNut, Mood.Puff, Mood.Sulk,
            Mood.FluffTail, Mood.Dig, Mood.Sneeze, Mood.Yawn, Mood.Dizzy, Mood.Melt, Mood.Stretch, Mood.Ball,
            Mood.Dance, Mood.Sing, Mood.Magic, Mood.Ninja, Mood.Float, Mood.Spin,
            Mood.Peekaboo, Mood.Shock, Mood.Tea, Mood.Reading, Mood.Crown, Mood.Firework
        };
        static readonly double[] AllDurations = {
            2.35, 2.1, 1.05, 2.4, 5.0, 12.0,
            1.6, 1.45, 1.15, 1.15, 1.65, 2.0,
            2.2, 2.6, 2.4, 2.7,
            1.8, 2.8, 2.0, 2.3, 2.5, 4.0, 2.6, 2.0,
            3.2, 3.0, 3.0, 2.4, 3.2, 1.9,
            2.3, 2.4, 3.4, 4.0, 3.0, 2.8
        };

        Desktop()
        {
            Title = NameText;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = null;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Content = pet;
            Width = DefaultSize;
            Height = Width * 248 / 256;
            Home();
            pet.MouseLeftButtonDown += Press;
            pet.MouseMove += Drag;
            pet.MouseLeftButtonUp += Release;
            pet.MouseWheel += HandleWheel;
            pet.LostMouseCapture += delegate { holdTimer.Stop(); dragging = false; };
            pet.MouseEnter += delegate
            {
                if (pet.Mode == Mood.Sleep && !manualSleep) Play(Mood.Wave, 1.25);
            };
            pet.ContextMenu = BuildMenu();
            holdTimer.Tick += HoldTick;
            timer.Tick += Tick;
            Loaded += delegate
            {
                Play(Mood.Wave, 1.6);
                Tick(null, EventArgs.Empty);
                timer.Start();
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged += ScreenChanged;
            };
            Closed += delegate
            {
                holdTimer.Stop();
                timer.Stop();
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= ScreenChanged;
            };
            KeyDown += HandleKeyDown;
        }

        void ScreenChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(Home));
        }
        void Home()
        {
            peekSide = 0;
            Rect area = SystemParameters.WorkArea;
            Left = area.Right - Width - 16;
            Top = area.Bottom - Height - 2;
        }
        void Resize(double size)
        {
            double ratio = size / Width;
            Left += Width * (1 - ratio) * .48;
            Top += Height * (1 - ratio) * .8;
            Width = size;
            Height = size * 248 / 256;
            LimitPosition();
        }
        void LimitPosition()
        {
            double minX = SystemParameters.VirtualScreenLeft;
            double minY = SystemParameters.VirtualScreenTop;
            double extraLeft = peekSide < 0 ? Width * .42 : Width * .18;
            double extraRight = peekSide > 0 ? Width * .42 : Width * .28;
            Left = Math.Max(minX - extraLeft, Math.Min(Left, minX + SystemParameters.VirtualScreenWidth - Width + extraRight));
            Top = Math.Max(minY - Height * .12, Math.Min(Top, minY + SystemParameters.VirtualScreenHeight - Height * .75));
        }
        void CheckPeekEdge()
        {
            Rect area = SystemParameters.WorkArea;
            if (Left <= area.Left + 6) peekSide = -1;
            else if (Left + Width >= area.Right - 6) peekSide = 1;
            else peekSide = 0;
        }
        static MenuItem Item(string text, Action action)
        {
            var item = new MenuItem { Header = text };
            item.Click += delegate { action(); };
            return item;
        }
        ContextMenu BuildMenu()
        {
            var menu = new ContextMenu { FontSize = 14 };
            var sleep = Item("打个盹", delegate
            {
                if (pet.Mode == Mood.Sleep) Play(Mood.Wave, 1.4);
                else { Play(Mood.Sleep, double.PositiveInfinity); manualSleep = true; }
            });
            menu.Items.Add(Item("喂坚果", FeedAction));
            menu.Items.Add(Item("摸摸头", delegate { Play(Mood.Petting, 2.1); }));
            menu.Items.Add(Item("随机表演", PlayRandomAction));
            menu.Items.Add(Item("蹦一下", delegate { Play(Mood.Jump, 1.05); }));
            menu.Items.Add(Item("庆祝撒花", delegate { Play(Mood.Celebrate, 2.4); }));
            menu.Items.Add(Item("想一想", delegate { Play(Mood.Work, 8); }));
            menu.Items.Add(sleep);

            var expr = new MenuItem { Header = "互动与表情" };
            expr.Items.Add(Item("打招呼", delegate { Play(Mood.Wave, 1.6); }));
            expr.Items.Add(Item("冒爱心", delegate { Play(Mood.Love, 1.45); }));
            expr.Items.Add(Item("动左耳", delegate { Play(Mood.LeftEar, 1.15); }));
            expr.Items.Add(Item("动右耳", delegate { Play(Mood.RightEar, 1.15); }));
            expr.Items.Add(Item("摇尾巴", delegate { Play(Mood.TailWag, 1.65); }));
            expr.Items.Add(Item("挠下巴", delegate { Play(Mood.Chin, 2); }));
            expr.Items.Add(Item("害羞脸红", delegate { Play(Mood.Blush, 2.2); }));
            expr.Items.Add(Item("鼓腮藏果", delegate { Play(Mood.StoreNut, 2.6); }));
            expr.Items.Add(Item("气鼓鼓", delegate { Play(Mood.Puff, 2.4); }));
            expr.Items.Add(Item("闹脾气", delegate { Play(Mood.Sulk, 2.7); }));
            menu.Items.Add(expr);

            var fun = new MenuItem { Header = "趣怪动作" };
            fun.Items.Add(Item("炸毛蓬尾", delegate { Play(Mood.FluffTail, 1.8); }));
            fun.Items.Add(Item("刨地找果", delegate { Play(Mood.Dig, 2.8); }));
            fun.Items.Add(Item("打喷嚏", delegate { Play(Mood.Sneeze, 2.0); }));
            fun.Items.Add(Item("打哈欠", delegate { Play(Mood.Yawn, 2.3); }));
            fun.Items.Add(Item("晕乎乎", delegate { Play(Mood.Dizzy, 2.5); }));
            fun.Items.Add(Item("压扁栗饼", delegate { Play(Mood.Melt, 4.0); }));
            fun.Items.Add(Item("伸懒腰", delegate { Play(Mood.Stretch, 2.6); }));
            fun.Items.Add(Item("滚成栗子", delegate { Play(Mood.Ball, 2.0); }));
            menu.Items.Add(fun);

            var show = new MenuItem { Header = "奇幻与才艺" };
            show.Items.Add(Item("摇摆跳舞", delegate { Play(Mood.Dance, 3.2); }));
            show.Items.Add(Item("哼歌高音", delegate { Play(Mood.Sing, 3.0); }));
            show.Items.Add(Item("栗子魔法", delegate { Play(Mood.Magic, 3.0); }));
            show.Items.Add(Item("忍术闪现", delegate { Play(Mood.Ninja, 2.4); }));
            show.Items.Add(Item("气球漂浮", delegate { Play(Mood.Float, 3.2); }));
            show.Items.Add(Item("旋风空翻", delegate { Play(Mood.Spin, 1.9); }));
            show.Items.Add(Item("躲猫猫", delegate { Play(Mood.Peekaboo, 2.3); }));
            show.Items.Add(Item("灵魂出窍", delegate { Play(Mood.Shock, 2.4); }));
            show.Items.Add(Item("喝杯奶茶", delegate { Play(Mood.Tea, 3.4); }));
            show.Items.Add(Item("戴镜看书", delegate { Play(Mood.Reading, 4.0); }));
            show.Items.Add(Item("加冕皇冠", delegate { Play(Mood.Crown, 3.0); }));
            show.Items.Add(Item("烟花许愿", delegate { Play(Mood.Firework, 2.8); }));
            menu.Items.Add(show);

            menu.Items.Add(new Separator());
            var sizes = new MenuItem { Header = "大小" };
            sizes.Items.Add(Item("迷你", delegate { Resize(96); }));
            sizes.Items.Add(Item("小", delegate { Resize(112); }));
            sizes.Items.Add(Item("标准", delegate { Resize(DefaultSize); }));
            sizes.Items.Add(Item("偏大", delegate { Resize(164); }));
            sizes.Items.Add(Item("大", delegate { Resize(208); }));
            menu.Items.Add(sizes);
            var pin = Item("保持置顶", delegate { Topmost = !Topmost; });
            menu.Items.Add(pin);
            menu.Items.Add(Item("回到右下角", Home));
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("退出栗子", Close));
            menu.Opened += delegate
            {
                sleep.Header = pet.Mode == Mood.Sleep ? "叫醒栗子" : "打个盹";
                pin.IsChecked = Topmost;
                double[] options = {96, 112, DefaultSize, 164, 208};
                for (int i = 0; i < options.Length; i++)
                    ((MenuItem)sizes.Items[i]).IsChecked = Math.Abs(Width - options[i]) < 1;
            };
            return menu;
        }
        void FeedAction()
        {
            Play(Mood.Feed, 2.35);
        }
        void HoldTick(object sender, EventArgs e)
        {
            holdTimer.Stop();
            if (!pet.IsMouseCaptured || dragging) return;
            held = true;
            if (holdByMouth) FeedAction();
            else Play(Mood.Petting, double.PositiveInfinity);
        }
        void PlayRandomAction()
        {
            int idx = random.Next(AllActions.Length);
            if (AllActions.Length > 1 && idx == lastRandomIdx)
                idx = (idx + 1 + random.Next(AllActions.Length - 1)) % AllActions.Length;
            lastRandomIdx = idx;
            Play(AllActions[idx], AllDurations[idx]);
        }
        void HandleWheel(object s, MouseWheelEventArgs e)
        {
            if (e.Delta > 0) Play(Mood.Float, 3.2);
            else Play(Mood.Melt, 4.0);
            e.Handled = true;
        }
        void HandleKeyDown(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { Close(); return; }
            if (e.Key == Key.Home) { Home(); Play(Mood.Wave, 1.6); e.Handled = true; return; }
            if (e.Key == Key.Left) { peekSide = 0; Left -= 22; LimitPosition(); e.Handled = true; return; }
            if (e.Key == Key.Right) { peekSide = 0; Left += 22; LimitPosition(); e.Handled = true; return; }
            if (e.Key == Key.Up) { Top -= 22; LimitPosition(); e.Handled = true; return; }
            if (e.Key == Key.Down) { Top += 22; LimitPosition(); e.Handled = true; return; }
            if (e.IsRepeat || Keyboard.Modifiers != ModifierKeys.None) return;
            if (e.Key == Key.F) FeedAction();
            else if (e.Key == Key.P) Play(Mood.Petting, 2.1);
            else if (e.Key == Key.C) Play(Mood.Celebrate, 2.4);
            else if (e.Key == Key.R) PlayRandomAction();
            else if (e.Key == Key.D) Play(Mood.Dance, 3.2);
            else if (e.Key == Key.M) Play(Mood.Magic, 3.0);
            else if (e.Key == Key.N) Play(Mood.Ninja, 2.4);
            else if (e.Key == Key.G) Play(Mood.Tea, 3.4);
            else if (e.Key == Key.K) Play(Mood.Crown, 3.0);
            else if (e.Key == Key.B) Play(Mood.Ball, 2.0);
            else if (e.Key == Key.Space) Play(Mood.Jump, 1.05);
            else if (e.Key == Key.S)
            {
                if (pet.Mode == Mood.Sleep) Play(Mood.Wave, 1.6);
                else { Play(Mood.Sleep, double.PositiveInfinity); manualSleep = true; }
            }
            else if (e.Key == Key.T) Play(Mood.Work, 8);
        }
        void Press(object s, MouseButtonEventArgs e)
        {
            Point local = e.GetPosition(pet);
            press = pet.PointToScreen(local);
            pressedPart = pet.Art.HitPart(new Point(local.X * 256 / pet.ActualWidth, local.Y * 248 / pet.ActualHeight));
            double nx = local.X / pet.ActualWidth, ny = local.Y / pet.ActualHeight;
            holdByMouth = nx > .18 && nx < .61 && ny > .54 && ny < .84;
            initialX = Left;
            initialY = Top;
            lastDragX = press.X;
            lastDragDir = 0;
            dragFlipCount = 0;
            dragging = false;
            held = false;
            pet.CaptureMouse();
            holdTimer.Stop();
            holdTimer.Start();
            e.Handled = true;
        }
        void Drag(object s, MouseEventArgs e)
        {
            if (!pet.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed || held) return;
            Point curScreen = pet.PointToScreen(e.GetPosition(pet));
            Vector delta = curScreen - press;
            delta = PresentationSource.FromVisual(pet).CompositionTarget.TransformFromDevice.Transform(delta);
            if (!dragging && delta.Length < 4) return;
            if (!dragging)
            {
                holdTimer.Stop();
                dragging = true;
                peekSide = 0;
                if (pet.Mode == Mood.Feed) Play(Mood.Idle, double.PositiveInfinity);
            }
            double now = clock.Elapsed.TotalSeconds;
            double dxStep = curScreen.X - lastDragX;
            if (Math.Abs(dxStep) > 10)
            {
                int dir = dxStep > 0 ? 1 : -1;
                if (lastDragDir != 0 && dir != lastDragDir)
                {
                    if (now - lastFlipTime < .7) dragFlipCount++;
                    else dragFlipCount = 1;
                    lastFlipTime = now;
                }
                lastDragDir = dir;
                lastDragX = curScreen.X;
            }
            Left = initialX + delta.X;
            Top = initialY + delta.Y;
            LimitPosition();
        }
        void Release(object s, MouseButtonEventArgs e)
        {
            if (!pet.IsMouseCaptured) return;
            holdTimer.Stop();
            bool moved = dragging;
            bool wasHeld = held;
            int flips = dragFlipCount;
            held = false;
            dragFlipCount = 0;
            pet.ReleaseMouseCapture();
            if (moved)
            {
                if (flips >= 3) Play(Mood.Dizzy, 2.5);
                else CheckPeekEdge();
                return;
            }
            if (wasHeld && pet.Mode == Mood.Petting) { until = clock.Elapsed.TotalSeconds + .65; return; }
            if (wasHeld) return;
            React(pressedPart);
        }
        void React(Mood part)
        {
            if (part == Mood.LeftEar || part == Mood.RightEar) Play(part, 1.15);
            else if (part == Mood.TailWag) Play(part, 1.65);
            else if (part == Mood.Chin) Play(part, 2);
            else Play(Mood.Love, 1.45);
        }

        void Play(Mood m, double seconds)
        {
            manualSleep = false;
            pet.Mode = m;
            started = clock.Elapsed.TotalSeconds;
            until = started + seconds;
            next = started + random.Next(10, 21);
        }
        void PickIdleAction(double t)
        {
            PlayRandomAction();
        }
        void Tick(object sender, EventArgs e)
        {
            if (!pet.IsVisible) return;
            double t = clock.Elapsed.TotalSeconds;
            if (t >= until)
            {
                Play(Mood.Idle, double.PositiveInfinity);
            }
            if (pet.Mode == Mood.Idle && t >= next && !pet.ContextMenu.IsOpen && !pet.IsMouseCaptured && peekSide == 0)
            {
                PickIdleAction(t);
            }
            // 趴边偷看平滑缩进 / 探头
            if (peekSide != 0 && !dragging)
            {
                Rect area = SystemParameters.WorkArea;
                double hide = pet.IsMouseOver || pet.ContextMenu.IsOpen ? Width * .12 : Width * .40;
                double targetLeft = peekSide < 0 ? area.Left - hide : area.Right - Width + hide;
                Left += (targetLeft - Left) * (1 - Math.Exp(-10 * Math.Max(0, t - pet.Time)));
            }
            double x = 0, y = 0;
            ScreenPoint pointer;
            if (pet.Mode == Mood.Idle && GetCursorPos(out pointer))
            {
                Point q = pet.PointFromScreen(new Point(pointer.X, pointer.Y));
                double dx = q.X - Width * .42, dy = q.Y - Height * .59;
                double radius = Math.Sqrt(dx * dx + dy * dy);
                double weight = Math.Max(0, Math.Min(1, (490 - radius) / 130)) / Math.Max(70, radius);
                x = dx * weight;
                y = dy * weight;
            }
            double smooth = 1 - Math.Exp(-13 * Math.Max(0, t - pet.Time));
            pet.LookX += (x - pet.LookX) * smooth;
            pet.LookY += (y - pet.LookY) * smooth;
            pet.Time = t;
            pet.Age = t - started;
            pet.LeftToPlay = until - t;
            pet.InvalidateVisual();
            bool fast = pet.Mode != Mood.Sleep && (pet.Mode != Mood.Idle || x != 0 || y != 0 || peekSide != 0);
            int ms = pet.Mode == Mood.Sleep ? 66 : fast ? 32 : 50;
            if (timer.Interval.TotalMilliseconds != ms) timer.Interval = TimeSpan.FromMilliseconds(ms);
        }

        [STAThread]
        public static void Main()
        {
            bool first;
            using (var instance = new Mutex(true, "Local\\Lizi_Desktop_42A16D", out first))
            {
                if (first) new Application().Run(new Desktop());
            }
        }
    }
}
