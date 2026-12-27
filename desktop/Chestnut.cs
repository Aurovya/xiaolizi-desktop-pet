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
        Dance, Sing, Magic, Ninja, Float, Spin, Peekaboo, Shock, Tea, Reading, Crown, Firework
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
        const string Body = "M31 142 C31 126 38 111 42 103 Q42 61 53 58 Q61 54 87 76 Q106 72 128 76 Q154 54 162 58 Q173 61 173 103 C181 116 185 129 185 145 C185 188 154 203 108 203 C61 203 31 187 31 142Z";
        const string Tail = "M140 194 C183 176 166 110 224 96 Q233 94 235 106 C249 165 213 215 140 194Z";

        Matrix bodyInverse, tailInverse;
        Geometry outline;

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

        static Geometry EarOutline(int ear, double fold, double droop = 0)
        {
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
                    "42 {0} {1} {2} Q61 {3}", 61 + fold, 53 - fold * .45, 58 + fold, 54 + fold));
            }
            else if (ear > 0)
            {
                data = data.Replace("154 54 162 58 Q173 61", string.Format(culture,
                    "154 {0} {1} {2} Q173 {3}", 54 + fold, 162 + fold * .45, 58 + fold, 61 + fold));
            }
            return Geometry.Parse(data);
        }

        void DrawTail(double angle, double wag, double fluff)
        {
            double px = 158 - wag * 17;
            double py = 187 + wag * 7;
            Turn(angle, px, py);
            if (fluff > 0) Scale(1 + fluff * .16, 1 + fluff * .22, 160, 185);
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
            bool shock, bool starEye, bool singing, bool glasses)
        {
            Move(x, y);
            Path("M19 151 Q35 155 53 135 C70 114 89 119 108 131 C127 119 146 114 163 135 Q181 155 197 151 L200 222 H16Z", Milk);
            Move(108, 148);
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
            else if (puff > .2)
            {
                Path("M-6 10 Q0 7 6 10", null, 4);
            }
            else if (cheeks > .25)
            {
                Path("M-6 11 Q0 14 6 11", null, 3.8);
            }
            else if (sleep || eating)
            {
                Oval(0, 10, eating ? 6.4 : 3.2, eating ? 5 + Sin(age * 21) * 3 : 3 + Sin(t * 2), Line);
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
            Pop(2);
            if (work > 0)
            {
                for (int i = -1; i <= 1; ++i)
                    Oval(108 + i * 14, 103 - 6 * Math.Max(0, Sin(6 * t - i * 1.2)), 4.5 * work, 4.5 * work, Milk);
            }
        }
        public void Draw(DrawingContext context, Mood mode, double t, double age, double left, double x, double y)
        {
            d = context;
            double f = Ease(age / .2) * Ease(left / .22);
            double sleep = mode == Mood.Sleep ? f : 0;
            double work = mode == Mood.Work ? f : 0;
            double love = mode == Mood.Love ? f : 0;
            double wave = mode == Mood.Wave ? f : 0;
            double sulk = mode == Mood.Sulk ? f : 0;
            double hug = mode == Mood.Petting ? f : 0;
            bool feed = mode == Mood.Feed;
            double chew = feed ? Ease((age - .62) * 6) * Ease((1.85 - age) * 4) : 0;
            bool eating = feed && age > .42 && age < 1.8;
            int ear = mode == Mood.LeftEar ? -1 : mode == Mood.RightEar ? 1 : 0;
            double chin = mode == Mood.Chin ? f : 0;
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
            double puff = mode == Mood.Puff ? f : 0;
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
            double tilt = ear * f * (4 + 3 * Sin(age * 10)) + chin * 4 * Sin(age * 9) - wag * 4;
            tilt += blush * 7 * Sin(age * 3.8) + digPhase * 8 * Sin(age * 24) + dizzy * 11 * Sin(age * 7);
            tilt += puff * 3.5 * Sin(age * 16) + sneezeBuild * -6 + sneezeBlast * 12;
            tilt += storeCheeks * 5 * Sin(age * 4.5);
            tilt += dance * 13 * Sin(age * 4.75) + sing * 7 * Sin(age * 3.5) + flt * 8 * Sin(age * 2.4);
            tilt += tea * 4 * Sin(age * 3.2) + reading * 3 * Sin(age * 2.2) + crown * -4 + (ninjaPeek ? -9 : 0);

            double blink = Math.Max(0, 1 - Math.Abs((t + .8) % 4.1 - 2.05) / .125);
            double jump = 0, squash = 0, shiftX = 0, shiftY = 0;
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
            shiftY += melt * 12;

            double breath = Sin(t * 2.6) * .016 + sleep * .035 * Sin(t * 2) + melt * .028 * Sin(t * 1.9);
            double squeeze = 1 - Math.Abs(2 * sulk - 1);
            double rock = wave * Sin(10 * age) + hug * Sin(age * 5) * (5.0 / 6.0) + celebrate * Sin(age * 9) * .6;
            double sx = Math.Max(.18, 1 + squash * .29 - squeeze * .5 + sleep * .025 + melt * .26 - stretch * .08 + puff * .07);
            double sy = Math.Max(.28, 1 - squash);
            double bx = 1 - breath * .5 + squash * .32 + sleep * .06;
            double by = 1 + breath - sleep * .31 + .04 * love * Sin(age * 10);
            double angle = x * 3.8 - love * 8 + rock * 6 + tilt;
            double tailAngle = 2 + (sulk > .5 ? 9 : 5) * Sin(t * (sulk > .5 ? 8 : 2.3))
                - jump * 9 + sleep * 7 + stretch * -20 - fluff * 14 + celebrate * 10 * Sin(age * 14)
                + dance * 18 * Sin(age * 9.5) + crown * (-12 + 8 * Sin(age * 6)) - shock * 16;
            tailAngle = tailAngle * (1 - wag) + wag * (-2 + 14 * Sin(age * 14));
            if (dizzy > 0) shiftX += dizzy * 9 * Sin(age * 6.5);

            double bodyScale = isBall ? Math.Max(0, 1 - ball)
                : (isNinja ? Math.Max(0, 1 - ninjaHide)
                : (isSpin && age >= .24 && age <= 1.29 ? 1 - .14 * Math.Sin(spinProg * Math.PI) : 1));
            double spinAngle = isSpin && age >= .24 && age <= 1.29 ? Ease(spinProg) * 720 : 0;

            if (bodyScale > .02)
            {
                Matrix whole = Matrix.Identity;
                whole.ScaleAt(sx * bodyScale, sy * bodyScale, 108, 202);
                whole.Translate(-8 + shiftX, -39 * jump + shiftY);
                bodyInverse = Matrix.Identity;
                bodyInverse.RotateAt(angle + spinAngle, 108, 164);
                bodyInverse.ScaleAt(bx, by, 108, 202);
                bodyInverse.Append(whole);
                if (bodyInverse.HasInverse) bodyInverse.Invert();
                tailInverse = Matrix.Identity;
                tailInverse.RotateAt(tailAngle, 158 - wag * 17, 187 + wag * 7);
                tailInverse.Append(whole);
                if (tailInverse.HasInverse) tailInverse.Invert();
            }

            Move(-8, 0);
            // 小松鼠主体（滚成真栗子 / 忍术消失时暂时缩小）
            if (bodyScale > .02)
            {
                Move(shiftX, -39 * jump + shiftY);
                Scale(sx * bodyScale, sy * bodyScale, 108, 202);
                if (spinAngle != 0) Turn(spinAngle, 108, 152);
                DrawTail(tailAngle, wag, Math.Max(fluff, shock * .7));
                Scale(bx, by, 108, 202);
                Turn(angle, 108, 164);
                outline = EarOutline(ear, 19 * twitch, droop);
                d.DrawGeometry(Paint(Orange), null, outline);
                d.PushClip(outline);
                if (sulk < .5)
                {
                    double faceX = x * 11 + work * Sin(t * 4) * 5 + wag * 13 + ear * f * 4
                        + (isStore && storeCheeks > .2 ? 12 * Sin(age * 3.4) : 0)
                        + (blush > 0 ? 7 : 0) + reading * 6 * Sin(age * 2.2) + dance * 5 * Sin(age * 4.75);
                    double faceY = y * 7 - chin * 13 - digShow * 10 - yawn * 5 - stretch * 8
                        + digPhase * 12 + (blush > 0 ? -5 : 0) - sing * 6 + reading * 7 - firework * 9 - crown * 5;
                    bool smile = love > .3 || jump > .25 || wave > .25 || hug > .25 || chew > .1
                        || (feed && age > 1.7 && f > .25) || chin > .24 || (wag > .25 && age > .63)
                        || digShow > .2 || celebrate > .2 || stretch > .25 || (isStore && age > 2.15)
                        || dance > .2 || sing > .2 || magicBurst > .2 || peekPop > .2 || tea > .2 || crown > .2
                        || (isSpin && age > 1.25) || flt > .2;
                    bool squeezeEyes = (isSneeze && age < 1.15) || yawn > .25 || (isStretch && stretch > .35)
                        || (isMagic && age < 1.0) || peekHide > .3;
                    bool surprised = (isSneeze && age >= 1.15 && age < 1.38) || (fluff > .3 && age < .6);
                    bool starEye = magicBurst > .2 || firework > .2;
                    double extraBlush = Math.Max(blush, Math.Max(dance * .45, Math.Max(sing * .5, tea * .55)));
                    DrawFace(faceX, faceY, blink, smile && !starEye, sleep > .4, eating, work, t, age,
                        (f > .32 && age < .83 ? ear : 0) + (ninjaPeek ? 1 : 0),
                        Math.Max(storeCheeks, puff * .68), extraBlush, puff, yawn, squeezeEyes,
                        dizzy > .25, surprised, puff > .25, melt > .35, shock > .2, starEye, sing > .2, reading > .2);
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
                if (spinAngle != 0) Pop();
                Pop(4);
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
            if (sleep > 0)
            {
                double z = (t * .55) % 1;
                double a = sleep * Sin(z * Math.PI);
                Move(179 + z * 24, 115 - z * 49);
                Scale(a, a, 0, 0);
                Path("M-8 -8 H8 L-8 8 H8", null, 5, Orange);
                Pop(2);
            }
            // 生气十字筋
            if (sulk > .5)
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
                    double px = 108 + spread * (.25 + cp * .92) + Sin(cp * 8 + i) * 8;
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
                double k = Ease(age / .7);
                double s = Ease(age / .13) * (1 - Ease((age - .61) / .24));
                if (s > 0)
                {
                    Move(184 - 76 * k, 192 - 34 * k - 40 * Sin(k * Math.PI));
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
