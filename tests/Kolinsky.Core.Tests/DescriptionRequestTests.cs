using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class DescriptionRequestTests
{
    [Fact]
    public void Keeps_the_arabic_idea_as_it_was_written()
    {
        var text = DescriptionRequest.For("  قطة تشرب شاي في المدينة  ");
        Assert.True(text.EndsWith("Idea: قطة تشرب شاي في المدينة", StringComparison.Ordinal));
        Assert.True(text.Contains("in English", StringComparison.Ordinal));
    }

    [Fact]
    public void Ideas_with_braces_or_several_lines_are_kept()
    {
        var text = DescriptionRequest.For("a {red} fox\nin snow");
        Assert.True(text.EndsWith("Idea: a {red} fox\r\nin snow", StringComparison.Ordinal));
    }

    [Fact]
    public void An_empty_idea_is_refused()
    {
        Assert.Throws<ArgumentException>(() => DescriptionRequest.For("  \n "));
    }
}
