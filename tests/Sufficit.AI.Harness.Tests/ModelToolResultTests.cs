using System.Text.Json;
using Xunit;

namespace Sufficit.AI.Harness.Tests;

public sealed class ModelToolResultTests
{
    [Theory]
    [InlineData(ModelToolOutcome.Succeeded)]
    [InlineData(ModelToolOutcome.Rejected)]
    [InlineData(ModelToolOutcome.Unknown)]
    public void KeepsProviderCorrelationAndOwnsPayload(ModelToolOutcome outcome)
    {
        var call = new ModelToolCall("read", "{}", "call-example");
        ModelToolResult result;
        using (var document = JsonDocument.Parse("""{"value":850}"""))
            result = new ModelToolResult(call.CallId!, outcome, document.RootElement);

        Assert.Equal(call.CallId, result.CallId);
        Assert.Equal(outcome, result.Outcome);
        Assert.Equal(850, result.Payload.GetProperty("value").GetInt32());
    }

    [Fact]
    public void RejectsMissingCorrelationOrPayload()
    {
        var payload = JsonSerializer.SerializeToElement("data");
        Assert.Throws<ArgumentException>(() => new ModelToolResult(" ", ModelToolOutcome.Succeeded, payload));
        Assert.Throws<ArgumentException>(() => new ModelToolResult("id", ModelToolOutcome.Succeeded, default));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ModelToolResult("id", (ModelToolOutcome)99, payload));
    }
}
