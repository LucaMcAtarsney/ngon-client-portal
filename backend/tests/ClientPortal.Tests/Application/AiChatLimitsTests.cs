using ClientPortal.Application.Ai;
using Xunit;

namespace ClientPortal.Tests.Application;

public class AiChatLimitsTests
{
    private static ChatMessage Msg(int length) => new("user", new string('a', length));

    [Fact]
    public void Rejects_an_empty_conversation()
    {
        Assert.NotNull(AiChatLimits.Validate(new List<ChatMessage>()));
        Assert.NotNull(AiChatLimits.Validate(null));
    }

    [Fact]
    public void Rejects_too_many_messages()
    {
        var messages = Enumerable.Range(0, AiChatLimits.MaxMessages + 1).Select(_ => Msg(1)).ToList();
        Assert.NotNull(AiChatLimits.Validate(messages));
    }

    [Fact]
    public void Rejects_an_oversized_single_message()
    {
        var result = AiChatLimits.Validate(new[] { Msg(AiChatLimits.MaxMessageChars + 1) });
        Assert.NotNull(result);
    }

    [Fact]
    public void Rejects_an_oversized_conversation_total()
    {
        // Several messages each within the per-message cap but over the total.
        var each = AiChatLimits.MaxMessageChars;
        var count = (AiChatLimits.MaxTotalChars / each) + 2;
        var messages = Enumerable.Range(0, count).Select(_ => Msg(each)).ToList();
        Assert.NotNull(AiChatLimits.Validate(messages));
    }

    [Fact]
    public void Accepts_a_normal_conversation()
    {
        var messages = new[] { Msg(50), new ChatMessage("assistant", "hi"), Msg(80) };
        Assert.Null(AiChatLimits.Validate(messages));
    }
}
