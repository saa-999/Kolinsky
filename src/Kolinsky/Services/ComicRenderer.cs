using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Kolinsky.Core;

namespace Kolinsky.Services;

/// <param name="Picture">Null while the scene has no picture yet: its number is drawn instead.</param>
public sealed record ComicScene(string Caption, BitmapSource? Picture);

/// <summary>Draws the scenes as one comic page.</summary>
public static class ComicRenderer
{
    private const double CaptionSize = 27;
    private const double TitleSize = 54;
    private const double CaptionPadding = 18;
    private const double Line = 5;

    // A printed comic, so its colors don't follow the app's dark theme.
    private static readonly Brush Paper = Frozen("#FFFFFF");
    private static readonly Brush Ink = Frozen("#16171A");
    private static readonly Brush CaptionPaper = Frozen("#FFF4D1");
    private static readonly Brush NoPicture = Frozen("#E4E6EA");
    private static readonly Brush NoPictureText = Frozen("#9AA0A9");

    public static BitmapSource Render(string title, IReadOnlyList<ComicScene> scenes)
    {
        title = title.Trim();
        var rightToLeft = TextDirection.IsRightToLeft(title + " " + string.Join(" ", scenes.Select(s => s.Caption)));
        var titleText = title.Length == 0 ? null
            : Text(title, TitleSize, FontWeights.Bold, Ink, ComicLayout.PageWidth - 2 * ComicLayout.Margin, TextAlignment.Center);

        var page = ComicLayout.Arrange(scenes.Count, rightToLeft, titleText?.Height ?? 0,
            (index, width) => CaptionText(scenes[index].Caption, width) is { } text ? text.Height + 2 * CaptionPadding : 0);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Paper, null, new Rect(0, 0, page.Width, page.Height));
            if (titleText != null) dc.DrawText(titleText, new Point(ComicLayout.Margin, ComicLayout.Margin));

            for (var i = 0; i < scenes.Count; i++)
            {
                var panel = page.Panels[i];
                DrawPicture(dc, scenes[i].Picture, ToRect(panel.Picture), i + 1);

                if (CaptionText(scenes[i].Caption, panel.Caption.Width) is { } caption)
                {
                    dc.DrawRectangle(CaptionPaper, null, ToRect(panel.Caption));
                    dc.DrawText(caption, new Point(panel.Caption.X + CaptionPadding, panel.Caption.Y + CaptionPadding));
                    dc.DrawRectangle(Ink, null, new Rect(panel.Caption.X, panel.Caption.Y - Line / 2, panel.Caption.Width, Line));
                }
                else if (panel.Caption.Height > 0)
                {
                    // The scene beside this one has text: fill the same space instead of leaving a hole.
                    dc.DrawRectangle(CaptionPaper, null, ToRect(panel.Caption));
                }
                dc.DrawRectangle(null, new Pen(Ink, Line), ToRect(panel.Frame));
            }
        }

        var bitmap = new RenderTargetBitmap((int)page.Width, (int)page.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        // Without transparency: some programs show a pasted image black otherwise.
        var opaque = new FormatConvertedBitmap(bitmap, PixelFormats.Bgr24, null, 0);
        opaque.Freeze();
        return opaque;
    }

    private static void DrawPicture(DrawingContext dc, BitmapSource? picture, Rect place, int number)
    {
        if (picture == null)
        {
            dc.DrawRectangle(NoPicture, null, place);
            var text = Text(number.ToString(CultureInfo.InvariantCulture), 120, FontWeights.Bold, NoPictureText, place.Width, TextAlignment.Center);
            dc.DrawText(text, new Point(place.X, place.Y + (place.Height - text.Height) / 2));
            return;
        }
        // A scene can change shape after its picture was made, when scenes are added or removed.
        // Fill the place and cut what is left over, keeping the top, where faces usually are.
        dc.PushClip(new RectangleGeometry(place));
        var scale = Math.Max(place.Width / picture.PixelWidth, place.Height / picture.PixelHeight);
        var (width, height) = (picture.PixelWidth * scale, picture.PixelHeight * scale);
        dc.DrawImage(picture, new Rect(place.X - (width - place.Width) / 2, place.Y - (height - place.Height) / 4, width, height));
        dc.Pop();
    }

    private static FormattedText? CaptionText(string caption, double panelWidth) =>
        string.IsNullOrWhiteSpace(caption) ? null
            : Text(caption.Trim(), CaptionSize, FontWeights.SemiBold, Ink, panelWidth - 2 * CaptionPadding, TextAlignment.Left);

    private static FormattedText Text(string text, double size, FontWeight weight, Brush brush, double width, TextAlignment align) =>
        new(text, CultureInfo.InvariantCulture,
            TextDirection.IsRightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal), size, brush, 1)
        {
            MaxTextWidth = width,
            TextAlignment = align, // "Left" means the start of the line, which is the right side in Arabic
        };

    private static Rect ToRect(ComicRect r) => new(r.X, r.Y, r.Width, r.Height);

    private static Brush Frozen(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
