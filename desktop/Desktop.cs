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
        public Mood Lift;
        public double LiftStart, LiftEnd;
        public double Sway, Bob;

        protected override void OnRender(DrawingContext c)
        {
            c.PushTransform(new ScaleTransform(ActualWidth / 256, ActualHeight / 248));
            if (Time < LiftEnd) Art.Draw(c, Lift, Time, Math.Max(0, Time - LiftStart), LiftEnd - Time, Sway, Bob);
            else Art.Draw(c, Mode, Time, Age, LeftToPlay, LookX, LookY);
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
        double nextStory, nextRare, pauseUntil, earAt, smileAt, tasteAt, fullAt, stashUntil, askAt;
        double recentFeed = -60, attentionX = 1;
        bool nearby;
        Mood soreEar, lastSmall, lastStory, lastRare;
        static readonly double[] RoutineTimes = { 1.9, 2.55, 3.95, 3.65, 2.72, 4.35, 4.55, 5.15, 2.36, 3.95, 23, 2.65, 1.85, 4.5, 3.7, 2.65, 2.55, 2.55, 2.85, 3.15, 5.2, 6.6, 9.5, 4.8, 4.4, 13.5 };
        static readonly Mood[] Small = { Mood.Listen, Mood.Scratch, Mood.Blank, Mood.StandTall, Mood.Crave, Mood.Glance };
        static readonly Mood[] Stories = { Mood.Preen, Mood.ChaseTail, Mood.Stash, Mood.Doze, Mood.Beg, Mood.Idle };
        static readonly Mood[] Rare = { Mood.Spooked, Mood.Practice, Mood.Balance, Mood.Drool, Mood.Rebel, Mood.Idea, Mood.HugNut };
        double lastDragX, lastFlipTime = -10;
        int lastDragDir, dragFlipCount, peekSide, lastRandomIdx = -1;
        bool dragging, manualSleep, held, holdByMouth;
        double edgeDeadline;
        bool edgeOpen;
        bool chasing, running;
        double chaseStart, runDistance;
        Vector chaseVelocity;
        bool holdOnHead;
        int strokeZone, strokeDir, strokeTurns;
        double strokeTime, strokeOrigin, pounceAfter;
        double hoverSince, hoverX, hoverY, circleAngle, circleTime = -10, arc;
        double crossTime = -10, lastNear = -1, lastTap = -10, lastMeal = -60, thankfulUntil;
        int hoverZone, crossSide, tapCount, earRun, meals;
        Mood lastPart, afterMeal;
        bool mousePress;
        double lastMove, lastX, lastY, yAnchor, lastVertical, throwSpeed;
        double springTime, velocityX, velocityY;
        bool gripPress;
        int verticalDir, verticalFlips;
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
            nextStory = random.Next(60, 181);
            nextRare = random.Next(1320, 2701);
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
            pet.LostMouseCapture += delegate
            {
                holdTimer.Stop();
                dragging = false;
                if (double.IsPositiveInfinity(pet.LiftEnd)) pet.LiftEnd = 0;
            };
            pet.MouseEnter += delegate
            {
                if (peekSide != 0) UpdateEdgeRest(clock.Elapsed.TotalSeconds, true);
                if (pet.Mode == Mood.Sleep && !manualSleep) Play(Mood.Wave, 1.25);
            };
            pet.MouseLeave += delegate
            {
                if (peekSide != 0 && !pet.IsMouseCaptured && !pet.ContextMenu.IsOpen)
                    UpdateEdgeRest(clock.Elapsed.TotalSeconds, false);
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
            if (chasing) SetChase(false);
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
            if (chasing) { peekSide = 0; return; }
            Rect area = SystemParameters.WorkArea;
            if (Left <= area.Left + 6) peekSide = -1;
            else if (Left + Width >= area.Right - 6) peekSide = 1;
            else peekSide = 0;
            edgeDeadline = 0;
            edgeOpen = false;
        }
        void UpdateEdgeRest(double t, bool open)
        {
            if (dragging || peekSide == 0)
            {
                edgeOpen = false;
                edgeDeadline = 0;
                if (pet.Art.EdgeSleep != 0) Play(Mood.Idle, double.PositiveInfinity);
                return;
            }
            if (open)
            {
                edgeOpen = true;
                edgeDeadline = 0;
                if (pet.Art.EdgeSleep != 0)
                {
                    double depth = Math.Max(0, Math.Min(1, (t - started) / 1.65));
                    Play(Mood.Wave, 1.4);
                    pet.Art.EdgeWake = depth;
                    pet.Art.WakeSide = peekSide;
                }
                return;
            }
            if (edgeOpen || edgeDeadline == 0) edgeDeadline = t + 60;
            edgeOpen = false;
            if (t < edgeDeadline || manualSleep || pet.Art.EdgeSleep != 0) return;
            Play(Mood.Sleep, double.PositiveInfinity);
            pet.Art.EdgeSleep = peekSide;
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
            var game = Item("游戏 · 追鼠标", delegate { SetChase(!chasing); });
            menu.Items.Add(game);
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
            fun.Items.Add(Item("歪头歇会", delegate { Play(Mood.Melt, 4.0); }));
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
                game.Header = chasing ? "结束游戏 · 追鼠标" : "游戏 · 追鼠标";
                game.IsChecked = chasing;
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
            if (started - recentFeed < 18) fullAt = started + 6;
            recentFeed = started;
            tasteAt = started + random.Next(110, 211);
        }
        void HoldTick(object sender, EventArgs e)
        {
            holdTimer.Stop();
            if (!pet.IsMouseCaptured || dragging) return;
            if (gripPress) { BeginLift(); return; }
            held = true;
            if (holdByMouth)
            {
                FeedAction();
                if (mousePress)
                {
                    meals = started - lastMeal < 18 ? meals + 1 : 1;
                    lastMeal = started;
                    if (meals == 2) afterMeal = Mood.StoreNut;
                    if (meals >= 3) { afterMeal = Mood.Gift; meals = 0; }
                }
            }
            else if (holdOnHead && (pet.Mode == Mood.Sulk || pet.Mode == Mood.Puff)) Soothe();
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
        void Soothe()
        {
            Play(pet.Mode == Mood.Sulk ? Mood.Forgive : Mood.Calm, 1.65);
            tapCount = earRun = 0;
            thankfulUntil = started + 8;
        }
        void ResetWatch()
        {
            hoverZone = crossSide = 0;
            circleTime = -10;
            arc = 0;
        }
        void Watch(double x, double y, double t)
        {
            double dx = x - 110, dy = y - 130;
            double r = Math.Sqrt(dx * dx + dy * dy);
            if (r < 108)
            {
                bool returned = lastNear >= 0 && t - lastNear > 45;
                lastNear = t;
                if (returned) { Play(Mood.Welcome, 1.6); return; }
            }
            if (r > 114 && r < 290 && peekSide == 0)
            {
                double angle = Math.Atan2(dy, dx);
                double step = Math.Atan2(Math.Sin(angle - circleAngle), Math.Cos(angle - circleAngle));
                if (t - circleTime > .42 || Math.Abs(step) > 1.3) arc = 0;
                else if (Math.Abs(step) > .004)
                {
                    arc = step * arc < 0 && Math.Abs(step) > .18 ? step : arc + step;
                    circleTime = t;
                }
                if (arc == 0) circleTime = t;
                circleAngle = angle;
                if (Math.Abs(arc) > 5.72)
                {
                    Play(arc > 0 ? Mood.Spin : Mood.Magic, arc > 0 ? 1.9 : 3);
                    return;
                }
            }
            else { arc = 0; circleTime = -10; }
            if (y >= 124 && y <= 171 && x >= -40 && x <= 244)
            {
                int side = x < 32 ? -1 : x > 172 ? 1 : 0;
                if (side != 0)
                {
                    if (crossSide == -side && t - crossTime < .17) { Play(Mood.Duck, .72); return; }
                    crossTime = t;
                    crossSide = side;
                }
            }
            else crossSide = 0;
            int zone = y >= 130 && y <= 159 && Math.Abs(x - 70) <= 15 ? 1 :
                y >= 130 && y <= 159 && Math.Abs(x - 130) <= 15 ? 2 :
                y >= 139 && y <= 168 && Math.Abs(x - 100) <= 13 ? 3 :
                y >= -46 && y < 52 && x >= 50 && x <= 155 ? 4 : 0;
            if (zone != hoverZone || Math.Abs(x - hoverX) > 9 || Math.Abs(y - hoverY) > 9)
            {
                hoverZone = zone; hoverSince = t; hoverX = x; hoverY = y;
            }
            if (zone == 0 || t - hoverSince < (zone == 3 ? 1.15 : .72)) return;
            if (zone == 3) Play(Mood.Sneeze, 2);
            else if (zone == 4) Play(Mood.Reach, 1.45);
            else Play(zone == 1 ? Mood.WinkLeft : Mood.WinkRight, 1.15);
            hoverZone = zone;
            hoverSince = double.PositiveInfinity;
        }
        void Brush(double x, double y, double t)
        {
            bool upset = pet.Mode == Mood.Puff || pet.Mode == Mood.Sulk;
            bool head = y >= 70 && y <= 120 && x >= 38 && x <= 162;
            bool tail = Chestnut.OnTail(x, y);
            int side = x < 18 && x >= -90 ? -1 : x > 243 && x <= 351 ? 1 : 0;
            bool chin = y >= 175 && y <= 201 && Math.Abs(x - 100) < 44;
            int zone = head ? 2 : tail && !upset ? 3 : chin && !upset ? 4 :
                y >= 35 && y <= 202 && pet.Mode == Mood.Idle && peekSide == 0 && t >= pounceAfter ? side : 0;
            double value = zone == 3 ? (x - y) * .707 : x;
            if (zone == 0 || zone != strokeZone || t - strokeTime > .55)
            {
                strokeZone = zone;
                strokeTime = t;
                strokeOrigin = value;
                strokeDir = strokeTurns = 0;
                return;
            }
            double delta = value - strokeOrigin;
            int dir = Math.Sign(delta);
            if (dir == 0) return;
            if (dir != strokeDir)
            {
                if (Math.Abs(delta) < (zone == 3 ? 32 : 24)) return;
                if (strokeDir != 0) strokeTurns++;
                strokeDir = dir;
            }
            strokeTime = t;
            strokeOrigin = value;
            if (zone == 3) Play(dir > 0 ? Mood.Groom : Mood.FluffTail, dir > 0 ? 1.6 : 1.8);
            else if (zone == 2)
            {
                if (upset) Soothe();
                else if (pet.Mode == Mood.Nuzzle)
                {
                    if (t - started > 2.5 && strokeTurns >= 3) Play(Mood.Gift, 2.3);
                    else until = t + 1.1;
                }
                else if (strokeTurns > 0) Play(Mood.Nuzzle, 1.35);
            }
            else if (zone == 4) { if (strokeTurns > 0) Play(Mood.Chin, 2); }
            else if (strokeTurns >= 2)
            {
                pounceAfter = t + 3;
                Play(side < 0 ? Mood.PounceLeft : Mood.PounceRight, .92);
            }
        }
        void Press(object s, MouseButtonEventArgs e)
        {
            if (peekSide != 0) UpdateEdgeRest(clock.Elapsed.TotalSeconds, true);
            mousePress = e.StylusDevice == null;
            ResetWatch();
            Point local = e.GetPosition(pet);
            press = pet.PointToScreen(local);
            pressedPart = pet.Art.HitPart(new Point(local.X * 256 / pet.ActualWidth, local.Y * 248 / pet.ActualHeight));
            if (pet.Mode >= Mood.Listen) Play(Mood.Idle, double.PositiveInfinity);
            pauseUntil = clock.Elapsed.TotalSeconds + 3;
            double nx = local.X / pet.ActualWidth, ny = local.Y / pet.ActualHeight;
            holdByMouth = nx > .18 && nx < .61 && ny > .54 && ny < .84;
            holdOnHead = e.StylusDevice == null && nx > .14 && nx < .65 && ny > .22 && ny < .5;
            gripPress = mousePress && (pressedPart == Mood.TailWag ||
                ((pressedPart == Mood.LeftEar || pressedPart == Mood.RightEar) && pet.Mode != Mood.Sulk && pet.Mode != Mood.Puff));
            strokeZone = 0;
            pet.LiftEnd = 0;
            pet.Sway = pet.Bob = 0;
            lastX = lastY = yAnchor = throwSpeed = 0;
            verticalDir = verticalFlips = 0;
            lastMove = clock.Elapsed.TotalSeconds;
            initialX = Left;
            initialY = Top;
            lastDragX = press.X;
            lastDragDir = 0;
            dragFlipCount = 0;
            dragging = false;
            held = false;
            pet.CaptureMouse();
            holdTimer.Stop();
            holdTimer.Interval = TimeSpan.FromMilliseconds(gripPress ? 210 : 500);
            holdTimer.Start();
            e.Handled = true;
        }
        void BeginLift()
        {
            if (double.IsPositiveInfinity(pet.LiftEnd)) return;
            pet.Lift = pressedPart == Mood.LeftEar ? Mood.LiftLeft : pressedPart == Mood.RightEar ? Mood.LiftRight :
                pressedPart == Mood.TailWag ? Mood.LiftTail : Mood.Carry;
            springTime = pet.LiftStart = clock.Elapsed.TotalSeconds;
            pet.LiftEnd = double.PositiveInfinity;
            velocityX = velocityY = 0;
        }
        void AdvanceLift(double t)
        {
            double remaining = Math.Min(.4, t - springTime);
            springTime = t;
            while (remaining > 0)
            {
                double dt = Math.Min(remaining, 1.0 / 120);
                velocityX -= (132 * pet.Sway + 9 * velocityX) * dt;
                velocityY -= (215 * pet.Bob + 13 * velocityY) * dt;
                pet.Sway = Math.Max(-1, Math.Min(1, pet.Sway + velocityX * dt));
                pet.Bob = Math.Max(-1, Math.Min(1, pet.Bob + velocityY * dt));
                remaining -= dt;
            }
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
                if (mousePress) BeginLift();
            }
            double now = clock.Elapsed.TotalSeconds;
            if (mousePress && (delta.X != lastX || delta.Y != lastY))
            {
                double dt = Math.Max(.008, now - lastMove);
                double vx = (delta.X - lastX) / (Width * dt), vy = (delta.Y - lastY) / (Width * dt);
                throwSpeed = Math.Sqrt(vx * vx + vy * vy);
                AdvanceLift(now);
                velocityX = Math.Max(-21, Math.Min(21, velocityX + 49 * vx * dt));
                velocityY = Math.Max(-24, Math.Min(24, velocityY + 55 * vy * dt));
                int dir = Math.Sign(delta.Y - yAnchor);
                if (dir == verticalDir || Math.Abs(delta.Y - yAnchor) > Height * .22)
                {
                    if (dir != verticalDir && verticalDir != 0)
                        verticalFlips = now - lastVertical < .65 ? verticalFlips + 1 : 1;
                    if (dir != verticalDir) lastVertical = now;
                    verticalDir = dir; yAnchor = delta.Y;
                }
                lastMove = now; lastX = delta.X; lastY = delta.Y;
            }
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
            bool carried = moved && mousePress && pet.Lift == Mood.Carry;
            bool gripped = !carried && flips < 3 && double.IsPositiveInfinity(pet.LiftEnd);
            if (mousePress && double.IsPositiveInfinity(pet.LiftEnd) &&
                (pet.Lift == Mood.LiftLeft || pet.Lift == Mood.LiftRight))
            {
                soreEar = pet.Lift == Mood.LiftLeft ? Mood.RubLeft : Mood.RubRight;
                earAt = clock.Elapsed.TotalSeconds + random.Next(5, 10);
            }
            if (gripped) pet.LiftEnd = clock.Elapsed.TotalSeconds + .48;
            held = false;
            dragFlipCount = 0;
            pet.ReleaseMouseCapture();
            if (moved)
            {
                if (flips >= 3) Play(Mood.Dizzy, 2.5);
                else
                {
                    CheckPeekEdge();
                    if (carried && peekSide == 0 && !manualSleep)
                    {
                        double t = clock.Elapsed.TotalSeconds;
                        if (verticalFlips >= 3 && t - lastVertical < .65) Play(Mood.Ball, 2);
                        else if (pet.Mode == Mood.Idle || pet.Mode == Mood.Nuzzle)
                            Play(t - lastMove < .12 && throwSpeed > 3 ? Mood.Bounce : Mood.Land, .75);
                    }
                }
                return;
            }
            if (gripped) return;
            if (wasHeld && pet.Mode == Mood.Petting) { until = clock.Elapsed.TotalSeconds + .65; return; }
            if (wasHeld) return;
            if (!mousePress || !Combo(pressedPart, clock.Elapsed.TotalSeconds)) React(pressedPart);
        }
        bool Combo(Mood part, double t)
        {
            bool ear = part == Mood.LeftEar || part == Mood.RightEar;
            bool wasEar = lastPart == Mood.LeftEar || lastPart == Mood.RightEar;
            tapCount = t - lastTap < .62 && lastPart == part ? tapCount + 1 : 1;
            earRun = ear && wasEar && lastPart != part && t - lastTap < .9 ? earRun + 1 : (ear ? 1 : 0);
            lastPart = part; lastTap = t;
            if (earRun >= 4) { earRun = 0; Play(Mood.Dance, 3.2); }
            else if (ear && tapCount == 3) Play(Mood.Blush, 2.2);
            else if (part == Mood.TailWag && tapCount == 3) Play(Mood.FluffTail, 1.8);
            else if (part == Mood.Love && tapCount >= 5) Play(Mood.Sulk, 3.6);
            else if (part == Mood.Love && tapCount >= 3) Play(Mood.Puff, 3.2);
            else if (part == Mood.Love && tapCount == 2) Play(Mood.Jump, 1.05);
            else if (part == Mood.Love && t < thankfulUntil) { thankfulUntil = 0; Play(Mood.Welcome, 1.6); }
            else return false;
            return true;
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
            if (chasing && m == Mood.Sleep) SetChase(false);
            if (peekSide != 0 && (manualSleep || pet.Art.EdgeSleep != 0)) edgeDeadline = 0;
            pet.Art.EdgeSleep = 0;
            pet.Art.EdgeWake = 0;
            afterMeal = Mood.Idle;
            if (m != Mood.Idle) ResetWatch();
            strokeZone = 0;
            manualSleep = false;
            pet.Mode = m;
            started = clock.Elapsed.TotalSeconds;
            until = started + seconds;
            if (m == Mood.Petting || m == Mood.Nuzzle || m == Mood.Calm || m == Mood.Forgive)
            {
                smileAt = started + 1.8;
                askAt = 0;
            }
            if (m == Mood.Puff || m == Mood.Sulk) smileAt = askAt = 0;
            if (m == Mood.Idle) next = started + random.Next(8, 21);
        }
        Mood Choose(Mood[] pool, ref Mood previous)
        {
            Mood m;
            do { m = pool[random.Next(pool.Length)]; } while (m == previous);
            previous = m;
            return m;
        }
        void Routine(Mood m)
        {
            pet.Art.Attention = attentionX < 0 ? -1 : 1;
            Play(m, RoutineTimes[(int)m - (int)Mood.Listen]);
        }
        void FinishAction(double t)
        {
            if (afterMeal != Mood.Idle) { Play(afterMeal, afterMeal == Mood.Gift ? 2.3 : 2.6); return; }
            if (pet.Mode == Mood.Beg) { Routine(Mood.Ignored); return; }
            if (pet.Mode == Mood.Stash) stashUntil = t + 300;
            if (pet.Mode == Mood.Glance && !nearby) askAt = t + random.Next(9, 18);
            if (pet.Mode == Mood.Petting || pet.Mode == Mood.Nuzzle) smileAt = t + 1;
            Play(Mood.Idle, double.PositiveInfinity);
            pauseUntil = t + .85;
        }
        void PickIdleAction(double t)
        {
            if (t < pauseUntil) return;
            if (peekSide != 0 && !edgeOpen && edgeDeadline - t < 5) return;
            if (earAt > 0 && t >= earAt)
            {
                double late = t - earAt;
                earAt = 0;
                if (late < 32) { Routine(soreEar); return; }
            }
            if (fullAt > 0 && t >= fullAt)
            {
                double late = t - fullAt;
                fullAt = 0;
                if (late < 32) { Routine(Mood.Full); return; }
            }
            if (smileAt > 0 && t >= smileAt && !nearby)
            {
                double late = t - smileAt;
                smileAt = 0;
                if (late < 24) { Routine(Mood.SecretSmile); return; }
            }
            if (tasteAt > 0 && t >= tasteAt)
            {
                double late = t - tasteAt;
                tasteAt = 0;
                if (late < 60) { Routine(Mood.Savor); return; }
            }
            if (askAt > 0 && t >= askAt)
            {
                double late = t - askAt;
                askAt = 0;
                if (!nearby && late < 8) { Routine(Mood.Beg); return; }
            }
            if (t >= nextRare && peekSide == 0)
            {
                nextRare = t + random.Next(1320, 2701);
                Routine(Choose(Rare, ref lastRare));
            }
            else if (t >= nextStory && peekSide == 0)
            {
                nextStory = t + random.Next(60, 181);
                if (t < stashUntil) { stashUntil = 0; Routine(Mood.LostNut); return; }
                Mood m = Choose(Stories, ref lastStory);
                if (m == Mood.Idle) PlayRandomAction();
                else Routine(m);
            }
            else if (t >= next)
            {
                Mood m = Choose(Small, ref lastSmall);
                if (m == Mood.Glance && nearby) m = Mood.Listen;
                if (m == Mood.Crave && t - recentFeed < 55) m = Mood.Blank;
                Routine(m);
            }
        }
        void Notice(double px, double py, double t)
        {
            bool close = (px - 105) * (px - 105) + (py - 138) * (py - 138) < 118 * 118;
            bool approach = close && !nearby;
            nearby = close;
            if (approach && pet.Mode == Mood.Glance) Routine(Mood.LookAway);
            else if (approach && pet.Mode >= Mood.Listen && pet.Mode != Mood.Beg && pet.Mode != Mood.LookAway)
                Play(Mood.Idle, double.PositiveInfinity);
            if (close) askAt = 0;
            attentionX = px - 105;
        }
        void SetChase(bool enabled)
        {
            chasing = enabled;
            running = false;
            chaseVelocity = new Vector();
            runDistance = pet.Art.Run = pet.Art.Stride = pet.Art.RunTurn = pet.Art.TailFlip = 0;
            pet.Art.Arrived = -10;
            chaseStart = clock.Elapsed.TotalSeconds;
            pet.Art.ChaseSince = enabled ? chaseStart : -10;
            if (enabled)
            {
                peekSide = 0;
                edgeDeadline = 0;
                Play(Mood.Idle, double.PositiveInfinity);
            }
            else if (pet.Mode == Mood.Idle)
            {
                Play(Mood.Land, .75);
                CheckPeekEdge();
            }
        }
        void Chase(Vector delta, double t, double dt, bool pause)
        {
            dt = Math.Max(0, Math.Min(dt, .05));
            double distance = delta.Length;
            if (pause || t - chaseStart < .21)
            {
                chaseVelocity = new Vector();
                running = false;
                runDistance = 0;
            }
            else
            {
                if (distance > Width * .83) running = true;
                double speed = running ? Math.Min(Width * 7.5, Math.Max(0, (distance - Width * .64) * 8)) : 0;
                Vector target = delta * (speed / Math.Max(1, distance));
                chaseVelocity += (target - chaseVelocity) * (1 - Math.Exp(-13 * dt));
                if (distance <= Width * .66) chaseVelocity = new Vector();
                Vector step = chaseVelocity * dt;
                double room = Math.Max(0, distance - Width * .62);
                if (step.Length > room) step *= room / step.Length;
                double x0 = SystemParameters.VirtualScreenLeft, y0 = SystemParameters.VirtualScreenTop;
                double x1 = x0 + SystemParameters.VirtualScreenWidth - Width;
                double y1 = y0 + SystemParameters.VirtualScreenHeight - Height;
                double nx = Math.Max(x0, Math.Min(x1, Left + step.X));
                double ny = Math.Max(y0, Math.Min(y1, Top + step.Y));
                Vector actual = new Vector(nx - Left, ny - Top);
                if (actual.Length > .01)
                {
                    Left = nx;
                    Top = ny;
                    runDistance += actual.Length;
                    pet.Art.Stride += actual.Length / Width * 3.65;
                }
                if (actual.Length < .08 && speed > 0 && step.Length > .15) chaseVelocity = new Vector();
                if (running && chaseVelocity.Length < Width * .13 && (speed < Width * .16 || actual.Length < .08))
                {
                    if (runDistance > Width * .64) pet.Art.Arrived = t;
                    runDistance = 0;
                    running = false;
                    chaseVelocity = new Vector();
                }
            }
            double pace = Math.Min(1, chaseVelocity.Length / (Width * 5.4));
            pet.Art.Run += (Math.Sqrt(pace) - pet.Art.Run) * (1 - Math.Exp(-16 * dt));
            double dir = chaseVelocity.X / Math.Max(Width, chaseVelocity.Length);
            pet.Art.RunTurn += (dir - pet.Art.RunTurn) * (1 - Math.Exp(-11 * dt));
            double flip = pet.Art.RunTurn > .09 && pet.Art.Run > .15 ? 1 : 0;
            pet.Art.TailFlip += (flip - pet.Art.TailFlip) * (1 - Math.Exp(-18 * dt));
            if (pet.Art.TailFlip < .002) pet.Art.TailFlip = 0;
            if (pet.Art.Run < .002) pet.Art.Run = 0;
        }
        void Tick(object sender, EventArgs e)
        {
            if (!pet.IsVisible) return;
            double t = clock.Elapsed.TotalSeconds;
            if (t >= until) FinishAction(t);
            UpdateEdgeRest(t, pet.IsMouseOver || pet.ContextMenu.IsOpen || pet.IsMouseCaptured);
            // 趴边偷看平滑缩进 / 探头
            if (peekSide != 0 && !dragging)
            {
                Rect area = SystemParameters.WorkArea;
                double hide = edgeOpen ? Width * .12 : Width * .40;
                double targetLeft = peekSide < 0 ? area.Left - hide : area.Right - Width + hide;
                Left += (targetLeft - Left) * (1 - Math.Exp(-10 * Math.Max(0, t - pet.Time)));
            }
            double x = 0, y = 0;
            ScreenPoint pointer;
            bool canBrush = pet.Mode == Mood.Idle || pet.Mode == Mood.Nuzzle || pet.Mode == Mood.Puff || pet.Mode == Mood.Sulk || pet.Mode >= Mood.Listen;
            if ((canBrush || chasing) && GetCursorPos(out pointer))
            {
                Point q = pet.PointFromScreen(new Point(pointer.X, pointer.Y));
                if (chasing)
                {
                    bool pause = pet.Mode != Mood.Idle || pet.IsMouseCaptured || pet.ContextMenu.IsOpen ||
                        t < pet.LiftEnd || Mouse.LeftButton == MouseButtonState.Pressed ||
                        Mouse.RightButton == MouseButtonState.Pressed || Mouse.MiddleButton == MouseButtonState.Pressed;
                    Chase(new Vector(q.X - Width * .4, q.Y - Height * .59), t, t - pet.Time, pause);
                }
                double px = q.X * 256 / Width, py = q.Y * 248 / Height;
                if (canBrush && (!chasing || (pet.IsMouseOver && pet.Art.Run < .06)) &&
                    !pet.IsMouseCaptured && !pet.ContextMenu.IsOpen && t >= pet.LiftEnd &&
                    Mouse.LeftButton == MouseButtonState.Released && Mouse.RightButton == MouseButtonState.Released &&
                    Mouse.MiddleButton == MouseButtonState.Released)
                {
                    Notice(px, py, t);
                    if (pet.Mode == Mood.Idle) Watch(px, py, t);
                    if (pet.Mode >= Mood.Listen || pet.Mode == Mood.Idle || pet.Mode == Mood.Nuzzle || pet.Mode == Mood.Puff || pet.Mode == Mood.Sulk)
                        Brush(px, py, t);
                }
                else { strokeZone = 0; ResetWatch(); }
                if (pet.Mode == Mood.Nuzzle) x = Math.Max(-1, Math.Min(1, (px - 100) / 48));
                else if (pet.Mode == Mood.Idle)
                {
                    double dx = q.X - Width * .42, dy = q.Y - Height * .59;
                    double radius = Math.Sqrt(dx * dx + dy * dy);
                    double weight = Math.Max(0, Math.Min(1, (490 - radius) / 130)) / Math.Max(70, radius);
                    if (chasing) weight = 1 / Math.Max(70, radius);
                    x = dx * weight;
                    y = dy * weight;
                }
            }
            if (!chasing && pet.Mode == Mood.Idle && t >= pet.LiftEnd && !pet.ContextMenu.IsOpen && !pet.IsMouseCaptured)
                PickIdleAction(t);
            double smooth = 1 - Math.Exp(-13 * Math.Max(0, t - pet.Time));
            if (t < pet.LiftEnd) AdvanceLift(t);
            pet.LookX += (x - pet.LookX) * smooth;
            pet.LookY += (y - pet.LookY) * smooth;
            pet.Time = t;
            pet.Age = t - started;
            pet.LeftToPlay = until - t;
            pet.InvalidateVisual();
            bool fast = t < pet.LiftEnd || (pet.Mode != Mood.Sleep && (pet.Mode != Mood.Idle || x != 0 || y != 0 || peekSide != 0));
            int ms = chasing || t < pet.LiftEnd || (pet.Mode == Mood.Sleep && pet.Age < 1.8) ? 16 :
                pet.Mode == Mood.Sleep ? 40 : fast ? (pet.Mode == Mood.Idle ? 25 : 16) : 50;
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
