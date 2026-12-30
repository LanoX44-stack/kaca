using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Kaca.Cli.App;

namespace Kaca.Gui;

/// <summary>
/// Površina za izris in vnos. Vsa logika je v koordinatah načrta 1600 × 900,
/// ki se enakomerno poveča in sredinsko poravna v okno.
/// </summary>
public sealed class GameSurface : Control
{
    private readonly GameController _controller;
    private readonly GameSceneRenderer _gameRenderer = new();
    private readonly MenuSceneRenderer _menuRenderer = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer;
    private readonly List<HitRegion> _regions = new();
    private double _lastTime;
    private double _scale = 1;
    private double _offsetX;
    private double _offsetY;
    private string? _hoveredKey;

    public GameSurface(GameController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _controller = controller;
        Focusable = true;
        ClipToBounds = true;
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(15),
        };
        _timer.Tick += OnFrame;
    }

    public void Start()
    {
        _lastTime = _clock.Elapsed.TotalSeconds;
        _timer.Start();
        Focus();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        var delta = Math.Clamp(now - _lastTime, 0, 0.1);
        _lastTime = now;

        _controller.PollBackground();
        if (_controller.InGame)
        {
            _controller.Tick(delta);
        }

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        _scale = Math.Min(bounds.Width / Ui.DesignWidth, bounds.Height / Ui.DesignHeight);
        if (_scale <= 0)
        {
            return;
        }

        _offsetX = (bounds.Width - Ui.DesignWidth * _scale) / 2;
        _offsetY = (bounds.Height - Ui.DesignHeight * _scale) / 2;

        context.FillRectangle(Ui.Brush("#04070E"), new Rect(bounds.Size));
        using (context.PushTransform(Matrix.CreateScale(_scale, _scale) * Matrix.CreateTranslation(_offsetX, _offsetY)))
        using (context.PushClip(new Rect(0, 0, Ui.DesignWidth, Ui.DesignHeight)))
        {
            var time = _clock.Elapsed.TotalSeconds;
            _regions.Clear();
            if (_controller.InGame && _controller.Session is { } session)
            {
                _gameRenderer.Render(context, session, time);
            }
            else
            {
                _menuRenderer.Render(context, _controller, time, _hoveredKey, region => _regions.Add(region));
            }
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_controller.InGame)
        {
            SetHoveredKey(null, null);
            return;
        }

        var point = ToDesign(e.GetPosition(this));
        var region = HitTest(point);
        if (region is null)
        {
            SetHoveredKey(null, null);
            return;
        }

        SetHoveredKey(region.Key, region);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SetHoveredKey(null, null);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        if (_controller.InGame)
        {
            return;
        }

        var properties = e.GetCurrentPoint(this).Properties;
        if (!properties.IsLeftButtonPressed)
        {
            return;
        }

        var region = HitTest(ToDesign(e.GetPosition(this)));
        if (region is null)
        {
            return;
        }

        e.Handled = true;
        SetHoveredKey(region.Key, region);
        _regions.Clear();
        _controller.HandleMenuCommand(region.Command);
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.F11)
        {
            ToggleFullScreen();
            e.Handled = true;
            return;
        }

        var command = MapKey(e.Key);
        if (command == GameCommand.None)
        {
            return;
        }

        e.Handled = true;
        if (_controller.InGame)
        {
            _controller.HandleGameCommand(command);
        }
        else
        {
            _hoveredKey = null;
            _regions.Clear();
            _controller.HandleMenuCommand(command);
        }

        InvalidateVisual();
    }

    private static GameCommand MapKey(Key key)
    {
        return key switch
        {
            Key.Up or Key.W => GameCommand.Up,
            Key.Down or Key.S => GameCommand.Down,
            Key.Left or Key.A => GameCommand.Left,
            Key.Right or Key.D => GameCommand.Right,
            Key.P => GameCommand.Pause,
            Key.R => GameCommand.Restart,
            Key.Escape => GameCommand.Back,
            Key.Enter or Key.Space => GameCommand.Confirm,
            Key.Q => GameCommand.Quit,
            _ => GameCommand.None,
        };
    }

    private void ToggleFullScreen()
    {
        if (TopLevel.GetTopLevel(this) is Window window)
        {
            if (window.WindowState == WindowState.FullScreen)
            {
                window.WindowState = WindowState.Normal;
            }
            else
            {
                window.WindowState = WindowState.FullScreen;
            }
        }
    }

    private Point ToDesign(Point point)
    {
        if (_scale <= 0)
        {
            return point;
        }

        return new Point((point.X - _offsetX) / _scale, (point.Y - _offsetY) / _scale);
    }

    private HitRegion? HitTest(Point point)
    {
        for (var i = _regions.Count - 1; i >= 0; i--)
        {
            if (_regions[i].Rect.Contains(point))
            {
                return _regions[i];
            }
        }

        return null;
    }

    private void SetHoveredKey(string? key, HitRegion? region)
    {
        if (key == _hoveredKey)
        {
            return;
        }

        _hoveredKey = key;
        if (region is not null)
        {
            switch (region.HoverKind)
            {
                case HoverKind.MainMenu:
                    _controller.SelectMainMenu(region.HoverIndex);
                    break;
                case HoverKind.Level:
                    _controller.SelectLevel(region.HoverIndex);
                    break;
                case HoverKind.Skin:
                    _controller.SelectSkin(region.HoverIndex);
                    break;
                default:
                    break;
            }
        }

        Cursor = key is null
            ? Cursor.Default
            : new Cursor(region is { Command: not GameCommand.None } ? StandardCursorType.Hand : StandardCursorType.Arrow);
        InvalidateVisual();
    }
}
