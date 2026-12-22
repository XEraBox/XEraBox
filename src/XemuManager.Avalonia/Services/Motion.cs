using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace XemuManager.Ui.Services;

/// <summary>
/// Every animation that is more than a colour change lives here, so they all move the same way:
/// things fade in while rising a few pixels, one after another.
/// </summary>
public static class Motion
{
    /// <summary>
    /// Fade and rise when the control appears. The number is the order: 0 first, 1 a moment later, and so on.
    /// </summary>
    public static readonly AttachedProperty<int> RevealProperty =
        AvaloniaProperty.RegisterAttached<Control, int>("Reveal", typeof(Motion), -1);

    /// <summary>Same, but it plays again every time the control becomes visible (IsVisible false then true).</summary>
    public static readonly AttachedProperty<bool> RevealOnShowProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("RevealOnShow", typeof(Motion));

    public static int GetReveal(Control c) => c.GetValue(RevealProperty);
    public static void SetReveal(Control c, int value) => c.SetValue(RevealProperty, value);
    public static bool GetRevealOnShow(Control c) => c.GetValue(RevealOnShowProperty);
    public static void SetRevealOnShow(Control c, bool value) => c.SetValue(RevealOnShowProperty, value);

    private const int Step = 55;          // ms between two neighbours
    private const int MaxDelay = 420;     // a long list must not make people wait

    static Motion()
    {
        RevealProperty.Changed.AddClassHandler<Control>((control, e) =>
        {
            if (e.NewValue is not int order || order < 0)
                return;

            // Hidden from the first frame, so nothing flashes before the animation starts
            control.Opacity = 0;
            if (TopLevel.GetTopLevel(control) is not null)
                _ = PlayAsync(control, order);
            else
                control.AttachedToVisualTree += (_, _) => _ = PlayAsync(control, order);
        });

        RevealOnShowProperty.Changed.AddClassHandler<Control>((control, e) =>
        {
            if (e.NewValue is not true)
                return;

            control.PropertyChanged += (_, args) =>
            {
                if (args.Property == Visual.IsVisibleProperty && args.NewValue is true)
                    _ = PlayAsync(control, 0);
            };
        });
    }

    public static async Task PlayAsync(Control control, int order, int milliseconds = 420, double rise = 16)
    {
        try
        {
            control.RenderTransform = new TranslateTransform(0, rise);
            control.Opacity = 0;

            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(milliseconds),
                Delay = TimeSpan.FromMilliseconds(Math.Min(order * Step, MaxDelay)),
                Easing = new CubicEaseOut(),
                FillMode = FillMode.Both,
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0),
                        Setters = { new Setter(Visual.OpacityProperty, 0.0), new Setter(TranslateTransform.YProperty, rise) },
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1),
                        Setters = { new Setter(Visual.OpacityProperty, 1.0), new Setter(TranslateTransform.YProperty, 0.0) },
                    },
                },
            };

            await animation.RunAsync(control);
        }
        catch (Exception)
        {
            // An animation that fails must never break the page
        }
        finally
        {
            control.Opacity = 1;
            control.RenderTransform = null;
        }
    }
}
