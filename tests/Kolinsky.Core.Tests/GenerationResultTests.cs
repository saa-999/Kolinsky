using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class GenerationResultTests
{
    [Fact]
    public void Reads_a_good_message()
    {
        var json = """{"api":"perchance-image-api","result":{"id":"r1","ok":true,"url":"https://user.uploads.dev/file/abc.jpeg","seed":42}}""";
        var r = GenerationResult.TryParseMessage(json);
        Assert.NotNull(r);
        Assert.True(r!.Ok);
        Assert.Equal("r1", r.Id);
        Assert.Equal(42, r.Seed);
        Assert.Equal("https://user.uploads.dev/file/abc.jpeg", r.Url);
    }

    [Fact]
    public void Reads_a_failure()
    {
        var json = """{"api":"perchance-image-api","result":{"id":"r1","ok":false,"error":"timeout"}}""";
        var r = GenerationResult.TryParseMessage(json);
        Assert.False(r!.Ok);
        Assert.Equal("timeout", r.Error);
    }

    [Fact]
    public void Reads_json_wrapped_in_a_string()
    {
        var inner = """{"api":"perchance-image-api","result":{"id":"r2","ok":true,"url":"https://user.uploads.dev/x.png"}}""";
        var wrapped = System.Text.Json.JsonSerializer.Serialize(inner);
        Assert.Equal("r2", GenerationResult.TryParseMessage(wrapped)!.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"api":"something-else","result":{"ok":true}}""")]
    [InlineData("""{"api":"perchance-image-api"}""")]
    [InlineData("[1,2,3]")]
    public void Ignores_other_messages(string json)
    {
        Assert.Null(GenerationResult.TryParseMessage(json));
    }

    [Fact]
    public void Seed_given_as_text_is_read()
    {
        var json = """{"api":"perchance-image-api","result":{"id":1,"ok":true,"seed":"99"}}""";
        var r = GenerationResult.TryParseMessage(json)!;
        Assert.Equal(99, r.Seed);
        Assert.Equal("1", r.Id);
    }
}
