using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Lizi
{
    public enum Mood
    {
        Idle, Love, Jump, Work, Sleep, Sulk, Wave, LeftEar, RightEar, TailWag, Chin, Petting, Feed,
        StoreNut, FluffTail, Dig, Sneeze, Blush, Yawn, Puff, Dizzy, Melt, Celebrate, Stretch, Ball,
        Dance, Sing, Magic, Ninja, Float, Spin, Peekaboo, Shock, Tea, Reading, Crown, Firework,
        Nuzzle, Groom, Forgive, Calm, PounceLeft, PounceRight, LiftLeft, LiftRight, LiftTail,
        WinkLeft, WinkRight, Reach, Duck, Carry, Land, Bounce, Gift, Welcome,
        Listen, Scratch, Preen, Blank, StandTall, ChaseTail, Stash, LostNut, Crave, Full, Doze, Glance, LookAway,
        Beg, Ignored, SecretSmile, RubLeft, RubRight, Savor, Spooked, Practice, Balance, Drool, Rebel, Idea, HugNut
    }

    public sealed class Chestnut
    {
        const string Line = "#422619", Orange = "#FF7929", Milk = "#FFF3D8";
        const string ExtraHeart = "#FF7466", BlushPink = "#FF8E7A", TearBlue = "#7CCBFF";
        const string SteamStroke = "#E5B48A", DirtLight = "#B86A35", DirtDark = "#8A4C24";
        const string NutShell = "#A64B26", NutLine = "#642F1C", NutShade = "#80351F",
            NutBase = "#F4C27D", NutShine = "#F5A560", Crumb = "#CD6C25";
        const string Gold = "#FFC857", GoldDeep = "#E09A1F", MagicPurple = "#B47BFF",
            GhostBlue = "#D9F3FF", TeaBrown = "#C68642", BookCover = "#8C4A27", SmokeWhite = "#FFF9EE";
        static readonly string[] ConfettiColors = { "#FF7929", "#FFC857", "#FF7466", "#FFF3D8", "#7CD49A" };
        static readonly string[] NoteColors = { "#FF7929", "#FF7466", "#FFC857", "#B47BFF" };
        static readonly string[] FireworkColors = { "#FF7466", "#FFC857", "#7CCBFF", "#B47BFF", "#7CD49A" };
        static readonly Dictionary<string, Brush> colors = new Dictionary<string, Brush>();
        static readonly Dictionary<string, Pen> pens = new Dictionary<string, Pen>();
        static readonly Dictionary<string, Geometry> paths = new Dictionary<string, Geometry>();
        DrawingContext d;

        static Brush Paint(string c)
        {
            if (c == null) return null;
            Brush b;
            if (!colors.TryGetValue(c, out b))
            {
                b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
                b.Freeze();
                colors.Add(c, b);
            }
            return b;
        }
        static Pen Edge(double width, string color)
        {
            if (width <= 0) return null;
            string key = color + width;
            Pen p;
            if (!pens.TryGetValue(key, out p))
            {
                p = new Pen(Paint(color), width) { LineJoin = PenLineJoin.Round,
                    StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                p.Freeze();
                pens.Add(key, p);
            }
            return p;
        }
        static Geometry Shape(string data)
        {
            Geometry g;
            if (!paths.TryGetValue(data, out g))
            {
                g = Geometry.Parse(data);
                g.Freeze();
                paths.Add(data, g);
            }
            return g;
        }
        void Path(string data, string color, double width = 0, string edge = Line)
        {
            d.DrawGeometry(Paint(color), Edge(width, edge), Shape(data));
        }
        void Oval(double x, double y, double w, double h, string color, double width = 0, string edge = Line)
        {
            if (w <= .05 || h <= .05) return;
            d.DrawEllipse(Paint(color), Edge(width, edge), new Point(x, y), w, h);
        }
        void Alpha(double a) { d.PushOpacity(Clamp(a)); }
        void Move(double x, double y) { d.PushTransform(new TranslateTransform(x, y)); }
        void Turn(double angle, double x, double y) { d.PushTransform(new RotateTransform(angle, x, y)); }
        void Scale(double x, double y, double cx, double cy) { d.PushTransform(new ScaleTransform(x, y, cx, cy)); }
        void Pop(int n = 1) { for (int i = 0; i < n; i++) d.Pop(); }
        static double Clamp(double t) { return Math.Max(0, Math.Min(1, t)); }
        static double Ease(double t) { t = Clamp(t); return t * t * (3 - 2 * t); }
        static double Sin(double t) { return Math.Sin(t); }
        static double Pulse(double t, double center, double width)
        {
            return Ease(1 - Math.Abs(t - center) / width);
        }
        const string Body = "M31 142 C31 126 38 111 42 103 Q42 61 53 58 Q61 54 87 76 Q106 72 128 76 Q154 54 162 58 Q173 61 173 103 C181 116 185 129 185 145 C185 188 154 203 108 203 C61 203 31 187 31 142Z";
        const string Tail = "M140 194 C183 176 166 110 224 96 Q233 94 235 106 C249 165 213 215 140 194Z";

        Matrix bodyInverse, tailInverse;
        Geometry outline;

        public static bool OnTail(double x, double y)
        {
            return x >= 169 && x <= 242 && y >= 91 && y <= 201 && Shape(Tail).FillContains(new Point(x + 8, y));
        }

        public Mood HitPart(Point point)
        {
            if (outline == null) return Mood.Love;
            Point p = bodyInverse.Transform(point);
            if (outline.FillContains(p))
            {
                if (p.Y < 99 && p.X < 86) return Mood.LeftEar;
                if (p.Y < 99 && p.X > 129) return Mood.RightEar;
                if (p.Y >= 174 && Math.Abs(p.X - 108) <= 37) return Mood.Chin;
            }
            else if (Shape(Tail).FillContains(tailInverse.Transform(point))) return Mood.TailWag;
            return Mood.Love;
        }

        static Geometry EarOutline(int ear, double fold, double droop, double bendL, double bendR)
        {
            fold = Math.Min(10, fold);
            droop = Math.Min(9, droop);
            if (Math.Abs(bendL) + Math.Abs(bendR) > .25)
            {
                double l = Math.Max(-5, Math.Min(10, bendL + (droop > 0 ? droop : ear < 0 ? fold : 0)));
                double r = Math.Max(-5, Math.Min(10, bendR + (droop > 0 ? droop : ear > 0 ? fold : 0)));
                var fmt = System.Globalization.CultureInfo.InvariantCulture;
                return Geometry.Parse(Body
                    .Replace("42 61 53 58 Q61 54", string.Format(fmt, "42 {0} {1} {2} Q61 {3}", 61 + l, 53 - .4 * l, 58 + l, 54 + l))
                    .Replace("154 54 162 58 Q173 61", string.Format(fmt, "154 {0} {1} {2} Q173 {3}", 54 + r, 162 + .4 * r, 58 + r, 61 + r)));
            }
            if ((ear == 0 || fold == 0) && droop == 0) return Shape(Body);
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            string data = Body;
            if (droop > 0)
            {
                data = data
                    .Replace("42 61 53 58 Q61 54", string.Format(culture,
                        "42 {0} {1} {2} Q61 {3}", 61 + droop, 53 - droop * .4, 58 + droop, 54 + droop))
                    .Replace("154 54 162 58 Q173 61", string.Format(culture,
                        "154 {0} {1} {2} Q173 {3}", 54 + droop, 162 + droop * .4, 58 + droop, 61 + droop));
            }
            else if (ear < 0)
            {
                data = data.Replace("42 61 53 58 Q61 54", string.Format(culture,
                    "42 {0} {1} {2} Q61 {3}", 61 + fold, 53 - Math.Max(0, fold) * .45, 58 + fold, 54 + fold));
            }
            else if (ear > 0)
            {
                data = data.Replace("154 54 162 58 Q173 61", string.Format(culture,
                    "154 {0} {1} {2} Q173 {3}", 54 + fold, 162 + Math.Max(0, fold) * .45, 58 + fold, 61 + fold));
            }
            return Geometry.Parse(data);
        }

        static Geometry PinnedEar(int side, Point tip, double other)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            string data = Body;
            double lx = side < 0 ? tip.X : 53 - other * .4, ly = side < 0 ? tip.Y : 58 + other;
            double rx = side > 0 ? tip.X : 162 + other * .4, ry = side > 0 ? tip.Y : 58 + other;
            data = data.Replace("42 61 53 58 Q61 54", string.Format(culture,
                "{0} {1} {2} {3} Q{4} {5}", lx - 10, ly + 3, lx, ly, lx + 8, ly - 3));
            data = data.Replace("154 54 162 58 Q173 61", string.Format(culture,
                "{0} {1} {2} {3} Q{4} {5}", rx - 8, ry - 3, rx, ry, rx + 10, ry + 3));
            return Geometry.Parse(data);
        }

        void DrawTail(double angle, double wag, double fluff)
        {
            double px = 158 - wag * 17;
            double py = 187 + wag * 7;
            Turn(angle, px, py);
            if (fluff > 0) Scale(1 + fluff * .16, 1 + fluff * .16, 160, 185);
            Path(Tail, Orange);
            d.PushClip(Shape(Tail));
            Path("M178 113 Q194 146 241 141 L240 164 Q194 170 169 138Z", Milk);
            Pop();
            if (wag > .25) Path("M211 86Q222 80 233 80M213 76L222 72", null, 4, Orange);
            if (fluff > .2)
            {
                Alpha(fluff);
                Path("M234 94L243 87M240 112L250 110M238 134L248 138M195 86L191 75", null, 3.4, Orange);
                Pop();
            }
            if (fluff > 0) Pop();
            Pop();
        }
        void DrawEye(double x, double blink, bool smile, bool sleep, bool squeeze, bool dizzy, bool surprised, bool shock, bool starEye, double t)
        {
            Move(x, 0);
            if (dizzy)
            {
                Turn(t * 260 * (x < 0 ? 1 : -1), 0, 0);
                Path("M0 0 C2 -3 5 -1 5 2 C5 6 -1 8 -5 6 C-9 4 -10 -3 -6 -7 C-2 -10 5 -10 8 -5", null, 2.8);
                Pop();
            }
            else if (shock)
            {
                Oval(0, 0, 9.2, 10.2, "#FFFFFF", 2.6, Line);
                Oval(0, 0, 2.8, 3.0, Line);
            }
            else if (starEye)
            {
                Oval(0, 0, 7.2, 7.6, Line);
                DrawStar(.62, Gold);
            }
            else if (squeeze)
            {
                double dir = x < 0 ? 1 : -1;
                Path(dir > 0 ? "M-6 -5 L5 0 L-6 5" : "M6 -5 L-5 0 L6 5", null, 4.6);
            }
            else if (smile) Path("M-7 1 Q0 -10 7 1", null, 5.4);
            else if (sleep) Path("M-7 0 Q0 6 7 0", null, 5);
            else if (surprised) Oval(0, 0, 7.6, 8.2, Line);
            else Oval(0, 0, 6.3, 6.8 - 5.2 * blink, Line);
            Pop();
        }
        void DrawNote(double size, string color)
        {
            Scale(size, size, 0, 0);
            Oval(-4, 6, 4.5, 3.2, color);
            Path("M0 6 V-10 Q7 -8 8 -2", null, 2.6, color);
            Pop();
        }
        void DrawSmokePuff(double cx, double cy, double r, double a)
        {
            Alpha(a);
            Oval(cx, cy, r, r * .85, SmokeWhite, 1.5, SteamStroke);
            Oval(cx - r * .65, cy + r * .18, r * .68, r * .58, SmokeWhite);
            Oval(cx + r * .65, cy + r * .15, r * .66, r * .56, SmokeWhite);
            Pop();
        }
        void DrawStar(double size, string color)
        {
            Scale(size, size, 0, 0);
            Path("M0 -8 L2.3 -2.4 L8 -2 L3.4 1.9 L4.9 7.8 L0 4.6 L-4.9 7.8 L-3.4 1.9 L-8 -2 L-2.3 -2.4Z", color);
            Pop();
        }
        void DrawHeart(string color)
        {
            Path("M0 -6 C-14 -23 -30 -3 0 15 C30 -3 14 -23 0 -6Z", color);
        }
        void DrawNut()
        {
            Move(-20, -20);
            Path("M20 2C17 9 3 10 2 24Q1 37 20 37Q39 37 38 24C37 10 24 10 20 2Z", NutShell, 1.6, NutLine);
            Path("M23 7C35 18 29 31 12 32Q36 39 37 25C37 16 30 12 23 7Z", NutShade);
            Path("M4 28C10 23 28 22 36 28Q34 36 20 36Q6 36 4 28Z", NutBase);
            Path("M8 20Q9.5 16 14 14", null, 2.7, NutShine);
            Pop();
        }
        void DrawFace(double x, double y, double blink, bool smile, bool sleep, bool eating,
            double work, double t, double age, int wink, double cheeks, double blush,
            double puff, double yawn, bool squeezeEyes, bool dizzy, bool surprised, bool angryBrows, bool melt,
            bool shock, bool starEye, bool singing, bool glasses, bool pulled, double chew, double lick)
        {
            Move(x, y);
            Path("M19 151 Q35 155 53 135 C70 114 89 119 108 131 C127 119 146 114 163 135 Q181 155 197 151 L200 222 H16Z", Milk);
            Move(108, 148);
            if (chew > 0)
            {
                double bite = Sin(age * 14);
                for (int i = -1; i <= 1; i += 2)
                {
                    double amount = chew * (.52 + .48 * i * bite);
                    Oval(i * 48, 13, 16 + amount * 10, 9 + amount * 11, Milk);
                    Alpha(amount * .55);
                    Oval(i * 49, 14, 9 + amount * 3, 6, BlushPink);
                    Pop();
                }
            }
            // 鼓腮帮（藏坚果 / 气鼓鼓）
            if (cheeks > 0)
            {
                double rx = 18 + cheeks * 10;
                double ry = 13 + cheeks * 7;
                Oval(-43 - cheeks * 4, 15, rx, ry, Milk);
                Oval(43 + cheeks * 4, 15, rx, ry, Milk);
            }
            if (blush > 0 || puff > 0)
            {
                Alpha(Math.Max(blush * .68, puff * .45));
                Oval(-45, 16, 13 + puff * 4, 7.5 + puff * 2, BlushPink);
                Oval(45, 16, 13 + puff * 4, 7.5 + puff * 2, BlushPink);
                Pop();
            }
            if (blush > .25)
            {
                Alpha(blush * .85);
                Path("M-52 13L-49 18M-46 13L-43 18M-40 13L-37 18M37 18L40 13M43 18L46 13M49 18L52 13", null, 2.2, ExtraHeart);
                Pop();
            }
            if (angryBrows)
            {
                Path("M-39 -14 L-21 -8 M39 -14 L21 -8", null, 4.2);
            }
            DrawEye(-30, blink, smile || wink < 0, sleep || melt, squeezeEyes, dizzy, surprised, shock, starEye, t);
            DrawEye(30, blink, smile || wink > 0, sleep || melt, squeezeEyes, dizzy, surprised, shock, starEye, t);
            if (glasses)
            {
                Oval(-30, 0, 14.5, 13.5, null, 2.8, GoldDeep);
                Oval(30, 0, 14.5, 13.5, null, 2.8, GoldDeep);
                Path("M-15.5 0 Q0 -4 15.5 0 M-44.5 -1 L-52 -4 M44.5 -1 L52 -4", null, 2.6, GoldDeep);
            }
            // 嘴巴
            if (shock)
            {
                Oval(0, 12, 6.2, 8.2, Line);
                Oval(0, 15, 3.2, 2.8, ExtraHeart);
            }
            else if (singing)
            {
                double sOpen = Math.Abs(Sin(age * 11));
                Oval(0, 11, 5.2 + sOpen * 2.2, 4.6 + sOpen * 4.4, Line);
                Oval(0, 14 + sOpen * 1.2, 3.0, 2.0, ExtraHeart);
            }
            else if (dizzy)
            {
                Path("M-9 11 Q-4.5 6 0 11 Q4.5 16 9 11", null, 3.6);
            }
            else if (yawn > .15)
            {
                Oval(0, 12, 5 + yawn * 5.2, 4 + yawn * 9.5, Line);
                if (yawn > .45) Oval(0, 17, 4.5 * yawn, 3.2 * yawn, ExtraHeart);
            }
            else if (puff > .2 || pulled)
            {
                Path("M-6 10 Q0 7 6 10", null, 4);
            }
            else if (cheeks > .25)
            {
                Path("M-6 11 Q0 14 6 11", null, 3.8);
            }
            else if (eating)
            {
                Oval(0, 10, 6.4, 5 + Sin(age * 21) * 3, Line);
            }
            else if (melt)
            {
                Path("M-6 8 Q0 13 6 8", null, 3.8);
            }
            else if (surprised)
            {
                Oval(0, 10, 4.2, 5.2, Line);
            }
            else if (smile)
            {
                Path("M-7 6 Q0 8 7 6 Q6 16 0 16 Q-6 16 -7 6Z", Line);
            }
            else Path("M-5 7 Q0 13 5 7", null, 3.8);
            if (lick > 0) Oval(lick * 5, 11 + lick * 4, 4 * lick, 5 * lick, ExtraHeart);
            Pop(2);
            if (work > 0)
            {
                for (int i = -1; i <= 1; ++i)
                    Oval(108 + i * 14, 103 - 6 * Math.Max(0, Sin(6 * t - i * 1.2)), 4.5 * work, 4.5 * work, Milk);
            }
        }
        struct Moment
        {
            public double dx, dy, tilt, squash, fx, fy, tail, fold, shut, nap, smile, big, shy, squeeze, pout, back, lick, chew, belly, paw, px, py, nut, nx, ny, turn, shine, wink;
        }
        public int Attention = 1;
        static double Beat(double t, double start, double stop, double ramp)
        {
            return Ease((t - start) / ramp) * Ease((stop - t) / ramp);
        }
        static Moment Act(Mood m, double t, int side)
        {
            Moment v = new Moment();
            switch (m)
            {
                case Mood.Listen:
                    v.fx = side*8*Beat(t,.12,1.55,.22);
                    v.fy = -6*Beat(t,.2,1.3,.32);
                    v.tilt = side*6*Beat(t,.26,1.65,.34);
                    v.fold = side*(14*Pulse(t,.38,.15)+8*Pulse(t,.74,.12));
                    v.shut = Pulse(t,1.43,.11);
                    break;
                case Mood.Scratch:
                case Mood.RubLeft:
                case Mood.RubRight:
                    double hand = m==Mood.RubLeft ? -1 : m==Mood.RubRight ? 1 : side;
                    double reach = Beat(t,.15,1.96,.32), itch = Beat(t,.4,1.72,.17);
                    double scratch = itch*Sin(25*t+Sin(t*6));
                    v.tilt = hand*(9*reach+3*scratch-5*Pulse(t,2.07,.25));
                    v.fold = hand*(10*reach+6*scratch);
                    v.squash = .05*reach+.028*scratch;
                    v.fx = hand*7*reach;
                    v.paw = reach;
                    v.px = 108+hand*(61+7*reach+3*scratch);
                    v.py = 171-(m==Mood.Scratch?42:70)*reach+8*scratch;
                    v.squeeze = Pulse(t,.78,.41);
                    v.smile = Beat(t,1.14,2.46,.26);
                    v.shy = .42*v.smile;
                    v.tail = -12*reach+6*scratch;
                    break;
                case Mood.Preen:
                    double wash = Beat(t,.13,2.45,.38);
                    double scrub = wash*Sin(10*t);
                    double shake = Beat(t,2.41,3.26,.18);
                    v.tilt = -side*(11*wash+3*scrub)+shake*11*Sin(24*t);
                    v.fx = -12*side*wash;
                    v.fy = 11*wash+4*scrub;
                    v.paw = wash;
                    v.px = 108-side*(36+9*scrub);
                    v.py = 185-wash*21+14*scrub;
                    v.lick = Pulse(t,.52,.15)+Pulse(t,1.76,.16);
                    v.shut = Pulse(t,1.06,.28)+Pulse(t,2.16,.24);
                    v.squeeze = shake;
                    v.tail = -15*wash+14*shake*Sin(t*21-1);
                    v.squash = .1*wash+.048*shake*Sin(t*24);
                    v.smile = Beat(t,3.15,3.92,.18);
                    break;
                case Mood.Blank:
                    v.fx = 12*side*Beat(t,.1,2.59,.31);
                    v.fy = -10*Beat(t,.24,2.6,.27);
                    v.tilt = side*7*Beat(t,.31,2.72,.45);
                    v.shut = Pulse(t,2.59,.1)+Pulse(t,3.13,.12);
                    v.big = Pulse(t,2.81,.19);
                    v.dy = -9*Pulse(t,2.81,.16);
                    v.fold = -side*13*Pulse(t,2.94,.16);
                    break;
                case Mood.StandTall:
                    double tall = Beat(t,.38,1.95,.47);
                    v.squash = .09*Pulse(t,.28,.24)-.188*tall+.18*Pulse(t,2.03,.24)-.04*Pulse(t,2.32,.16);
                    v.fy = -9*tall;
                    v.tilt = tall*3*Sin(t*12);
                    v.tail = -21*tall+8*Pulse(t,2.05,.23);
                    v.squeeze = Pulse(t,2.04,.25);
                    v.smile = Pulse(t,2.39,.28);
                    break;
                case Mood.ChaseTail:
                    double stalk = Beat(t,.1,2.36,.32);
                    double leap = Beat(t,2.02,3.69,.44);
                    v.tail = -stalk*(16+11*Sin(8*t))-38*Pulse(t,2.32,.4)-13*leap;
                    v.fx = 17*stalk+9*leap-11*Pulse(t,3.63,.3);
                    v.fy = -6*stalk+10*leap;
                    v.tilt = 10*stalk+14*leap;
                    v.dx = 20*leap;
                    v.dy = -27*Pulse(t,2.31,.32);
                    v.squash = .17*Pulse(t,1.91,.34)+.21*Pulse(t,2.64,.24)-.055*Pulse(t,2.96,.17);
                    v.squeeze = Pulse(t,2.64,.26);
                    v.big = Beat(t,2.91,3.57,.14);
                    v.shy = Beat(t,3.35,4.23,.29);
                    break;
                case Mood.Stash:
                    double hide = Beat(t,2.45,4.38,.85);
                    v.fx = -14*Pulse(t,1.08,.45)+16*Pulse(t,1.94,.46)+15*hide;
                    v.tilt = v.fx*.56;
                    v.fy = 8*Beat(t,.1,1,.28)+6*hide;
                    v.tail = -27*Pulse(t,3,.72);
                    v.nut = Beat(t,.18,3.46,.29);
                    v.nx = 111+79*hide;
                    v.ny = 188-26*Pulse(t,2.92,.51);
                    v.turn = 113*hide;
                    v.smile = Beat(t,3.47,4.43,.25);
                    v.shut = Pulse(t,1.45,.1);
                    break;
                case Mood.LostNut:
                    double pop = Pulse(t,2.96,.47), roll = Beat(t,2.58,5.12,1.04);
                    v.tilt = -12*Pulse(t,.73,.56)+14*Pulse(t,1.75,.53);
                    v.fx = v.tilt+13*roll;
                    v.fy = 11*Beat(t,.16,4.62,.44);
                    v.dy = -36*pop;
                    v.squash = .16*Pulse(t,2.41,.28)+.15*Pulse(t,3.43,.21);
                    v.nut = Beat(t,2.57,4.98,.28);
                    v.nx = 114+72*roll;
                    v.ny = 201-10*Pulse(t,3.27,.28)-4*Pulse(t,3.74,.19);
                    v.turn = 330*roll;
                    v.big = Beat(t,2.7,3.99,.22);
                    v.smile = Beat(t,4.05,5.09,.21);
                    v.shy = .7*v.smile;
                    break;
                case Mood.Crave:
                case Mood.Savor:
                    v.lick = Pulse(t,.7,.18)+.83*Pulse(t,1.12,.13);
                    v.fy = -6*Pulse(t,.43,.32)+7*Pulse(t,1.46,.21);
                    v.squash = -.052*Pulse(t,1.49,.16)+.045*Pulse(t,1.69,.13);
                    v.chew = m==Mood.Savor ? Beat(t,.18,1.54,.3)*.64 : 0;
                    v.smile = m==Mood.Savor ? Beat(t,1.16,2.75,.3) : Pulse(t,1.98,.29);
                    v.shy = .64*v.smile;
                    v.tilt = side*6*v.smile;
                    v.shut = Pulse(t,1.49,.18);
                    break;
                case Mood.Full:
                    double hic = Pulse(t,1.57,.16)+.62*Pulse(t,2.41,.15);
                    v.belly = Beat(t,.1,3.9,.55);
                    v.squash = v.belly*.105-hic*.17+.08*Pulse(t,1.76,.16)+.06*Pulse(t,2.6,.17);
                    v.dy = -13*hic;
                    v.fy = 6*v.belly-8*hic;
                    v.big = hic;
                    v.smile = Pulse(t,.82,.47)+Pulse(t,3.23,.59);
                    v.shy = v.smile*.52;
                    v.tail = -12*v.belly+12*hic;
                    break;
                case Mood.Doze:
                    double nod = Pulse(t,1.72,1.27)+Pulse(t,4.62,1.22)+Pulse(t,6.27,.77);
                    double jolt = Pulse(t,2.42,.23);
                    v.nap = Beat(t,6.24,22.8,1.42);
                    v.shut = Math.Max(0,nod*1.06-jolt);
                    v.tilt = side*(9*nod-10*jolt+4*v.nap);
                    v.squash = .128*nod-.13*jolt;
                    v.fy = 8*nod-12*jolt;
                    v.big = Beat(t,2.29,3.17,.15);
                    v.fx = 11*side*Pulse(t,3.09,.34);
                    v.dy = -11*jolt;
                    v.tail = -22*v.nap;
                    v.chew = .54*(Beat(t,11,12.12,.23)+Beat(t,17,18.61,.34));
                    v.fy += 2*Pulse(t,12.2,.17);
                    v.fold = -side*9*Pulse(t,15.26,.18);
                    break;
                case Mood.Glance:
                    v.fx = 14*side*Beat(t,.15,2.61,.28);
                    v.fy = -5*Beat(t,.21,2.45,.4);
                    v.tilt = side*6*Beat(t,.32,2.61,.46);
                    v.fold = side*9*Pulse(t,.4,.17);
                    v.shut = Pulse(t,1.68,.12);
                    break;
                case Mood.LookAway:
                    v.fx = side*(11-25*Ease(t/.21))*Beat(t,-.4,1.82,.29);
                    v.tilt = -9*side*Beat(t,.05,1.7,.25);
                    v.shut = Pulse(t,.16,.13);
                    v.shy = .66*Beat(t,.21,1.79,.34);
                    v.tail = -14*Pulse(t,.54,.32);
                    break;
                case Mood.Beg:
                    double lean = Beat(t,.16,4.42,.59);
                    v.dx = 11*side*lean;
                    v.fx = 9*side*lean;
                    v.fy = 7*lean;
                    v.squash = .098*lean+.036*Pulse(t,2.58,.5);
                    v.tilt = 7*side*lean;
                    v.fold = side*10*Pulse(t,2.67,.24);
                    v.tail = -lean*(8+9*Sin(t*7));
                    v.shut = Pulse(t,1.43,.12)+Pulse(t,3.28,.16);
                    break;
                case Mood.Ignored:
                    v.shut = Beat(t,.31,1.48,.36);
                    v.squash = .09*Beat(t,.15,1.7,.41);
                    v.fy = 8*Beat(t,.13,1.69,.52);
                    v.pout = Beat(t,.22,1.67,.26);
                    v.back = Beat(t,1.33,3.62,.44);
                    v.tail = -17*Beat(t,.4,3.51,.55);
                    break;
                case Mood.SecretSmile:
                    v.fx = -6*side*Pulse(t,.62,.5);
                    v.smile = Beat(t,.74,2.56,.32);
                    v.shy = .9*Beat(t,.61,2.5,.44);
                    v.tilt = -side*8*v.smile;
                    v.tail = -v.smile*(10+10*Sin(t*10));
                    v.dy = -7*Pulse(t,1.33,.33);
                    break;
                case Mood.Spooked:
                    double fear = Pulse(t,1.29,.34);
                    v.tail = -62*Pulse(t,.91,.54)+9*fear;
                    v.tilt = -11*fear+9*Pulse(t,2.07,.41);
                    v.fx = 14*Pulse(t,2.1,.6);
                    v.dy = -29*fear;
                    v.fold = 8*Pulse(t,.96,.35);
                    v.squash = -.08*fear+.19*Pulse(t,1.67,.18);
                    v.big = Beat(t,1,1.99,.12);
                    v.shy = Beat(t,2.16,3.08,.26);
                    v.shut = Pulse(t,2.62,.21);
                    break;
                case Mood.Practice:
                    v.tilt = -11*Pulse(t,.7,.53)+12*Pulse(t,1.63,.57)-7*Pulse(t,2.64,.49);
                    v.wink = Pulse(t,.72,.51)-Pulse(t,1.63,.51);
                    v.smile = Pulse(t,2.66,.62);
                    v.belly = .6*Pulse(t,2.68,.5);
                    v.fx = 14*Pulse(t,3.31,.29);
                    v.big = Pulse(t,3.32,.29);
                    v.shy = Beat(t,3.44,5.11,.34);
                    v.squash = .25*v.shy;
                    v.squeeze = v.shy;
                    v.tilt -= 8*v.shy;
                    break;
                case Mood.Balance:
                    double toss = Beat(t,.25,2.65,.71)+Beat(t,3.51,6.34,.78);
                    double slip = Beat(t,1.79,3.52,.79);
                    v.nut = Beat(t,.08,6.56,.38);
                    v.nx = 108+70*slip+4*toss*Sin(t*6);
                    v.ny = 181-123*toss-21*Pulse(t,.76,.35)-20*Pulse(t,4.06,.31)-14*Pulse(t,2.89,.2);
                    v.turn = 330*slip+toss*6*Sin(t*6);
                    v.tilt = toss*2*Sin(t*6)+11*Pulse(t,2.87,.39);
                    v.fy = -11*toss+9*slip;
                    v.fx = 14*slip;
                    v.big = Pulse(t,2.51,.34);
                    v.pout = Pulse(t,3.1,.31);
                    v.smile = Beat(t,4.84,6.34,.31);
                    v.shine = Pulse(t,5.29,.45);
                    break;
                case Mood.Drool:
                    v.nap = Beat(t,.1,6.51,.87);
                    v.fold = 8*Pulse(t,4.1,.18);
                    v.tilt = side*6*v.nap;
                    v.big = Pulse(t,6.59,.37);
                    v.paw = Beat(t,6.7,8.29,.26);
                    v.px = 108+side*(46+5*Sin((t-7.05)*9));
                    v.py = 185-32*v.paw;
                    v.squeeze = v.paw;
                    v.shy = Beat(t,7.53,9.43,.37);
                    v.fx = side*13*Pulse(t,8.67,.43);
                    break;
                case Mood.Rebel:
                    double waggle = Beat(t,.1,4.45,.36);
                    v.tail = waggle*((10+6*t)*Sin(6*t+t*t)-5*t);
                    v.tilt = waggle*(8+4*Sin(6*t));
                    v.fx = 16*waggle;
                    v.paw = Pulse(t,1.28,.43)+Pulse(t,2.69,.4)+Pulse(t,3.58,.39);
                    v.px = 173+21*v.paw;
                    v.py = 169-31*v.paw;
                    v.pout = Beat(t,1.53,3.85,.24);
                    v.squeeze = Pulse(t,3.88,.36);
                    v.squash = .18*Pulse(t,4.19,.34);
                    break;
                case Mood.Idea:
                    v.fy = -9*Beat(t,.12,2.51,.41);
                    v.shine = Pulse(t,2.36,.59);
                    v.big = Beat(t,1.92,2.88,.2);
                    v.dy = -16*Pulse(t,2.16,.26);
                    v.tilt = side*11*Pulse(t,3.55,.61);
                    v.shut = Pulse(t,2.91,.11)+Pulse(t,3.27,.12);
                    v.pout = Pulse(t,3.55,.53);
                    v.fx = -side*9*Pulse(t,3.57,.5);
                    break;
                case Mood.HugNut:
                    double hug = Beat(t,.98,13.35,.83);
                    v.nut = Beat(t,.12,13.42,.46);
                    v.nx = 184-41*hug;
                    v.ny = 192+8*hug;
                    v.turn = -16+hug*21;
                    v.smile = Pulse(t,2.07,.78);
                    v.nap = Beat(t,2.32,12.75,1.13);
                    v.tilt = -6*v.nap;
                    v.tail = -23*v.nap;
                    v.paw = hug;
                    v.px = 123;
                    v.py = 198;
                    break;
            }
            return v;
        }

        void DrawDetails(Mood mode, Moment v, double age)
        {
            if (v.nut > 0)
            {
                Move(v.nx, v.ny);
                Turn(v.turn, 0, 0);
                Scale(v.nut, v.nut, 0, 0);
                DrawNut();
                Pop(3);
            }
            if (v.paw > 0)
            {
                for (int i = 0; i < (mode == Mood.HugNut ? 2 : 1); i++)
                {
                    Move(i == 0 ? v.px : 286 - v.px, v.py);
                    Turn(i == 0 ? -22 : 22, 0, 0);
                    Scale(v.paw, v.paw, 0, 0);
                    Oval(0, 0, 13, 10, Orange, 1.5, NutShade);
                    Oval(0, -3, 8, 5, Milk);
                    Pop(3);
                }
            }
            if (v.shine > 0)
            {
                Move(182, 48 - 8 * v.shine);
                Turn(age * 85, 0, 0);
                DrawStar(1.6 * v.shine, Gold);
                Pop(2);
            }
        }
        public int EdgeSleep, WakeSide;
        public double EdgeWake;
        public double Run, Stride, RunTurn, TailFlip, Arrived = -10, ChaseSince = -10;
        struct Spring
        {
            double position, velocity;
            public double Lag(double goal, double dt, double rate, double decay, double limit)
            {
                if (dt <= 0 || dt > .18)
                {
                    position = goal;
                    velocity = 0;
                    return 0;
                }
                double delta = position - goal;
                double fade = Math.Exp(-decay * dt);
                double c = Math.Cos(rate * dt), s = Math.Sin(rate * dt) / rate;
                position = goal + fade * (delta * c + (velocity + decay * delta) * s);
                velocity = fade * (velocity * c - (decay * velocity + (rate * rate + decay * decay) * delta) * s);
                return Math.Max(-limit, Math.Min(limit, position - goal));
            }
        }
        Spring lean, weight, tail;
        double previousTime = -1;

        public void Draw(DrawingContext context, Mood mode, double t, double age, double left, double x, double y)
        {
            d = context;
            Moment life = Act(mode, age, Attention);
            double dt = t - previousTime;
            previousTime = t;
            bool edgeNap = mode == Mood.Sleep && EdgeSleep != 0;
            bool waking = mode == Mood.Wave && EdgeWake > 0;
            int wall = edgeNap ? EdgeSleep : waking ? WakeSide : 0;
            double depth = edgeNap ? Clamp(age / 1.65) : waking ? EdgeWake * (1 - Ease(age / .64)) : 0;
            double rest = Ease(depth);
            double inhale = Sin(t * 1.77 + .21 * Sin(t * .72));
            double perk = waking ? Pulse(age, .68, .32) : 0;
            if (wall != 0)
            {
                life.dx = -wall * (9 * rest + 4 * perk);
                life.tilt = wall * (4 * rest - 5 * perk);
                life.fy = 2 * rest - 8 * perk;
                life.shut = Math.Max(Ease(depth / .55), waking ? Pulse(age, .89, .1) : 0);
                life.squash = .042 * rest - .075 * perk;
            }
            double f = Ease(age / .2) * Ease(left / .22);
            double run = mode == Mood.Idle ? Run : 0;
            double stride = Sin(Stride), bound = run * Math.Abs(stride);
            double ready = mode == Mood.Idle ? Pulse(t - ChaseSince, .15, .15) : 0;
            double caught = mode == Mood.Idle ? Beat(t - Arrived, .03, .93, .23) * (1 - run) : 0;
            double brake = mode == Mood.Idle ? Pulse(t - Arrived, .085, .085) : 0;
            double flip = mode == Mood.Idle ? TailFlip : 0;
            bool soothing = mode == Mood.Forgive || mode == Mood.Calm;
            double relief = soothing ? Ease((age - .24) / .34) * Ease(left / .22) : 0;
            double rub = mode == Mood.Nuzzle ? f : 0, groom = mode == Mood.Groom ? f : 0;
            int pulled = mode == Mood.LiftLeft ? -1 : mode == Mood.LiftRight ? 1 : 0;
            bool gripped = pulled != 0 || mode == Mood.LiftTail;
            double grip = gripped ? Ease(age / .17) * Ease((left - .22) / .26) : 0;
            double hanging = mode == Mood.LiftTail ? grip : 0;
            double pin = Math.Abs(pulled) * grip;
            double settle = gripped ? Pulse(left, .17, .12) - .35 * Pulse(left, .05, .05) : 0;
            double phase = age % 2.75;
            double effort = grip * (Pulse(phase, .44, .32) + .84 * Pulse(phase, 1.16, .36) + .55 * Pulse(phase, 1.69, .17));
            double wriggle = grip * .38 * Sin(age * 5.4) + effort * Sin(age * 17 + .6 * Sin(age * 7));
            double sway = gripped ? x * grip : 0, bob = gripped ? y * grip : 0;
            if (gripped) x = y = 0;
            int leap = mode == Mood.PounceLeft ? -1 : mode == Mood.PounceRight ? 1 : 0;
            int winkSide = mode == Mood.WinkLeft ? -1 : mode == Mood.WinkRight ? 1 : 0;
            double reachUp = mode == Mood.Reach ? f : 0;
            double duck = mode == Mood.Duck ? Ease(age / .09) * Ease(left / .34) : 0;
            double carry = mode == Mood.Carry ? f : 0;
            double cozy = carry * Ease((age - 1.4) / .65) * (1 - Math.Max(Math.Abs(x), Math.Abs(y)));
            double gift = mode == Mood.Gift ? Ease(age / .42) * Ease(left / .38) : 0;
            double welcome = mode == Mood.Welcome ? f : 0;
            double sleep = wall != 0 ? rest : mode == Mood.Sleep ? f : life.nap;
            double work = mode == Mood.Work ? f : 0;
            double love = mode == Mood.Love ? f : relief;
            double wave = mode == Mood.Wave ? f * (waking ? Ease((age - .56) / .42) : 1) : 0;
            double sulk = mode == Mood.Sulk ? f : mode == Mood.Forgive ? 1 - Ease(age / .38) : 0;
            double hug = mode == Mood.Petting ? f : 0;
            bool feed = mode == Mood.Feed;
            double chew = feed ? Ease((age - .62) * 6) * Ease((1.85 - age) * 4) : 0;
            double sniff = feed ? Pulse(age, .19, .17) + .8 * Pulse(age, .42, .14) : 0;
            double gulp = feed ? Pulse(age, 1.82, .17) : 0;
            double lick = feed ? Pulse(age, 2.07, .14) : 0;
            chew += life.chew;
            lick += life.lick;
            sulk += life.back;
            double dream = sleep * (Pulse(age % 6.3, 2.16, .17) + .6 * Pulse(age % 6.3, 2.49, .13));
            if (wall != 0) dream = rest * (.64 * Pulse(age % 13.7, 4.2, .24) + .32 * Pulse(age % 13.7, 4.63, .16));
            double listen = mode == Mood.Idle ? Pulse(t % 8.7, 3.3, .14) + .55 * Pulse(t % 8.7, 3.61, .12) : 0;
            bool eating = feed && age > .42 && age < 1.8;
            int ear = mode == Mood.LeftEar ? -1 : mode == Mood.RightEar ? 1 : 0;
            double chin = mode == Mood.Chin ? f : 0;
            double landing = mode == Mood.Land || mode == Mood.Bounce ? Pulse(age, .1, .1) + .48 * Pulse(age, .56, .11) :
                leap != 0 ? Pulse(age, .72, .12) : mode == Mood.Jump ? Pulse(age, .81, .11) : 0;
            double nestle = (rub + chin + hug) * (.5 + .5 * Sin(age * 6.1 + .55 * Sin(age * 3)));
            double wag = mode == Mood.TailWag ? f : 0;

            // 新增动作权重
            bool isStore = mode == Mood.StoreNut;
            double storeCheeks = isStore ? Ease(age / .22) * (1 - Ease((age - 1.95) / .28)) : 0;
            double storeGulp = isStore && age > 1.95 ? Ease((age - 1.95) / .18) * (1 - Ease((age - 2.13) / .22)) : 0;
            double fluff = mode == Mood.FluffTail ? f * (1 + .18 * Sin(age * 16)) : 0;
            bool isDig = mode == Mood.Dig;
            double digPhase = isDig ? Ease(age / .15) * (1 - Ease((age - 1.55) / .18)) : 0;
            double digShow = isDig && age > 1.55 ? Ease((age - 1.55) / .22) * Ease(left / .25) : 0;
            bool isSneeze = mode == Mood.Sneeze;
            double sneezeBuild = isSneeze && age < .85 ? Ease(age / .75) : 0;
            double sneezeBlast = isSneeze && age >= .85 ? Math.Exp(-(age - .85) * 6.5) : 0;
            double blush = mode == Mood.Blush ? f : 0;
            bool isYawn = mode == Mood.Yawn;
            double yawn = isYawn ? Ease((age - .2) / .45) * (1 - Ease((age - 1.45) / .45)) : 0;
            double puff = mode == Mood.Puff ? f : mode == Mood.Calm ? 1 - Ease(age / .38) : 0;
            double dizzy = mode == Mood.Dizzy ? f : 0;
            double melt = mode == Mood.Melt ? Ease(age / .65) * Ease(left / .45) : 0;
            bool isCelebrate = mode == Mood.Celebrate;
            double celebrate = isCelebrate ? f : 0;
            bool isStretch = mode == Mood.Stretch;
            double stretch = isStretch ? Ease((age - .42) / .45) * (1 - Ease((age - 1.85) / .42)) : 0;
            double stretchDip = isStretch && age < .45 ? Sin(Math.PI * Clamp(age / .45)) : 0;
            bool isBall = mode == Mood.Ball;
            double ball = isBall ? Ease(age / .28) * (1 - Ease((age - 1.45) / .28)) : 0;

            // 12 个奇幻与才艺新动作权重
            double dance = mode == Mood.Dance ? f : 0;
            double sing = mode == Mood.Sing ? f : 0;
            bool isMagic = mode == Mood.Magic;
            double magicCast = isMagic && age < 1.0 ? Ease(age / .35) : 0;
            double magicBurst = isMagic && age >= 1.0 ? Ease((age - 1.0) / .22) * Ease(left / .3) : 0;
            bool isNinja = mode == Mood.Ninja;
            double ninjaHide = isNinja ? (Ease((age - .28) / .14) * (1 - Ease((age - .72) / .18))
                + Ease((age - 1.48) / .14) * (1 - Ease((age - 1.82) / .16))) : 0;
            bool ninjaPeek = isNinja && age > .65 && age < 1.62;
            bool isFloat = mode == Mood.Float;
            double flt = isFloat ? Ease(age / .42) * Ease(left / .45) : 0;
            bool isSpin = mode == Mood.Spin;
            double spinProg = isSpin ? Clamp((age - .24) / 1.05) : 0;
            bool isPeekaboo = mode == Mood.Peekaboo;
            double peekHide = isPeekaboo && age < 1.05 ? Ease(age / .22) * (1 - Ease((age - .92) / .13)) : 0;
            double peekPop = isPeekaboo && age >= 1.05 ? Ease((age - 1.05) / .18) * Ease(left / .25) : 0;
            bool isShock = mode == Mood.Shock;
            double shock = isShock ? f : 0;
            double tea = mode == Mood.Tea ? f : 0;
            double reading = mode == Mood.Reading ? f : 0;
            double crown = mode == Mood.Crown ? f : 0;
            bool isFirework = mode == Mood.Firework;
            double firework = isFirework ? f : 0;

            double twitch = ear == 0 ? 0 : f * Math.Pow(Sin(Clamp(age / .84) * 2 * Math.PI), 2);
            double droop = isSneeze ? (sneezeBuild * 14 + sneezeBlast * 10) : (melt * 7 + yawn * 5 + peekHide * 22);
            droop += duck * 22 + carry * 9 + cozy * 6;
            droop += 10 * ready + 8 * brake + run * (7 + 4 * Sin(Stride * 2 - .4));
            droop += landing * 17 + nestle * 10 + gulp * 9 + Math.Max(0, settle) * 15 + carry * Math.Abs(y) * 8;
            double flicker = listen * 12 + dream * 14 + sniff * 7 + groom * 9 * Pulse(age, .65, .24);
            int flickSide = listen > 0 ? ((int)(t / 8.7) % 2 == 0 ? -1 : 1) : dream > 0 ? -1 : 1;
            if (life.fold != 0) { flicker = Math.Abs(life.fold); flickSide = Math.Sign(life.fold); }
            if (mode == Mood.Ignored) droop += 17 * Beat(age, .12, 1.94, .47);
            double tilt = ear * f * (4 + 3 * Sin(age * 10)) + chin * 4 * Sin(age * 9) - wag * 4;
            tilt += blush * 7 * Sin(age * 3.8) + digPhase * 8 * Sin(age * 24) + dizzy * 11 * Sin(age * 7);
            tilt += puff * 3.5 * Sin(age * 16) + sneezeBuild * -6 + sneezeBlast * 12;
            tilt += storeCheeks * 5 * Sin(age * 4.5);
            double drift = pulled == 0 ? 0 : Math.Max(-14, Math.Min(14, pulled * (5 * pin + 9 * wriggle) - 12 * sway));
            tilt += -drift * .62 - pulled * pin * 1.6 + rub * x * 7 + groom * 7;
            tilt += winkSide * f * 8 + carry * (x * 9 - 4 * Sin(age * 5)) + cozy * 6 + gift * 6 + welcome * 7 * Sin(age * 8);
            tilt += sniff * 5 + chew * 3.4 * Sin(age * 14) - lick * 4 + dream * 2 + chin * 3 * Sin(age * 4);
            tilt += dance * 13 * Sin(age * 4.75) + sing * 7 * Sin(age * 3.5) + flt * 8 * Sin(age * 2.4);
            tilt += tea * 4 * Sin(age * 3.2) + reading * 3 * Sin(age * 2.2) + crown * -4 + (ninjaPeek ? -9 : 0);

            double blink = Math.Max(0, 1 - Math.Abs((t + .8) % 4.1 - 2.05) / .125);
            if (mode == Mood.Idle) blink = Math.Max(blink, Pulse(t % 8.2, 1.53, .1));
            double jump = 0, squash = 0, shiftX = 0, shiftY = 0;
            if (leap != 0)
            {
                double arc = Sin(Math.PI * Clamp((age - .15) / .48));
                double reach = Ease((age - .15) / .32) * (1 - Ease((age - .62) / .3));
                shiftX = leap * reach * (leap < 0 ? 15 : 32);
                jump = .64 * arc;
                tilt += leap * reach * 6;
                squash = .15 * Sin(Math.PI * Clamp(age / .15)) + .1 * Sin(Math.PI * Clamp((age - .63) / .21));
            }
            shiftX += drift - carry * x * 11;
            shiftY += pin * (19 + 2.8 * Sin(age * 5)) - Math.Abs(pulled) * (9 * effort + 7 * bob) - rub * (4 + 4 * Sin(age * 9));
            shiftY += sniff * 3 - gulp * 5 - nestle * 3 - carry * y * 6;
            squash += .11 * settle + sniff * .04 - gulp * .06 + dream * .045 + .035 * nestle;
            squash += rub * .055;
            squash += .23 * duck - .09 * reachUp + carry * (.04 * y - .045) + gift * .055;
            shiftY += carry * (6 + 4 * Sin(age * 5)) - 4 * reachUp;
            if (mode == Mood.Land || mode == Mood.Bounce)
            {
                double strength = mode == Mood.Bounce ? 1 : .45;
                squash += strength * (.18 * Sin(Math.PI * Clamp(age / .19)) + .07 * Sin(Math.PI * Clamp((age - .48) / .22)));
                jump += strength * .52 * Sin(Math.PI * Clamp((age - .19) / .29));
            }
            if (mode == Mood.Welcome) jump += .42 * welcome * Math.Abs(Sin(Math.PI * Clamp(age / 1.14) * 2));
            if (mode == Mood.Jump)
            {
                double k = Clamp((age - .15) / .59);
                jump = 4 * k * (1 - k);
                squash = .16 * Sin(Math.PI * Clamp(age / .15)) +
                    .12 * Sin(Math.PI * Clamp((age - .74) / .21)) - .04 * jump;
            }
            if (dance > 0)
            {
                jump += dance * .26 * Math.Abs(Sin(age * 9.5));
                squash += dance * .08 * Sin(age * 19);
            }
            if (isMagic)
            {
                if (age < 1.0) { squash += magicCast * .08; shiftX += magicCast * 1.8 * Sin(age * 38); }
                else if (age < 1.55) { double k = Clamp((age - 1.0) / .55); jump += .45 * 4 * k * (1 - k); }
            }
            if (isNinja)
            {
                if (age < .28) squash += Ease(age / .28) * .16;
                if (ninjaPeek) shiftX += 26;
            }
            if (flt > 0)
            {
                shiftY -= flt * 16 + flt * 3.5 * Sin(age * 3.8);
                shiftX += flt * 8 * Sin(age * 2.4);
            }
            if (isSpin)
            {
                if (age < .24) squash += .20 * Sin(Math.PI * Clamp(age / .24));
                else if (age < 1.29) jump += .62 * 4 * spinProg * (1 - spinProg);
                else if (age < 1.55) squash += .14 * Sin(Math.PI * Clamp((age - 1.29) / .26));
            }
            if (isPeekaboo)
            {
                squash += peekHide * .18;
                if (age >= 1.05 && age < 1.5) { double k = Clamp((age - 1.05) / .45); jump += .48 * 4 * k * (1 - k); }
            }
            if (isShock)
            {
                if (age < .42) { double k = Clamp(age / .42); jump += .55 * 4 * k * (1 - k); }
                shiftX += shock * 2.8 * Sin(age * 52);
                squash -= shock * .08;
            }
            if (isCelebrate)
            {
                double cyc = (age % .65) / .65;
                if (age < 1.35) jump += .78 * 4 * cyc * (1 - cyc);
                squash += .08 * Sin(age * 12);
            }
            if (isDig && age > 1.55 && age < 2.05)
            {
                double k = Clamp((age - 1.55) / .45);
                jump += .35 * 4 * k * (1 - k);
            }
            if (isBall && age > 1.45 && age < 1.95)
            {
                double k = Clamp((age - 1.45) / .45);
                jump += .42 * 4 * k * (1 - k);
            }
            if (isSneeze)
            {
                squash += sneezeBuild * .09 - sneezeBlast * .11;
                shiftY += sneezeBuild * 4 - sneezeBlast * 12;
                shiftX += sneezeBuild * (Sin(age * 42) * 2.4) + sneezeBlast * -10;
            }
            if (digPhase > 0)
            {
                squash += digPhase * .09;
                shiftY += digPhase * 8 + digPhase * Math.Abs(Sin(age * 24)) * 3;
            }
            if (isStore)
            {
                squash -= storeGulp * .08;
                squash += storeCheeks * .03 * Sin(age * 12);
            }
            if (fluff > 0)
            {
                double k = Clamp(age / .32);
                squash += (age < .32 ? -.09 * Sin(k * Math.PI) : .03 * Sin(age * 22)) * f;
            }
            squash += hug * (.045 + .03 * Sin(age * 9)) + .036 * chew * Sin(age * 21);
            squash += .035 * wag * Sin(age * 13) - chin * (.048 + .025 * Sin(age * 16));
            squash += puff * (.05 + .025 * Sin(age * 14)) + yawn * -.09 + melt * .34;
            squash += stretchDip * .12 - stretch * .18;
            shiftY += melt * 5;
            tilt -= melt * 8;
            double tuck = isSpin ? Sin(spinProg * Math.PI) : 0;
            shiftX += 12 * tuck;
            shiftY -= 10 * tuck;
            shiftX += life.dx;
            shiftY += life.dy;
            shiftY -= bound * 16 + 4 * caught;
            tilt += run * (RunTurn * 8 + 3.8 * stride) + caught * 5 * Sin((t - Arrived) * 8);
            squash += .13 * ready + .104 * brake + run * .092 - bound * .146;
            double quiet = mode == Mood.Idle ? f * (1 - run) * (1 - caught) : 0;
            double listenAt = t % 17.3, scentAt = t % 23.9;
            double side = t % 34.6 < 17.3 ? -1 : 1;
            double listening = quiet * Beat(listenAt, 2.8, 4.7, .46);
            double noticeEar = quiet * (Pulse(listenAt, 2.73, .16) + .65 * Pulse(listenAt, 3.02, .13));
            double checkBack = quiet * Beat(listenAt, 4.78, 5.41, .21);
            double scent = quiet * Beat(scentAt, 10.3, 12.35, .52);
            double snuffle = quiet * (Pulse(scentAt, 10.92, .16) + .84 * Pulse(scentAt, 11.24, .14) + .63 * Pulse(scentAt, 11.78, .22));
            double sleepyFlick = sleep * (Pulse(age % 16.7, 7.4, .19) + .52 * Pulse(age % 16.7, 7.79, .14));
            double leanIn = (hug + chin + rub) * (Pulse(age, .39, .33) - .64 * Pulse(age, 1.06, .45));
            double taste = feed ? f * (Pulse(age, .35, .17) + .67 * Pulse(age, .57, .13)) : 0;
            double swallow = feed ? f * Pulse(age, 1.93, .2) : 0;
            double earAfter = ear * f * (Pulse(age, .52, .18) - .54 * Pulse(age, .84, .19));
            double balance = run * Sin(Stride - .83);
            double peep = quiet * (Pulse(listenAt, 4.53, .13) + Pulse(scentAt, 12.16, .12));
            tilt += side * (5.7 * listening - 3.2 * checkBack) + 4 * leanIn - 3 * earAfter - 2 * balance;
            shiftY += -3 * listening - 4 * scent + 2.6 * snuffle + 3 * swallow - 2 * leanIn;
            double tipL = (side < 0 ? 6 : 1) * noticeEar + 4 * sleepyFlick + 3 * leanIn + 2 * balance;
            double tipR = (side > 0 ? 6 : 1) * noticeEar - 2 * sleepyFlick - 3 * leanIn - 2 * balance;
            double tailBeat = -10 * listening + 5 * checkBack - 9 * scent + 4 * snuffle - 6 * sleepyFlick + 8 * leanIn - 7 * swallow + 8 * earAfter;
            double glanceSide = side * (7 * listening - 4 * checkBack) + 4 * leanIn + 3 * earAfter + 2.4 * chew * Sin(age * 11);
            double nod = -4 * listening - 6 * scent + 4 * snuffle + 4 * taste - 4 * swallow + 1.8 * balance;
            blink = Math.Max(blink, Math.Max(brake, peep));
            tilt += life.tilt;
            squash += life.squash;
            blink = Math.Max(blink, Clamp(life.shut));

            double breath = Sin(t * 2.6 + .23 * Sin(t * .71)) * .016 * (1 - sleep)
                + sleep * (.035 * inhale + .006 * Sin(t * 3.54 - .8)) + melt * .028 * Sin(t * 1.9);
            shiftY += Math.Max(-10, Math.Min(6, squash * 41)) - breath * 56 + sleep * 6;
            shiftX += 4 * Sin(sulk * Math.PI);
            double rock = wave * Sin(10 * age) + hug * Sin(age * 5) * (5.0 / 6.0) + celebrate * Sin(age * 9) * .6;
            double angle = x * 3.8 - love * 8 + rock * 6 + tilt;
            double turnLag = lean.Lag(angle + shiftX * .24 + life.fx * .18, dt, 15, 12, 12);
            double downLag = weight.Lag(shiftY * .5 + squash * 48 - jump * 19, dt, 20, 11, 13);
            double free = 1 - Math.Max(grip, sleep);
            angle += .26 * turnLag * free;
            double twitchL = Pulse(t % 11.7, 7.63, .14), twitchR = Pulse(t % 11.7, 7.81, .18);
            double soft = (1 - grip) * (1 - .8 * sleep);
            double bendL = (.52 * downLag + .42 * turnLag + 3.8 * twitchL) * soft + 7 * rest + 4 * perk;
            double bendR = (.46 * downLag - .46 * turnLag + 3.3 * twitchR) * soft + 7 * rest + 2 * perk;
            bendL += tipL;
            bendR += tipR;
            if (wall != 0)
            {
                bendL += 1.5 * rest * inhale;
                bendR -= 1.2 * rest * inhale;
            }
            double tailAngle = 2 + (sulk > .5 ? 9 : 5) * Sin(t * (sulk > .5 ? 8 : 2.3))
                - jump * 9 + sleep * 7 + stretch * -20 - fluff * 14 + celebrate * 10 * Sin(age * 14)
                + dance * 18 * Sin(age * 9.5) + crown * (-12 + 8 * Sin(age * 6)) - shock * 16;
            tailAngle = tailAngle * (1 - wag) + wag * (-2 + 14 * Sin(age * 14));
            tailAngle += groom * (-12 + 9 * Sin(age * 6)) - hanging * 7 - (leap > 0 ? shiftX * .72 : 0);
            tailAngle += carry * (x * 10 - 8) + reachUp * (-14 + 5 * Sin(age * 7)) + welcome * 12 * Sin(age * 15) - gift * 12;
            tailAngle += pin * (-10 + 9 * Sin(age * 6 - 1.1) - 12 * wriggle) - Math.Abs(pulled) * 7 * sway;
            tailAngle += -dream * 13 - landing * 11 + nestle * 7 + chew * 6 * Sin(age * 7) - sniff * 9;
            tailAngle += tailBeat;
            double tailLag = tail.Lag(tailAngle + angle * .57 + shiftX * .35 - jump * 9, dt, 12, 9, 17);
            tailAngle += (.37 * tailLag - .28 * downLag) * free;
            tailAngle -= rest * (12 + 2 * inhale);
            tailAngle -= 17 * melt + 35 * tuck;
            tailAngle += run * (13 * Sin(Stride * 2 - 1.1) - 10) + caught * 10 * Sin((t - Arrived) * 17) - 19 * ready;
            tailAngle -= 66 * Sin(flip * Math.PI);
            double tailSize = 1 - .21 * flip;
            double tailWidth = flip > .5 ? -tailSize : tailSize;
            if (tailAngle > 0) tailAngle = Math.Min(tailAngle, Math.Max(0, 16 - .85 * shiftX - 35 * Math.Max(0, squash)));
            if (pin > 0) tailAngle = Math.Min(tailAngle, 10 - Math.Max(0, drift) * .6);
            if (hanging > 0) tailAngle = tailAngle * (1 - hanging) + hanging * 2;
            if (mode >= Mood.Listen)
                tailAngle = Math.Min(11 - Math.Max(0, shiftX) * .69 - 18 * life.belly - 25 * Math.Max(0, squash), tailAngle + life.tail);
            double swing = hanging * (171 + 10 * Sin(age * 6) + 14 * wriggle + 21 * sway), size = 1 - .23 * hanging;
            double hangX = hanging * (24 + 12 * wriggle - 15 * sway), hangY = hanging * (27 - 7 * effort - 6 * bob);
            if (dizzy > 0) shiftX += dizzy * 9 * Sin(age * 6.5);

            double bodyScale = isBall ? Math.Max(0, 1 - ball)
                : (isNinja ? Math.Max(0, 1 - ninjaHide)
                : 1 - .22 * tuck);
            double spinAngle = isSpin && age >= .24 && age <= 1.29 ? Ease(spinProg) * 720 : 0;

            if (bodyScale > .02)
            {
                Matrix whole = Matrix.Identity;
                whole.ScaleAt(bodyScale, bodyScale, 108, 202);
                whole.Translate(-8 + shiftX, -39 * jump + shiftY);
                bodyInverse = Matrix.Identity;
                bodyInverse.RotateAt(angle, 108, 164);
                if (hanging > 0)
                {
                    bodyInverse.ScaleAt(size, size, 108, 130);
                    bodyInverse.RotateAt(swing, 108, 130);
                    bodyInverse.Translate(hangX, hangY);
                }
                if (spinAngle != 0) bodyInverse.RotateAt(spinAngle, 108, 152);
                bodyInverse.Append(whole);
                if (bodyInverse.HasInverse) bodyInverse.Invert();
                tailInverse = Matrix.Identity;
                tailInverse.RotateAt(tailAngle, 158 - wag * 17, 187 + wag * 7);
                if (flip > 0) tailInverse.ScaleAt(tailWidth, tailSize, 117, 187);
                if (spinAngle != 0) tailInverse.RotateAt(spinAngle, 108, 152);
                tailInverse.Append(whole);
                if (tailInverse.HasInverse) tailInverse.Invert();
            }

            Move(-8, 0);
            // 小松鼠主体（滚成真栗子 / 忍术消失时暂时缩小）
            if (bodyScale > .02)
            {
                Move(shiftX, -39 * jump + shiftY);
                Scale(bodyScale, bodyScale, 108, 202);
                if (spinAngle != 0) Turn(spinAngle, 108, 152);
                if (flip > 0) Scale(tailWidth, tailSize, 117, 187);
                DrawTail(tailAngle, wag, Math.Max(fluff, shock * .7));
                if (flip > 0) Pop();
                if (run > .02)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        double reach = i * Sin(Stride + .62);
                        double foot = i * Math.Cos(Stride);
                        Move(108 + i * 28 + 16 * reach, 196 + run * (5 + 6 * foot));
                        Turn(19 * reach, 0, 0);
                        Oval(0, 0, 13 * run, 8 * run, Orange);
                        Pop(2);
                    }
                }
                if (hanging > 0)
                {
                    Move(hangX, hangY);
                    Turn(swing, 108, 130);
                    Scale(size, size, 108, 130);
                }
                Turn(angle, 108, 164);
                if (pin > 0)
                {
                    Point tip = bodyInverse.Transform(new Point(pulled < 0 ? 45 : 154, 58));
                    outline = PinnedEar(pulled, tip, 3 * pin + 6 * effort);
                }
                else outline = flicker > 0 ? EarOutline(flickSide, flicker, 0, bendL, bendR)
                    : EarOutline(ear, 19 * twitch, droop, bendL, bendR);
                d.DrawGeometry(Paint(Orange), null, outline);
                d.PushClip(outline);
                if (sulk < .5)
                {
                    double faceX = x * 11 + work * Sin(t * 4) * 5 + wag * 13 + ear * f * 4
                        + (isStore && storeCheeks > .2 ? 12 * Sin(age * 3.4) : 0)
                        + (blush > 0 ? 7 : 0) + reading * 6 * Sin(age * 2.2) + dance * 5 * Sin(age * 4.75);
                    double faceY = y * 7 - chin * 13 - digShow * 10 - yawn * 5 - stretch * 8
                        + digPhase * 12 + (blush > 0 ? -5 : 0) - sing * 6 + reading * 7 - firework * 9 - crown * 5;
                    faceX += winkSide * f * 5;
                    faceY -= reachUp * 15 + gift * 9;
                    faceX += pulled * (9 * pin - 6 * effort) - sway * 6 + sniff * 11 + chew * 3 * Sin(age * 14);
                    faceY += -pin * 10 + 6 * effort - bob * 4 + 5 * sniff - 7 * gulp - nestle * 4 + dream * 3;
                    faceX += life.fx;
                    faceY += life.fy;
                    faceX += 6 * run * RunTurn + glanceSide;
                    faceY += 6 * ready - 4 * bound + nod;
                    faceX -= .3 * turnLag * free;
                    faceY += .2 * downLag * free;
                    if (mode == Mood.Idle)
                    {
                        faceX += (1 - Math.Abs(x)) * (3.8 * Beat(t % 12.7, 3.1, 4.05, .14) - 3 * Beat(t % 12.7, 9.11, 9.84, .16));
                        faceY -= 2.1 * Beat(t % 12.7, 3.22, 4.14, .17);
                    }
                    bool smile = welcome > .2 || gift > .5 || rub > .24 || groom > .24 || love > .3 || jump > .25 || wave > .25 || hug > .25 || chew > .1
                        || (feed && age > 1.7 && f > .25) || chin > .24 || (wag > .25 && age > .63)
                        || digShow > .2 || celebrate > .2 || stretch > .25 || (isStore && age > 2.15)
                        || dance > .2 || sing > .2 || magicBurst > .2 || peekPop > .2 || tea > .2 || crown > .2
                        || (isSpin && age > 1.25) || flt > .2;
                    bool squeezeEyes = duck > .38 || (isSneeze && age < 1.15) || yawn > .25 || (isStretch && stretch > .35)
                        || (isMagic && age < 1.0) || peekHide > .3;
                    bool surprised = reachUp > .45 || (carry > .4 && age < .65) || (isSneeze && age >= 1.15 && age < 1.38) || (fluff > .3 && age < .6) || hanging > .2;
                    bool starEye = magicBurst > .2 || firework > .2;
                    smile |= caught > .28;
                    squeezeEyes |= effort > .69 || landing > .75 || gulp > .64;
                    surprised |= pin > .15 && age < .3;
                    if (mode >= Mood.Listen)
                    {
                        smile = life.smile > .32;
                        surprised = life.big > .32;
                        squeezeEyes = life.squeeze > .42;
                        if (Math.Abs(life.wink) > .35) winkSide = Math.Sign(life.wink);
                    }
                    double extraBlush = Math.Max(blush, Math.Max(dance * .45, Math.Max(sing * .5, tea * .55)));
                    extraBlush = Math.Max(extraBlush, Math.Max(rub * .74, Math.Max(groom * .62, relief * .85)));
                    extraBlush = Math.Max(extraBlush, Math.Max(Math.Abs(winkSide) * f * .72, Math.Max(cozy * .55, gift * .86)));
                    DrawFace(faceX, faceY, blink, smile && !starEye, sleep > .4 || cozy > .6, eating, work, t, age,
                        (mode >= Mood.Listen ? winkSide : f > .32 && age < .83 ? ear + winkSide : 0) + (ninjaPeek ? 1 : 0),
                        Math.Max(storeCheeks, puff * .68), Math.Max(extraBlush, life.shy), puff, yawn, squeezeEyes,
                        dizzy > .25, surprised, puff > .25, melt > .35, shock > .2, starEye, sing > .2, reading > .2, (pin > .2 && age >= .3) || life.pout > .32, chew, lick);
                }
                else
                {
                    Path("M86 65 L92 91 Q96 99 101 90 L110 74 L119 90 Q124 98 128 91 L134 65Z", Milk);
                }
                // 忍者护额带
                if (isNinja && ninjaPeek)
                {
                    Path("M40 105 Q108 118 176 105 L178 116 Q108 129 38 116Z", ExtraHeart);
                    d.DrawRoundedRectangle(Paint("#D8DCE3"), Edge(1.6, Line), new Rect(93, 107, 30, 11), 3, 3);
                }
                Pop();
                if (twitch > .1)
                {
                    Move(ear > 0 ? 215 : 0, 19 * twitch * .35);
                    Scale(-ear, 1, 0, 0);
                    Path("M24 68L33 72M33 51L40 60", null, 4, Orange);
                    Pop(2);
                }
                if (chin > .2)
                {
                    Move(4 + 6 * Sin(age * 18), 0);
                    Path("M86 211L82 218M104 213V222M122 211L126 218", null, 4, Orange);
                    Pop();
                }
                if (hanging > 0) Pop(3);
                if (spinAngle != 0) Pop();
                Pop(3);
            }

            if (mode >= Mood.Listen) DrawDetails(mode, life, age);
            if (caught > .01)
            {
                Move(176 + 4 * Sin((t - Arrived) * 6), 74 - (t - Arrived) * 43);
                Scale(.64 * caught, .64 * caught, 0, 0);
                Turn(14, 0, 0);
                DrawHeart(ExtraHeart);
                Pop(3);
            }
            if (gift > 0)
            {
                Move(107, 204 - gift * (17 + 3 * Sin(age * 5)));
                Scale(gift * 1.12, gift * 1.12, 0, 0);
                Turn(-10 + 7 * Sin(age * 4), 0, 0);
                DrawNut();
                Pop(3);
            }
            if (gift + welcome > 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    double k = Clamp((age - .19 * i) / 1.05);
                    double b = (gift + welcome) * Sin(k * Math.PI) * (i == 1 ? .78 : .5);
                    if (b <= .001) continue;
                    Move(108 + (i - 1) * (35 + k * 30), 72 - k * 55 + (i == 1 ? -5 : 0));
                    Scale(b, b, 0, 0);
                    Turn((i - 1) * 19, 0, 0);
                    DrawHeart(i == 1 ? ExtraHeart : Orange);
                    Pop(3);
                }
            }
            // 滚成真栗子
            if (isBall && ball > .02)
            {
                double rk = Clamp((age - .22) / 1.25);
                double rollX = 112 + 34 * Sin(rk * Math.PI * 2);
                double rollY = 166 - Math.Abs(Sin(rk * Math.PI * 2)) * 8;
                double rollScale = ball * 2.35;
                Move(rollX, rollY);
                Turn(rk * 720, 0, 0);
                Scale(rollScale, rollScale, 0, 0);
                DrawNut();
                Pop(3);
            }

            // 挠下巴小爱心
            if (chin > 0)
            {
                Move(189, 74 - age * 17);
                Scale(chin * .76, chin * .76, 0, 0);
                Turn(14, 0, 0);
                DrawHeart(Orange);
                Pop(3);
            }
            // 开心 / 抚摸 主爱心
            if (love + hug > 0)
            {
                double hs = love + hug;
                Move(181 + 6 * Sin(5 * age), 67 - (love > 0 ? age * 24 : Sin(age * 5) * 5));
                Scale(hs, hs, 0, 0);
                Turn(14, 0, 0);
                DrawHeart(Orange);
                Pop(3);
            }
            // 抚摸 额外小爱心
            if (hug > 0)
            {
                Move(31, 63 + Sin(age * 6) * 5);
                Scale(hug * .73, hug * .73, 0, 0);
                Turn(-16, 0, 0);
                DrawHeart(ExtraHeart);
                Pop(3);
            }
            // 害羞头顶飘两颗迷你粉心
            if (blush > 0)
            {
                Alpha(blush);
                Move(176 + 4 * Sin(age * 4), 76 - age * 8);
                Scale(blush * .45, blush * .45, 0, 0);
                Turn(16, 0, 0);
                DrawHeart(BlushPink);
                Pop(4);
            }
            // 睡觉 Zzz
            if (wall == 0 && sleep > 0 && sleep * Sin((t * .55 % 1) * Math.PI) > .01)
            {
                double z = (t * .55) % 1;
                double a = sleep * Sin(z * Math.PI);
                Move(179 + z * 24, 115 - z * 49);
                Scale(a, a, 0, 0);
                Path("M-8 -8 H8 L-8 8 H8", null, 5, Orange);
                Pop(2);
            }
            // 生气十字筋
            if (sulk > .5 && mode != Mood.Ignored)
            {
                Move(185, 62 + 3 * Sin(age * 11));
                Path("M-11 -3 Q-3 -3 -3 -11 M3 -11 Q3 -3 11 -3 M11 3 Q3 3 3 11 M-3 11 Q-3 3 -11 3", null, 4.6, Orange);
                Pop();
            }
            // 气鼓鼓蒸汽波浪
            if (puff > .1)
            {
                double sp = (age * 1.4) % 1;
                Alpha(puff * Math.Sin(sp * Math.PI));
                Move(52 - sp * 10, 74 - sp * 30);
                Path("M0 10 C-6 4 6 -2 0 -10", null, 4, SteamStroke);
                Pop(2);
                double sp2 = ((age + .45) * 1.4) % 1;
                Alpha(puff * Math.Sin(sp2 * Math.PI));
                Move(166 + sp2 * 10, 72 - sp2 * 30);
                Path("M0 10 C6 4 -6 -2 0 -10", null, 4, SteamStroke);
                Pop(2);
            }
            // 打喷嚏小白气
            if (isSneeze && age >= .84 && age < 1.5)
            {
                double k = Clamp((age - .84) / .65);
                Alpha(1 - k);
                Oval(128 + k * 42, 160 - k * 14, 6 + k * 14, 5 + k * 10, Milk, 1.5, SteamStroke);
                Oval(146 + k * 54, 152 - k * 24, 4 + k * 9, 4 + k * 7, Milk, 1.2, SteamStroke);
                Pop();
            }
            // 打哈欠小泪珠
            if (isYawn && age > 1.25 && age < 2.2)
            {
                double tk = Clamp((age - 1.25) / .95);
                Alpha(Sin(tk * Math.PI));
                Move(148, 152 + tk * 10);
                Path("M0 -6 C-4 0 -4 6 0 6 C4 6 4 0 0 -6Z", TearBlue);
                Pop(2);
            }
            // 晕乎乎绕圈星星
            if (dizzy > 0)
            {
                Alpha(dizzy);
                for (int i = 0; i < 3; i++)
                {
                    double ang = age * 4.5 + i * (2 * Math.PI / 3);
                    Move(108 + Math.Cos(ang) * 52, 52 + Math.Sin(ang) * 14);
                    DrawStar(.85 + .18 * Math.Sin(ang), i == 1 ? Orange : "#FFC857");
                    Pop();
                }
                Pop();
            }
            // 刨地土粒与举起栗子
            if (isDig && digPhase > .1)
            {
                double cycle = (age * 4.5) % 1;
                for (int i = 0; i < 4; i++)
                {
                    double p = (cycle + i * .25) % 1;
                    double dir = i % 2 == 0 ? -1 : 1;
                    Alpha((1 - p) * digPhase);
                    Oval(108 + dir * (20 + p * 38), 198 - Math.Sin(p * Math.PI) * 24, 3.8, 3.2, i < 2 ? DirtLight : DirtDark);
                    Pop();
                }
            }
            if (digShow > .05)
            {
                Move(108, 42 + (1 - digShow) * 24);
                Scale(digShow * .92, digShow * .92, 0, 0);
                DrawNut();
                Pop(2);
                Alpha(digShow);
                Move(138, 28);
                DrawStar(.55 + .15 * Sin(age * 12), "#FFC857");
                Pop();
                Move(78, 34);
                DrawStar(.42 + .12 * Sin(age * 12 + 2), Orange);
                Pop(2);
            }
            // 庆祝撒花彩纸
            if (isCelebrate)
            {
                for (int i = 0; i < 10; i++)
                {
                    double delay = (i % 3) * .08;
                    double cp = Clamp((age - delay) / 1.9);
                    if (cp <= 0 || cp >= 1) continue;
                    double spread = (i - 4.5) * 20;
                    double px = 108 + spread * (.25 + cp * .88) + Sin(cp * 8 + i) * 8;
                    double py = 66 - 48 * Math.Sin(cp * Math.PI * .78) + cp * cp * 145;
                    Alpha(1 - Ease((cp - .65) / .35));
                    Move(px, py);
                    Turn(age * (i % 2 == 0 ? 220 : -200) + i * 35, 0, 0);
                    d.DrawRoundedRectangle(Paint(ConfettiColors[i % ConfettiColors.Length]), null, new Rect(-4.5, -2.5, 9, 5), 1.5, 1.5);
                    Pop(3);
                }
            }
            // 伸懒腰闪光
            if (isStretch && stretch > .2)
            {
                Alpha(stretch);
                Move(172, 60 - stretch * 10);
                DrawStar(.55 + .18 * Sin(age * 10), "#FFC857");
                Pop(2);
            }
            // 喂坚果飞行与碎屑
            if (feed && age < .85)
            {
                double k = .46 * Ease(age / .33) + .54 * Ease((age - .42) / .3);
                double s = Ease(age / .13) * (1 - Ease((age - .61) / .24));
                if (s > 0)
                {
                    Move(184 - 76 * k, 192 - 34 * k + 4 * Sin(k * Math.PI));
                    Turn((1 - k) * 28, 0, 0);
                    Scale(s, s, 0, 0);
                    DrawNut();
                    Pop(3);
                }
            }
            if (feed && age > .7 && age < 1.3)
            {
                double crumb = Clamp((age - .7) / .6);
                double s = 1 - crumb;
                double[] radii = { 3, 2, 2.5, 2 };
                for (int i = 0; i < 4; i++)
                {
                    double dx = (i % 2 == 1 ? 1 : -1) * (i < 2 ? 36 : 22);
                    double dy = i < 2 ? 11 : 32;
                    Oval(108 + crumb * dx, 158 + crumb * dy - 13 * Sin(Math.PI * crumb), radii[i] * s, radii[i] * s, Crumb);
                }
            }
            // 1. 跳舞彩色音符
            if (dance > 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    double np = (age * 1.1 + i * .33) % 1;
                    double nx = (i % 2 == 0 ? 34 : 186) + Sin(np * 6 + i) * 10;
                    double ny = 108 - np * 62;
                    Alpha(dance * Sin(np * Math.PI));
                    Move(nx, ny);
                    DrawNote(.85 + .2 * Sin(age * 8 + i), NoteColors[i % NoteColors.Length]);
                    Pop(2);
                }
            }
            // 2. 唱歌音符串
            if (sing > 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    double np = (age * .9 + i * .25) % 1;
                    double nx = 162 + np * 42 + Sin(np * 8 + i) * 7;
                    double ny = 122 - np * 84;
                    Alpha(sing * Sin(np * Math.PI));
                    Move(nx, ny);
                    DrawNote(.78 + .24 * np, NoteColors[(i + 1) % NoteColors.Length]);
                    Pop(2);
                }
            }
            // 3. 栗子魔法：光环 + 星尘 + 悬浮金栗子
            if (isMagic)
            {
                if (magicCast > 0)
                {
                    Alpha(magicCast * .85);
                    Oval(108, 54, 34 + 5 * Sin(age * 18), 9, null, 2.6, MagicPurple);
                    Pop();
                }
                if (magicBurst > 0)
                {
                    Alpha(magicBurst);
                    Oval(108, 46, 44, 11, null, 2.4, Gold);
                    for (int i = 0; i < 6; i++)
                    {
                        double ang = age * 3.8 + i * (Math.PI / 3);
                        Move(108 + Math.Cos(ang) * (44 + 8 * Sin(age * 7)), 68 + Math.Sin(ang) * 28);
                        DrawStar(.55 + .2 * Sin(age * 10 + i), i % 2 == 0 ? Gold : MagicPurple);
                        Pop();
                    }
                    Move(108, 42 + 4 * Sin(age * 6));
                    Scale(magicBurst * .95, magicBurst * .95, 0, 0);
                    DrawNut();
                    Pop(3);
                }
            }
            // 4. 忍术烟雾云
            if (isNinja)
            {
                if (age > .25 && age < .85)
                {
                    double sk = Clamp((age - .25) / .6);
                    DrawSmokePuff(108, 152 - sk * 12, 22 + sk * 22, Math.Sin(sk * Math.PI));
                }
                if (age > 1.45 && age < 2.05)
                {
                    double sk = Clamp((age - 1.45) / .6);
                    DrawSmokePuff(134, 152 - sk * 12, 20 + sk * 20, Math.Sin(sk * Math.PI));
                }
            }
            // 5. 气球漂浮
            if (flt > .02)
            {
                double bx0 = 108 + shiftX, by0 = 76 + shiftY;
                double balX = bx0 + 7 * Sin(age * 3.1), balY = by0 - 30;
                Alpha(flt);
                d.DrawLine(Edge(1.8, SteamStroke), new Point(bx0, by0), new Point(balX, balY + 14));
                Oval(balX, balY, 13, 15.5, ExtraHeart, 1.6, Line);
                Oval(balX - 3.8, balY - 4.5, 3.2, 4.8, Milk);
                Path("M" + (balX - 2.6).ToString(System.Globalization.CultureInfo.InvariantCulture) + " "
                    + (balY + 15.5).ToString(System.Globalization.CultureInfo.InvariantCulture) + " l2.6 -2.6 l2.6 2.6Z", ExtraHeart);
                Pop();
            }
            // 6. 旋风空翻速度弧线
            if (isSpin && age >= .24 && age <= 1.29)
            {
                double sa = Math.Sin(spinProg * Math.PI);
                Alpha(sa * .85);
                Move(108, 152 - 39 * jump);
                Turn(age * 520, 0, 0);
                Path("M-50 0 A50 50 0 0 1 0 -50 M50 0 A50 50 0 0 1 0 50", null, 3.6, Gold);
                Path("M-40 24 A46 46 0 0 1 -24 -40", null, 3.0, Orange);
                Pop(3);
            }
            // 7. 躲猫猫惊喜放射线
            if (peekPop > .05)
            {
                Alpha(peekPop);
                for (int i = 0; i < 8; i++)
                {
                    double ang = i * (Math.PI / 4) + .2;
                    double r1 = 68 + peekPop * 8, r2 = 84 + peekPop * 14;
                    d.DrawLine(Edge(3.4, i % 2 == 0 ? Gold : Orange),
                        new Point(108 + Math.Cos(ang) * r1, 128 + Math.Sin(ang) * r1),
                        new Point(108 + Math.Cos(ang) * r2, 128 + Math.Sin(ang) * r2));
                }
                Pop();
            }
            // 8. 灵魂出窍：惊叹号 + 迷你幽灵
            if (shock > .05)
            {
                Alpha(shock);
                Move(184, 58 + 3 * Sin(age * 24));
                Path("M0 -18 V-2", null, 5.2, TearBlue);
                Oval(0, 7, 3.2, 3.2, TearBlue);
                Pop();
                double gp = Clamp(age / 1.8);
                Alpha(shock * .78 * (1 - gp * .35));
                Move(114 + 10 * Sin(age * 5), 74 - gp * 38);
                Scale(.85, .85, 0, 0);
                Path("M-16 8 C-16 -14 16 -14 16 8 L16 20 Q10 14 5 20 Q0 14 -5 20 Q-10 14 -16 20Z", GhostBlue, 1.8, TearBlue);
                Oval(-5, 0, 2.2, 2.6, Line);
                Oval(5, 0, 2.2, 2.6, Line);
                Oval(0, 6, 2.4, 2.8, Line);
                Pop(4);
            }
            // 9. 喝栗子奶茶
            if (tea > .05)
            {
                Alpha(tea);
                Move(152, 182 + 2 * Sin(age * 3.2));
                Path("M-14 -14 L-10 16 Q0 20 10 16 L14 -14Z", TeaBrown, 1.8, Line);
                Path("M-15 -14 Q0 -21 15 -14 Q14 -7 0 -8 Q-14 -7 -15 -14Z", Milk, 1.6, Line);
                Path("M2 -16 L9 -31", null, 3.2, Orange);
                Oval(-4, 11, 2.2, 2.2, Line);
                Oval(2, 13, 2.2, 2.2, Line);
                Oval(6, 10, 2.2, 2.2, Line);
                double tp = (age * 1.1) % 1;
                Alpha(tea * Math.Sin(tp * Math.PI));
                Move(-6, -24 - tp * 18);
                Path("M0 6 C-4 2 4 -2 0 -6", null, 2.2, SteamStroke);
                Pop(4);
            }
            // 10. 看书
            if (reading > .05)
            {
                Alpha(reading);
                Move(108, 198);
                Path("M0 6 Q-18 -4 -34 2 L-30 22 Q-14 16 0 24 Q14 16 30 22 L34 2 Q18 -4 0 6Z", Milk, 2.0, BookCover);
                Path("M0 6 V24 M-26 9 Q-14 6 -6 10 M-24 15 Q-14 12 -6 16 M6 10 Q14 6 26 9 M6 16 Q14 12 24 15", null, 1.6, SteamStroke);
                Pop(2);
            }
            // 11. 加冕皇冠
            if (crown > .05)
            {
                double drop = (1 - Ease(age / .35)) * 24;
                Alpha(crown);
                Move(108 + shiftX, 66 - drop + 3 * Sin(age * 4));
                Turn(-4 + 3 * Sin(age * 3.2), 0, 0);
                Path("M-22 10 L-26 -12 L-10 0 L0 -18 L10 0 L26 -12 L22 10Z", Gold, 2.0, GoldDeep);
                Oval(0, 2, 3.2, 3.2, ExtraHeart);
                Oval(-13, 4, 2.4, 2.4, TearBlue);
                Oval(13, 4, 2.4, 2.4, TearBlue);
                Move(30, -10);
                DrawStar(.55 + .18 * Sin(age * 10), Gold);
                Pop(4);
            }
            // 12. 烟花许愿
            if (isFirework)
            {
                double[] fx = { 54, 114, 178 }, fy = { 58, 44, 58 }, fd = { 0, .42, .82 };
                for (int b = 0; b < 3; b++)
                {
                    double bp = Clamp((age - fd[b]) / 1.15);
                    if (bp <= 0 || bp >= 1) continue;
                    double rad = 6 + Ease(bp) * 28;
                    double fa = 1 - Ease((bp - .55) / .45);
                    Alpha(fa);
                    for (int i = 0; i < 8; i++)
                    {
                        double ang = i * (Math.PI / 4) + b * .35;
                        double x1 = fx[b] + Math.Cos(ang) * (rad * .45);
                        double y1 = fy[b] + Math.Sin(ang) * (rad * .45) + bp * bp * 10;
                        double x2 = fx[b] + Math.Cos(ang) * rad;
                        double y2 = fy[b] + Math.Sin(ang) * rad + bp * bp * 14;
                        d.DrawLine(Edge(2.8, FireworkColors[(i + b) % FireworkColors.Length]), new Point(x1, y1), new Point(x2, y2));
                    }
                    Pop();
                }
            }
            Pop();
            d = null;
        }
    }
}
