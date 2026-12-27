using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class DescriptionRequestTests
{
    [Fact]
    public void Keeps_the_arabic_idea_as_it_was_written()
    {
        var text = DescriptionRequest.For("  قطة تشرب شاي في المدينة  ");
        Assert.EndsWith("Idea: قطة تشرب شاي في المدينة", text);
        Assert.Contains("in English", text);
    }

    [Fact]
    public void Ideas_with_braces_or_several_lines_are_kept()
    {
        var text = DescriptionRequest.For("a {red} fox\nin snow");
        Assert.EndsWith("Idea: a {red} fox\r\nin snow", text);
    }

    [Fact]
    public void An_empty_idea_is_refused()
    {
        Assert.Throws<ArgumentException>(() => DescriptionRequest.For("  \n "));
    }
}
