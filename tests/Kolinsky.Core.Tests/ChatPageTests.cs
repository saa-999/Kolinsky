using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class ChatPageTests
{
    [Fact]
    public void The_chat_page_itself_stays_in_the_app()
    {
        Assert.Equal(ChatLinkAction.Stay, ChatPage.ForNavigation(ChatPage.Url, userInitiated: false));
    }

    [Theory]
    [InlineData("https://perchance.org/ai-chat", true, ChatLinkAction.Stay)]
    [InlineData("https://abc123.perchance.org/ai-chat", false, ChatLinkAction.Stay)]
    [InlineData("https://example.com/", true, ChatLinkAction.OpenOutside)]
    [InlineData("http://example.com/", true, ChatLinkAction.OpenOutside)]
    [InlineData("https://notperchance.org/", true, ChatLinkAction.OpenOutside)]
    [InlineData("https://perchance.org.evil.example/", false, ChatLinkAction.Block)]
    [InlineData("https://example.com/", false, ChatLinkAction.Block)]
    [InlineData("http://perchance.org/ai-chat", false, ChatLinkAction.Block)]
    public void Only_perchance_pages_load_in_the_chat_view(string url, bool clicked, ChatLinkAction expected)
    {
        Assert.Equal(expected, ChatPage.ForNavigation(url, clicked));
    }

    [Theory]
    [InlineData("https://example.com/", true, ChatLinkAction.OpenOutside)]
    [InlineData("https://perchance.org/ai-chat", true, ChatLinkAction.OpenOutside)]
    [InlineData("https://example.com/", false, ChatLinkAction.Block)]
    [InlineData("about:blank", true, ChatLinkAction.Block)]
    public void New_windows_need_a_click_and_open_outside(string url, bool clicked, ChatLinkAction expected)
    {
        Assert.Equal(expected, ChatPage.ForNewWindow(url, clicked));
    }

    [Theory]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("ms-settings:privacy")]
    [InlineData("javascript:alert(1)")]
    [InlineData("\\\\server\\share\\run.exe")]
    [InlineData("not a url")]
    [InlineData("")]
    [InlineData(null)]
    public void Anything_that_is_not_a_web_page_is_blocked(string? url)
    {
        Assert.Equal(ChatLinkAction.Block, ChatPage.ForNavigation(url, userInitiated: true));
        Assert.Equal(ChatLinkAction.Block, ChatPage.ForNewWindow(url, userInitiated: true));
    }
}
