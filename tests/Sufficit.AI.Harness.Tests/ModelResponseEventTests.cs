namespace Sufficit.AI.Harness.Tests;

public sealed class ModelResponseEventTests
{
    [Fact]
    public void TextAndToolCallsKeepArrivalOrderAndRawArguments()
    {
        ModelResponseEvent[] events =
        [
            new ModelTextDelta("I can "),
            new ModelTextDelta("inspect it."),
            new ModelToolCall("inspect", "{\"id\":", "call-7"),
            new ModelResponseError("Stream ended early"),
        ];

        Assert.Collection(events,
            evt => Assert.Equal("I can ", Assert.IsType<ModelTextDelta>(evt).Text),
            evt => Assert.Equal("inspect it.", Assert.IsType<ModelTextDelta>(evt).Text),
            evt => Assert.Equal(new ModelToolCall("inspect", "{\"id\":", "call-7"), evt),
            evt => Assert.Equal("Stream ended early", Assert.IsType<ModelResponseError>(evt).Message));
    }
}
