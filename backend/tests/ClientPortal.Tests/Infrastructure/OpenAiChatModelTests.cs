using ClientPortal.Infrastructure.Ai;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

public class OpenAiChatModelTests
{
    [Fact]
    public void Extracts_content_delta_from_a_data_line()
    {
        var line = "data: {\"choices\":[{\"delta\":{\"content\":\"Hello\"}}]}";
        Assert.Equal("Hello", OpenAiChatModel.ExtractStreamDelta(line));
    }

    [Theory]
    [InlineData("data: [DONE]")]
    [InlineData("")]
    [InlineData(": keep-alive comment")]
    [InlineData("data: {\"choices\":[{\"delta\":{}}]}")] // role-only / no content
    [InlineData("data: {\"choices\":[]}")]
    public void Returns_null_for_lines_without_a_content_delta(string line)
    {
        Assert.Null(OpenAiChatModel.ExtractStreamDelta(line));
    }

    [Fact]
    public void Returns_null_for_malformed_json()
    {
        Assert.Null(OpenAiChatModel.ExtractStreamDelta("data: {not json"));
    }
}
