using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class GenerationOptionsTests
{
    [Fact]
    public void Empty_prompt_is_rejected()
    {
        var o = new GenerationOptions { Prompt = "   " };
        Assert.Contains("prompt_required", o.Validate());
    }

    [Fact]
    public void Default_options_with_prompt_are_valid()
    {
        var o = new GenerationOptions { Prompt = "a cat" };
        Assert.Empty(o.Validate());
    }

    [Theory]
    [InlineData("1024x1024")]
    [InlineData("")]
    public void Unknown_resolution_is_rejected(string res)
    {
        var o = new GenerationOptions { Prompt = "a cat", Resolution = res };
        Assert.Contains("bad_resolution", o.Validate());
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(31)]
    [InlineData(double.NaN)]
    public void Guidance_out_of_range_is_rejected(double g)
    {
        var o = new GenerationOptions { Prompt = "a cat", GuidanceScale = g };
        Assert.Contains("bad_guidance", o.Validate());
    }

    [Fact]
    public void Query_has_json_format_and_id_and_escapes_text()
    {
        var o = new GenerationOptions
        {
            Prompt = "a cat & a dog = friends",
            Resolution = "768x768",
            GuidanceScale = 9,
            Seed = 7,
            RemoveBackground = true,
        };
        var q = o.ToQueryString("abc123");

        Assert.Contains("prompt=a%20cat%20%26%20a%20dog%20%3D%20friends", q);
        Assert.Contains("format=json", q);
        Assert.Contains("id=abc123", q);
        Assert.Contains("resolution=768x768", q);
        Assert.Contains("guidanceScale=9", q);
        Assert.Contains("seed=7", q);
        Assert.Contains("removeBackground=true", q);
    }

    [Fact]
    public void Seed_and_background_are_left_out_when_not_set()
    {
        var o = new GenerationOptions { Prompt = "x" };
        var keys = o.ToQueryParameters("id1").Select(p => p.Key).ToList();
        Assert.DoesNotContain("seed", keys);
        Assert.DoesNotContain("removeBackground", keys);
    }

    [Fact]
    public void Guidance_uses_dot_whatever_the_culture()
    {
        var old = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            var o = new GenerationOptions { Prompt = "x", GuidanceScale = 7.5 };
            Assert.Contains("guidanceScale=7.5", o.ToQueryString("id"));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = old;
        }
    }

    [Fact]
    public void Page_uri_points_at_the_image_page()
    {
        var uri = new GenerationOptions { Prompt = "x" }.ToPageUri("id");
        Assert.Equal("perchance.org", uri.Host);
        Assert.Equal("/perchance-ai-api", uri.AbsolutePath);
    }

    [Fact]
    public void Style_is_added_to_the_prompt()
    {
        var o = new GenerationOptions { Prompt = "a castle.", StyleKey = "pixel" };
        Assert.StartsWith("a castle, pixel art", o.EffectivePrompt);
    }

    [Fact]
    public void No_style_keeps_prompt_as_is()
    {
        Assert.Equal("a castle", StylePresets.Apply("a castle", "none"));
        Assert.Equal("a castle", StylePresets.Apply("a castle", "unknown-key"));
    }
}
