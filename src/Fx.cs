// On-screen previews of the light effects.
using System;
using System.Drawing;

namespace Hydra
{
    // On-screen imitation of each effect. x is 0..1 across the board, y is 0..1 down, t is seconds.
    public static class Fx
    {
        const double Pi2 = Math.PI * 2;

        static double Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216.0;
            }
        }

        static double Frac(double v) { return v - Math.Floor(v); }
        static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        public static Color Hsv(double h, double v)
        {
            h = Frac(h) * 6;
            v = Clamp(v);
            double r = Clamp(Math.Abs(h - 3) - 1), g = Clamp(2 - Math.Abs(h - 2)), b = Clamp(2 - Math.Abs(h - 4));
            return Color.FromArgb((int)(r * v * 255), (int)(g * v * 255), (int)(b * v * 255));
        }

        // Pretend key presses: three overlapping streams, one press each per 1.5 seconds
        static double Press(int stream, double t, out double px, out double py, out double hue)
        {
            double s = t / 1.5 + stream / 3.0;
            int n = (int)Math.Floor(s);
            px = Hash(n, stream + 11);
            py = Hash(n, stream + 23);
            hue = Hash(n, stream + 37);
            return s - n;
        }

        // tint: the single colour chosen for the effect, or null for multicolour
        public static Color At(int mode, double x, double y, double t, double level, Color? tint)
        {
            double dx = (x - 0.5) * 2.9, dy = y - 0.5, dist = Math.Sqrt(dx * dx + dy * dy), ang = Math.Atan2(dy, dx) / Pi2;
            int cx = (int)(x * 18), cy = (int)(y * 4.99);
            double h = 0, v = 1;
            switch (mode)
            {
                case 1: h = 0.5; break;
                case 2: h = Math.Floor(t / 3) * 0.17; v = 0.5 - 0.5 * Math.Cos(t / 3 * Pi2); break;
                case 3: h = x * 0.9 + t * 0.15; break;
                case 4: case 9: case 12:
                    v = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        double px, py, ph, age = Press(i, t, out px, out py, out ph);
                        bool row = Math.Abs(y - py) < 0.1;
                        double near = Math.Abs(x - px), lit;
                        if (mode == 12) lit = near < 0.04 && row ? 1 - age : 0;
                        else if (mode == 4) lit = row ? Clamp(1 - Math.Abs(near - age) * 7) * (1 - age * 0.6) : 0;
                        else lit = Clamp(1 - Math.Sqrt(near * near * 8 + (y - py) * (y - py)) * 3) * (1 - age);
                        if (lit > v) { v = lit; h = ph; }
                    }
                    break;
                case 5: h = Hash(cx, 5); v = Clamp(1 - Frac(t * (0.35 + 0.3 * Hash(cx, 1)) + Hash(cx, 2) - y * 0.8) * 2.2); break;
                case 6: h = ang + t * 0.25; break;
                case 7:
                    v = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        double px, py, ph, age = Press(i, t, out px, out py, out ph);
                        double d = Math.Sqrt((x - px) * (x - px) * 8.4 + (y - py) * (y - py));
                        double lit = Clamp(1 - Math.Abs(d - age * 1.6) * 5) * (1 - age);
                        if (lit > v) { v = lit; h = ph; }
                    }
                    break;
                case 8:
                {
                    double s = t * 0.5 + Hash(cx, cy + 50);
                    int n = (int)Math.Floor(s);
                    h = Hash(n + cx * 7, cy);
                    v = Hash(n + cx, cy * 3 + 9) > 0.6 ? Math.Sin((s - n) * Math.PI) : 0;
                    break;
                }
                case 10:
                {
                    double pos = (cy + (cy % 2 == 0 ? x : 1 - x)) / 5, back = Frac(t * 0.16 - pos);
                    v = Clamp(1 - back * 6);
                    h = t * 0.1;
                    break;
                }
                case 11: h = t * 0.12; break;
                case 13: v = Clamp(1.15 - Math.Abs(y - 0.5 - 0.38 * Math.Sin(x * 9 + t * 3)) * 4); h = x * 0.6 + t * 0.1; break;
                case 14: v = Clamp(1 - Math.Abs(x - (0.5 - 0.5 * Math.Cos(t * 1.6))) * 6); h = t * 0.1; break;
                case 15: v = Math.Pow(Math.Abs(Math.Cos((ang * Pi2 - t * 1.5) * 1.5)), 3); h = ang + t * 0.05; break;
                case 16: h = y * 0.55 + x * 0.15 - t * 0.3; break;
                case 17: h = dist * 0.5 - t * 0.3; break;
                case 18: h = ang * 2 + dist * 0.6 - t * 0.35; v = 0.35 + 0.65 * Math.Pow(Math.Cos((ang + dist * 0.3 - t * 0.2) * Pi2), 2); break;
                case 19:
                {
                    double p = Frac(t * 0.5) * 2, edge = p < 1 ? p * 0.5 : (2 - p) * 0.5;
                    v = Clamp(1 - Math.Abs(Math.Min(x, 1 - x) - edge) * 8);
                    h = x < 0.5 ? t * 0.1 : t * 0.1 + 0.5;
                    break;
                }
                case 20: h = (x + y) * 0.6 + t * 0.2; v = 0.55 + 0.45 * Math.Sin((x - y) * 7 + t * 2.4); break;
                default: v = 0; break;
            }
            if (tint == null) return Hsv(h, v * level);
            if (mode == 3 || mode == 6 || (mode >= 16 && mode <= 18)) v *= 0.55 + 0.45 * Math.Cos(h * Pi2); // shows movement in one colour
            double k = Clamp(v) * level;
            return Color.FromArgb((int)(tint.Value.R * k), (int)(tint.Value.G * k), (int)(tint.Value.B * k));
        }
    }
}
