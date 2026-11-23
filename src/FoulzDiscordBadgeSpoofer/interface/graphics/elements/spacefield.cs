using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class spacefield : FrameworkElement
{
    sealed class star { public double x, y, r, phase, twk; }
    sealed class shoot { public double x, y, dx, dy, age, life, len; }
    sealed class mote { public double x, y, vx, vy, age, life, size; }

    readonly List<star> stars = new();
    readonly List<shoot> shoots = new();
    readonly List<mote> motes = new();
    readonly Random rng = new(11);

    double t, seeded_w, seeded_h;
    double shoot_t, shoot_gap = 5, mote_t, mote_gap = 0.35;
    TimeSpan last;
    bool running;
    Color tint = palette.accent;

    public spacefield()
    {
        IsHitTestVisible = false;
        Loaded += (s, e) => { read_tint(); palette.accent_changed += read_tint; start(); };
        Unloaded += (s, e) => { palette.accent_changed -= read_tint; stop(); };
        IsVisibleChanged += (s, e) => { if ((bool)e.NewValue) start(); else stop(); };
    }

    public static readonly DependencyProperty mode_property = DependencyProperty.Register(
        "mode", typeof(int), typeof(spacefield),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender, on_mode));

    public int mode
    {
        get { return (int)GetValue(mode_property); }
        set { SetValue(mode_property, value); }
    }

    public static readonly DependencyProperty density_property = DependencyProperty.Register(
        "density", typeof(double), typeof(spacefield),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double density
    {
        get { return (double)GetValue(density_property); }
        set { SetValue(density_property, value); }
    }

    static void on_mode(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var s = (spacefield)d;
        s.stars.Clear();
        s.shoots.Clear();
        s.motes.Clear();
        s.seeded_w = 0;
    }

    void read_tint()
    {
        var b = TryFindResource("accent") as SolidColorBrush;
        if (b != null) tint = b.Color;
    }

    void start()
    {
        if (running || !IsVisible) return;
        running = true;
        last = TimeSpan.Zero;
        CompositionTarget.Rendering += tick;
    }

    void stop()
    {
        if (!running) return;
        running = false;
        CompositionTarget.Rendering -= tick;
    }

    void tick(object sender, EventArgs e)
    {
        var args = e as RenderingEventArgs;
        var now = args != null ? args.RenderingTime : TimeSpan.Zero;

        double dt = 1.0 / 60.0;
        if (last != TimeSpan.Zero)
        {
            dt = (now - last).TotalSeconds;
            if (dt <= 0 || dt > 0.1) dt = 1.0 / 60.0;
        }
        last = now;
        t += dt;

        if (mode == 0) update_space(dt);
        else update_motes(dt);

        InvalidateVisual();
    }

    void seed_stars(double w, double h)
    {
        stars.Clear();
        int count = (int)(150 * Math.Clamp(density, 0.1, 3));
        for (int i = 0; i < count; i++)
        {
            stars.Add(new star
            {
                x = rng.NextDouble() * w,
                y = rng.NextDouble() * h,
                r = 0.35 + rng.NextDouble() * rng.NextDouble() * 1.5,
                phase = rng.NextDouble() * 6.28,
                twk = 0.5 + rng.NextDouble() * 2.0
            });
        }
        seeded_w = w;
        seeded_h = h;
    }

    void update_space(double dt)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        if (stars.Count == 0 || Math.Abs(w - seeded_w) > 1 || Math.Abs(h - seeded_h) > 1) seed_stars(w, h);

        for (int i = 0; i < stars.Count; i++)
            stars[i].x -= dt * (1.4 + stars[i].r * 1.1);
        for (int i = 0; i < stars.Count; i++)
            if (stars[i].x < -2) { stars[i].x = w + 2; stars[i].y = rng.NextDouble() * h; }

        for (int i = shoots.Count - 1; i >= 0; i--)
        {
            var s = shoots[i];
            s.age += dt;
            s.x += s.dx * dt;
            s.y += s.dy * dt;
            if (s.age >= s.life) shoots.RemoveAt(i);
        }

        shoot_t += dt;
        if (shoot_t >= shoot_gap)
        {
            shoot_t = 0;
            shoot_gap = 4 + rng.NextDouble() * 7;
            double sp = 300 + rng.NextDouble() * 200;
            shoots.Add(new shoot
            {
                x = rng.NextDouble() * w * 0.7,
                y = rng.NextDouble() * h * 0.45,
                dx = sp,
                dy = sp * (0.3 + rng.NextDouble() * 0.25),
                age = 0,
                life = 0.9 + rng.NextDouble() * 0.5,
                len = 55 + rng.NextDouble() * 45
            });
        }
    }

    void seed_motes(double w, double h)
    {
        motes.Clear();
        int count = (int)(46 * Math.Clamp(density, 0.1, 3));
        for (int i = 0; i < count; i++)
        {
            var corner = rng.Next(4);
            double x = 0, y = 0;
            double vx = 0, vy = 0;
            double reach = Math.Min(w, h) * 0.42;
            double inset = Math.Pow(rng.NextDouble(), 2.0) * reach;
            if (corner == 0) { x = inset; y = rng.NextDouble() * h * 0.34; vx = 7 + rng.NextDouble() * 18; vy = (rng.NextDouble() - 0.5) * 12; }
            else if (corner == 1) { x = w - inset; y = rng.NextDouble() * h * 0.34; vx = -(7 + rng.NextDouble() * 18); vy = (rng.NextDouble() - 0.5) * 12; }
            else if (corner == 2) { x = rng.NextDouble() * w * 0.34; y = h - inset; vx = (rng.NextDouble() - 0.5) * 12; vy = -(7 + rng.NextDouble() * 18); }
            else { x = w - rng.NextDouble() * w * 0.34; y = h - inset; vx = (rng.NextDouble() - 0.5) * 12; vy = -(7 + rng.NextDouble() * 18); }
            motes.Add(new mote
            {
                x = x, y = y, vx = vx, vy = vy,
                age = 0,
                life = 2.4 + rng.NextDouble() * 3.2,
                size = 0.7 + rng.NextDouble() * 1.6
            });
        }
    }

    void update_motes(double dt)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        if (motes.Count == 0) seed_motes(w, h);

        for (int i = motes.Count - 1; i >= 0; i--)
        {
            var m = motes[i];
            m.age += dt;
            m.x += m.vx * dt;
            m.y += m.vy * dt;
            if (m.age >= m.life) motes.RemoveAt(i);
        }

        mote_t += dt;
        if (mote_t >= mote_gap)
        {
            mote_t = 0;
            mote_gap = 0.2 + rng.NextDouble() * 0.45;
            double reach = Math.Min(w, h) * 0.42;
            double inset = Math.Pow(rng.NextDouble(), 2.0) * reach;
            int corner = rng.Next(4);
            double mx = 0, my = 0;
            if (corner == 0) { mx = inset; my = rng.NextDouble() * h * 0.34; }
            else if (corner == 1) { mx = w - inset; my = rng.NextDouble() * h * 0.34; }
            else if (corner == 2) { mx = rng.NextDouble() * w * 0.34; my = h - inset; }
            else { mx = w - rng.NextDouble() * w * 0.34; my = h - inset; }
            var m = new mote
            {
                x = mx, y = my,
                vx = (rng.NextDouble() - 0.5) * 16,
                vy = -8 - rng.NextDouble() * 16,
                age = 0,
                life = 1.4 + rng.NextDouble() * 2.2,
                size = 0.6 + rng.NextDouble() * 1.3
            };
            motes.Add(m);
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
        if (mode == 0) draw_space(dc, w, h);
        else draw_motes(dc, w, h);
        dc.Pop();
    }

    void draw_space(DrawingContext dc, double w, double h)
    {
        double[] nx = { 0.22, 0.78 };
        double[] ny = { 0.66, 0.24 };
        for (int i = 0; i < 2; i++)
        {
            double cx = nx[i] * w + Math.Sin(t * 0.05 + i * 2) * w * 0.04;
            double cy = ny[i] * h + Math.Cos(t * 0.04 + i) * h * 0.04;
            double a = 0.10 + 0.03 * Math.Sin(t * 0.3 + i);
            var stops = new GradientStopCollection
            {
                new GradientStop(palette.alpha(tint, a), 0),
                new GradientStop(palette.alpha(tint, a * 0.45), 0.5),
                new GradientStop(palette.alpha(tint, 0), 1)
            };
            var brush = new RadialGradientBrush(stops);
            brush.Freeze();
            dc.DrawEllipse(brush, null, new Point(cx, cy), w * 0.42, h * 0.46);
        }

        for (int i = 0; i < stars.Count; i++)
        {
            var s = stars[i];
            double tw = 0.35 + 0.65 * (0.5 + 0.5 * Math.Sin(t * s.twk + s.phase));
            double a = tw * (0.28 + s.r * 0.22);
            if (s.r > 1.0)
            {
                var g = new RadialGradientBrush(
                    palette.alpha(tint, a * 0.55),
                    palette.alpha(tint, 0));
                g.Freeze();
                dc.DrawEllipse(g, null, new Point(s.x, s.y), s.r * 3.2, s.r * 3.2);
            }
            var core = new SolidColorBrush(palette.alpha(tint, a));
            core.Freeze();
            dc.DrawEllipse(core, null, new Point(s.x, s.y), s.r, s.r);
        }

        for (int i = 0; i < shoots.Count; i++)
        {
            var s = shoots[i];
            double k = s.age / s.life;
            double a = Math.Sin(Math.Min(1, k) * Math.PI) * 0.7;
            double ux = s.dx, uy = s.dy;
            double mag = Math.Sqrt(ux * ux + uy * uy);
            ux /= mag; uy /= mag;
            var tail = new Point(s.x - ux * s.len, s.y - uy * s.len);
            var head = new Point(s.x, s.y);
            var grad = new LinearGradientBrush(
                palette.alpha(tint, 0),
                palette.alpha(tint, a),
                0)
            { StartPoint = tail, EndPoint = head, MappingMode = BrushMappingMode.Absolute };
            grad.Freeze();
            var pen = new Pen(grad, 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pen.Freeze();
            dc.DrawLine(pen, tail, head);
            var dot = new SolidColorBrush(palette.alpha(tint, a));
            dot.Freeze();
            dc.DrawEllipse(dot, null, head, 1.3, 1.3);
        }
    }

    void draw_motes(DrawingContext dc, double w, double h)
    {
        for (int i = 0; i < motes.Count; i++)
        {
            var m = motes[i];
            double k = m.age / m.life;
            double a = Math.Sin(Math.Min(1, k) * Math.PI) * 0.65;
            var glow = new RadialGradientBrush(
                palette.alpha(tint, a * 0.5),
                palette.alpha(tint, 0));
            glow.Freeze();
            dc.DrawEllipse(glow, null, new Point(m.x, m.y), m.size * 4, m.size * 4);

            var core = new SolidColorBrush(palette.alpha(tint, a));
            core.Freeze();
            dc.DrawEllipse(core, null, new Point(m.x, m.y), m.size, m.size);

            var cross = new Pen(new SolidColorBrush(palette.alpha(tint, a * 0.8)), 0.7);
            cross.Freeze();
            dc.DrawLine(cross, new Point(m.x - m.size * 2.6, m.y), new Point(m.x + m.size * 2.6, m.y));
            dc.DrawLine(cross, new Point(m.x, m.y - m.size * 2.6), new Point(m.x, m.y + m.size * 2.6));
        }
    }
}
