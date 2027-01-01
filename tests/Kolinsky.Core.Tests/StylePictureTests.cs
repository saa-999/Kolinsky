using System.Buffers.Binary;
using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class StylePictureTests
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "styles");

    public static TheoryData<string> KeysWithPicture()
    {
        var keys = new TheoryData<string>();
        foreach (var p in StylePresets.All.Where(p => p.Key != StylePresets.NoneKey)) keys.Add(p.Key);
        return keys;
    }

    [Theory]
    [MemberData(nameof(KeysWithPicture))]
    public void Every_style_has_a_picture_of_the_same_size(string key)
    {
        var png = File.ReadAllBytes(Path.Combine(Folder, key + ".png"));

        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
        Assert.Equal(216, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(180, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)));
    }

    [Fact]
    public void Every_picture_belongs_to_a_style() =>
        Assert.All(Directory.GetFiles(Folder, "*.png"),
            file => Assert.Contains(StylePresets.All, p => p.Key == Path.GetFileNameWithoutExtension(file)));
}
