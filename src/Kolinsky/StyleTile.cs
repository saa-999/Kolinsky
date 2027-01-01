using System.IO;
using System.Windows.Media.Imaging;

namespace Kolinsky;

/// <summary>One button in the style picker. The picture is Assets/styles/{key}.png; "No style" has none.</summary>
public sealed class StyleTile
{
    public StyleTile(string key, string name)
    {
        Key = key;
        Name = name;
        var file = Path.Combine(AppContext.BaseDirectory, "Assets", "styles", key + ".png");
        if (File.Exists(file)) Picture = ImageFiles.Load(file);
    }

    public string Key { get; }
    public string Name { get; }
    public BitmapImage? Picture { get; }
}
