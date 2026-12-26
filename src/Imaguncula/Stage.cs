// Licensed under the Apache License 2.0.
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Imaguncula;

/// <summary>The large picture: before and after with a line to drag between them, or the whole picture with the frame of a crop.
/// The arrow keys move the line or the frame, and Shift with them changes the frame's size.</summary>
internal sealed class Stage : FrameworkElement
{
    private const double Grip = 9, Smallest = 0.03;
    private static readonly Brush Shade = Frozen(Color.FromArgb(0x94, 12, 16, 24)), TagBack = Frozen(Color.FromArgb(0xCC, 15, 20, 30));
    private static readonly Pen Dark = new(Frozen(Color.FromArgb(0x8C, 20, 28, 40)), 1);

    private BitmapSource? _before, _after;
    private Crop? _frame;
    private double _split = 0.5;
    private (int X, int Y) _hold;      // which sides of the frame the pointer holds: -1, 0 or 1 each way; 0,0 moves it
    private Point _from;
    private Crop? _was;

    public Stage()
    {
        Focusable = true;
        FocusVisualStyle = null;
        ClipToBounds = true;
    }

    public string LeftTag { get; set; } = "";
    public string RightTag { get; set; } = "";

    /// <summary>Width by height of the frame, in the picture's own pixels. Null for a free shape.</summary>
    public double? Ratio { get; set; }

    /// <summary>The user moved the frame or changed its size.</summary>
    public event Action<Crop>? FrameMoved;

    /// <summary>Before and after; without <paramref name="after"/> the picture stands alone.</summary>
    public void Compare(BitmapSource? before, BitmapSource? after) => Set(before, after, null);

    public void Cut(BitmapSource whole, Crop frame) => Set(whole, null, frame);

    private void Set(BitmapSource? before, BitmapSource? after, Crop? frame)
    {
        (_before, _after, _frame) = (before, after, frame);
        Cursor = frame is null && after is not null ? Cursors.SizeWE : null;
        InvalidateVisual();
    }

    private Rect Place()
    {
        double k = Math.Max(0, Math.Min(1, Math.Min((ActualWidth - 20) / _before!.PixelWidth, (ActualHeight - 20) / _before.PixelHeight)));
        double w = Math.Max(1, _before.PixelWidth * k), h = Math.Max(1, _before.PixelHeight * k);
        return new Rect((ActualWidth - w) / 2, (ActualHeight - h) / 2, w, h);
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        if (_before is null) return;
        Rect at = Place();
        dc.DrawImage(_before, at);
        if (_frame is { } f)
        {
            Rect r = In(at, f);
            dc.DrawGeometry(Shade, null, new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(at), new RectangleGeometry(r)));
            dc.DrawRectangle(null, new Pen(Brushes.White, 2), r);
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if ((x, y) != (0, 0))
                        dc.DrawRectangle(Brushes.White, Dark, new Rect(r.Left + r.Width * (x + 1) / 2 - 4, r.Top + r.Height * (y + 1) / 2 - 4, 8, 8));
        }
        else if (_after is not null)
        {
            double x = at.Left + at.Width * _split;
            dc.PushClip(new RectangleGeometry(new Rect(new Point(x, at.Top), at.BottomRight)));
            dc.DrawImage(_after, at);
            dc.Pop();
            dc.DrawRectangle(Brushes.White, Dark, new Rect(x - 1.5, at.Top, 3, at.Height));
            var grip = new Rect(x - 14, at.Top + at.Height / 2 - 11, 28, 22);
            dc.DrawRectangle(Brushes.White, Dark, grip);
            dc.DrawGeometry(Brushes.Black, null, Geometry.Parse(FormattableString.Invariant($"M{x - 4},{grip.Top + 6} l-5,5 l5,5 z M{x + 4},{grip.Top + 6} l5,5 l-5,5 z")));
            DrawTag(dc, LeftTag, at, false);
            DrawTag(dc, RightTag, at, true);
        }
        if (IsKeyboardFocused) dc.DrawRectangle(null, new Pen((Brush)FindResource("RodaAccent"), 2), Rect.Inflate(at, 3, 3));
    }

    private void DrawTag(DrawingContext dc, string text, Rect at, bool right)
    {
        var words = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface((FontFamily)FindResource("SmallFont"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            12, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxTextWidth = Math.Max(40, at.Width * 0.46 - 16) };
        double w = words.Width + 16, h = words.Height + 8;
        var box = new Rect(right ? at.Right - w - 8 : at.Left + 8, at.Bottom - h - 8, w, h);
        dc.DrawRectangle(TagBack, null, box);
        dc.DrawText(words, new Point(box.Left + 8, box.Top + 4));
    }

    private static Rect In(Rect at, Crop f) => new(at.Left + f.X * at.Width, at.Top + f.Y * at.Height, f.Width * at.Width, f.Height * at.Height);

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        if (_before is null || (_frame is null && _after is null)) return;
        _from = e.GetPosition(this);
        if (_frame is { } f)
        {
            if (Held(_from, In(Place(), f)) is not { } hold) return;
            (_hold, _was) = (hold, f);
        }
        else MoveLine(_from.X);
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_before is null) return;
        Point now = e.GetPosition(this);
        if (!IsMouseCaptured)
        {
            if (_frame is { } f) Cursor = Held(now, In(Place(), f)) switch
            {
                null => null,
                (0, 0) => Cursors.SizeAll,
                (0, _) => Cursors.SizeNS,
                (_, 0) => Cursors.SizeWE,
                (int x, int y) => x == y ? Cursors.SizeNWSE : Cursors.SizeNESW,
            };
            return;
        }
        if (_frame is null || _was is null) { MoveLine(now.X); return; }
        Rect at = Place();
        Change(_was, (now.X - _from.X) / at.Width, (now.Y - _from.Y) / at.Height, _hold);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        _was = null;
        ReleaseMouseCapture();
    }

    private static (int, int)? Held(Point p, Rect r)
    {
        if (!Rect.Inflate(r, Grip, Grip).Contains(p)) return null;
        int x = p.X < r.Left + Grip ? -1 : p.X > r.Right - Grip ? 1 : 0, y = p.Y < r.Top + Grip ? -1 : p.Y > r.Bottom - Grip ? 1 : 0;
        return (x, y);
    }

    private void MoveLine(double x)
    {
        Rect at = Place();
        _split = Math.Clamp((x - at.Left) / at.Width, 0, 1);
        InvalidateVisual();
    }

    private void Change(Crop was, double dx, double dy, (int X, int Y) hold)
    {
        _frame = Moved(was, dx, dy, hold, Ratio is { } r ? r * _before!.PixelHeight / _before.PixelWidth : null);
        InvalidateVisual();
        FrameMoved?.Invoke(_frame);
    }

    /// <summary>The frame after a drag of (dx, dy). <paramref name="shape"/> is width by height in shares of the picture, null when free.</summary>
    internal static Crop Moved(Crop was, double dx, double dy, (int X, int Y) hold, double? shape)
    {
        if (hold == (0, 0))
            return was with { X = Math.Clamp(was.X + dx, 0, 1 - was.Width), Y = Math.Clamp(was.Y + dy, 0, 1 - was.Height) };

        // The side opposite the held one stays. Across a side that is not held, the middle stays.
        double left = was.X, top = was.Y, right = was.X + was.Width, bottom = was.Y + was.Height, midX = (left + right) / 2, midY = (top + bottom) / 2;
        double roomX = hold.X < 0 ? right : hold.X > 0 ? 1 - left : 2 * Math.Min(midX, 1 - midX);
        double roomY = hold.Y < 0 ? bottom : hold.Y > 0 ? 1 - top : 2 * Math.Min(midY, 1 - midY);
        double w = hold.X == 0 ? was.Width : Math.Max(Smallest, was.Width + dx * hold.X), h = hold.Y == 0 ? was.Height : Math.Max(Smallest, was.Height + dy * hold.Y);
        if (shape is { } s)
        {
            w = hold.X == 0 ? h * s : hold.Y == 0 ? w : Math.Max(w, h * s);
            w = Math.Min(w, Math.Min(roomX, roomY * s));
            h = w / s;
        }
        else (w, h) = (Math.Min(w, roomX), Math.Min(h, roomY));
        return new Crop(hold.X < 0 ? right - w : hold.X > 0 ? left : midX - w / 2, hold.Y < 0 ? bottom - h : hold.Y > 0 ? top : midY - h / 2, w, h);
    }

    /// <summary>The largest frame of a shape, in the middle.</summary>
    internal static Crop Largest(double ratio, double width, double height)
    {
        double s = ratio * height / width, w = Math.Min(1, s), h = w / s;
        return new Crop((1 - w) / 2, (1 - h) / 2, w, h);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        (int x, int y) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, -1), Key.Down => (0, 1), _ => (0, 0) };
        if ((x, y) == (0, 0) || _before is null) return;
        if (_frame is { } f) Change(f, x * 0.01, y * 0.01, e.KeyboardDevice.Modifiers == ModifierKeys.Shift ? (Math.Abs(x), Math.Abs(y)) : (0, 0));
        else if (_after is not null && x != 0)
        {
            _split = Math.Clamp(_split + x * 0.02, 0, 1);
            InvalidateVisual();
        }
        else return;
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) => InvalidateVisual();

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    private static SolidColorBrush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }
}
