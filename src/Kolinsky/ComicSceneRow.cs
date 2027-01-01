using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media.Imaging;
using Kolinsky.Core;
using Kolinsky.Localization;

namespace Kolinsky;

/// <summary>One scene in the comic window's list.</summary>
public sealed class ComicSceneRow(string caption, string description) : INotifyPropertyChanged
{
    private string _caption = caption;
    private string _description = description;
    private int _number;
    private BitmapImage? _picture;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Caption
    {
        get => _caption;
        set { _caption = value; Changed(); Changed(nameof(CaptionDirection)); }
    }

    public string Description
    {
        get => _description;
        set { _description = value; Changed(); Changed(nameof(DescriptionDirection)); }
    }

    public int Number
    {
        get => _number;
        set { _number = value; Changed(); }
    }

    /// <summary>Kept in memory, so the comic stays whole when its images are deleted from the history.</summary>
    public BitmapImage? Picture
    {
        get => _picture;
        set { _picture = value; Changed(); Changed(nameof(HasPicture)); }
    }

    public bool HasPicture => _picture != null;

    public FlowDirection CaptionDirection => DirectionOf(_caption);
    public FlowDirection DescriptionDirection => DirectionOf(_description);

    public static FlowDirection DirectionOf(string text) =>
        !text.Any(char.IsLetter) ? Loc.Instance.FlowDirection
            : TextDirection.IsRightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
