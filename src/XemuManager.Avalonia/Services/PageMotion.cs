using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace XemuManager.Ui.Services;

/// <summary>Which way a page comes in. The navigator sets it just before it changes the page.</summary>
public enum PageDirection { Fade, Down, Up, Forward, Back }

/// <summary>
/// Moves from one page to the next: the old page fades out quickly, the new one slides in
/// from the side it belongs to (the menu below, the menu above, a game opened, a game closed).
/// </summary>
public class PageMotion : IPageTransition
{
    public static PageDirection Direction { get; set; } = PageDirection.Fade;

    public async Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        var direction = Direction;
        var tasks = new List<Task>();

        if (from is not null)
            tasks.Add(Leave(from, direction, cancellationToken));
        if (to is not null)
        {
            to.IsVisible = true;
            tasks.Add(Enter(to, direction, cancellationToken));
        }

        await Task.WhenAll(tasks);

        // The old page is hidden first, and only then put back to normal, so it never flashes
        if (from is not null && !cancellationToken.IsCancellationRequested)
        {
            from.IsVisible = false;
            from.Opacity = 1;
            from.RenderTransform = null;
        }
    }

    private static (double X, double Y) Offset(PageDirection direction) => direction switch
    {
        PageDirection.Down => (0, 36),
        PageDirection.Up => (0, -36),
        PageDirection.Forward => (60, 0),
        PageDirection.Back => (-60, 0),
        _ => (0, 0),
    };

    private static Task Enter(Visual to, PageDirection direction, CancellationToken token)
    {
        var (x, y) = Offset(direction);
        to.RenderTransform = new TranslateTransform(x, y);

        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(380),
            Delay = TimeSpan.FromMilliseconds(70),
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Both,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, 0.0),
                        new Setter(TranslateTransform.XProperty, x),
                        new Setter(TranslateTransform.YProperty, y),
                    },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, 1.0),
                        new Setter(TranslateTransform.XProperty, 0.0),
                        new Setter(TranslateTransform.YProperty, 0.0),
                    },
                },
            },
        };

        return Run(animation, to, token, () => { to.Opacity = 1; to.RenderTransform = null; });
    }

    private static Task Leave(Visual from, PageDirection direction, CancellationToken token)
    {
        var (x, y) = Offset(direction);
        from.RenderTransform = new TranslateTransform();

        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(160),
            Easing = new CubicEaseIn(),
            FillMode = FillMode.Both,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters = { new Setter(Visual.OpacityProperty, 1.0), new Setter(TranslateTransform.XProperty, 0.0), new Setter(TranslateTransform.YProperty, 0.0) },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters = { new Setter(Visual.OpacityProperty, 0.0), new Setter(TranslateTransform.XProperty, -x / 3), new Setter(TranslateTransform.YProperty, -y / 3) },
                },
            },
        };

        return Run(animation, from, token, () => { });
    }

    private static async Task Run(Animation animation, Visual target, CancellationToken token, Action cleanUp)
    {
        try
        {
            await animation.RunAsync((Animatable)target, token);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            cleanUp();
        }
    }
}
