using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace VoxForge.App.Controls;

/// <summary>
/// A small XYZ orientation indicator — the "space map" from MagicaVoxel. It projects the world axes
/// through the viewport camera's yaw/pitch so you always know which way is up/forward. Purely a
/// readout: it draws from <see cref="Yaw"/>/<see cref="Pitch"/> bound to the viewport and owns no
/// camera itself, so it stays a thin, swappable overlay.
/// </summary>
public sealed class AxisGizmo : Control
{
    public static readonly StyledProperty<double> YawProperty =
        AvaloniaProperty.Register<AxisGizmo, double>(nameof(Yaw));

    public static readonly StyledProperty<double> PitchProperty =
        AvaloniaProperty.Register<AxisGizmo, double>(nameof(Pitch));

    private static readonly Color ColX = Color.FromRgb(0xEE, 0x33, 0x22);
    private static readonly Color ColY = Color.FromRgb(0x44, 0xCC, 0x33);
    private static readonly Color ColZ = Color.FromRgb(0x22, 0x66, 0xEE);

    static AxisGizmo()
    {
        AffectsRender<AxisGizmo>(YawProperty, PitchProperty);
    }

    public double Yaw { get => GetValue(YawProperty); set => SetValue(YawProperty, value); }

    public double Pitch { get => GetValue(PitchProperty); set => SetValue(PitchProperty, value); }

    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (size <= 1)
            return;

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = size / 2 - 11;

        // View basis from yaw/pitch — must match OrbitCamera so the gizmo and scene agree.
        double cp = Math.Cos(Pitch), sp = Math.Sin(Pitch);
        var forward = (-cp * Math.Sin(Yaw), -sp, -cp * Math.Cos(Yaw));
        var right = Normalize(Cross(forward, (0, 1, 0)));
        var up = Normalize(Cross(right, forward));

        // Six handles: a bright, labelled positive end and a dim, hollow negative stub per axis.
        (string Label, Color Color, (double, double, double) Dir, bool Positive)[] handles =
        [
            ("X", ColX, (1, 0, 0), true),
            ("Y", ColY, (0, 1, 0), true),
            ("Z", ColZ, (0, 0, 1), true),
            ("", ColX, (-1, 0, 0), false),
            ("", ColY, (0, -1, 0), false),
            ("", ColZ, (0, 0, -1), false),
        ];

        // Painter's order: things pointing away from the camera draw first.
        foreach (var h in handles.OrderBy(a => -Dot(a.Dir, forward)))
        {
            var sx = Dot(h.Dir, right);
            var sy = Dot(h.Dir, up);
            var tip = new Point(center.X + sx * radius, center.Y - sy * radius);
            var brush = new SolidColorBrush(h.Color);

            if (h.Positive)
            {
                context.DrawLine(new Pen(brush, 2.0), center, tip);
                context.DrawEllipse(brush, null, tip, 6.5, 6.5);
                var text = new FormattedText(h.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Inter", FontStyle.Normal, FontWeight.SemiBold), 9,
                    new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x16)));
                context.DrawText(text, new Point(tip.X - text.Width / 2, tip.Y - text.Height / 2 - 0.5));
            }
            else
            {
                var dim = new SolidColorBrush(h.Color, 0.55);
                context.DrawLine(new Pen(dim, 1.4), center, tip);
                context.DrawEllipse(null, new Pen(dim, 1.6), tip, 3.2, 3.2);
            }
        }
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
        a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    private static (double, double, double) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
        (a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    private static (double, double, double) Normalize((double X, double Y, double Z) v)
    {
        var len = Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        return len < 1e-9 ? v : (v.X / len, v.Y / len, v.Z / len);
    }
}
