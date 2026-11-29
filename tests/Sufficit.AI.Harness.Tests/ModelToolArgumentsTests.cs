using System.Text.Json;

namespace Sufficit.AI.Harness.Tests;

public sealed class ModelToolArgumentsTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" \r\n ")]
    [InlineData("{\"color\":")]
    [InlineData("{\"color\":\"blue\",}")]
    [InlineData("{}{}")]
    public void MalformedJsonLeavesTheValueUndefined(string raw)
    {
        var call = new ModelToolCall("set_color", raw, "call-7");

        Assert.Equal(ModelToolArgumentsStatus.InvalidJson, call.ReadArguments(out var value));
        Assert.Equal(JsonValueKind.Undefined, value.ValueKind);
        Assert.Equal(raw, call.Arguments);
    }

    [Theory]
    [InlineData("[]", JsonValueKind.Array)]
    [InlineData("null", JsonValueKind.Null)]
    [InlineData("42", JsonValueKind.Number)]
    [InlineData("\"blue\"", JsonValueKind.String)]
    [InlineData("true", JsonValueKind.True)]
    public void ValidNonObjectsKeepTheirType(string raw, JsonValueKind kind)
    {
        var call = new ModelToolCall("set_color", raw);

        Assert.Equal(ModelToolArgumentsStatus.NotObject, call.ReadArguments(out var value));
        Assert.Equal(kind, value.ValueKind);
        Assert.Equal(raw, value.GetRawText());
    }

    [Fact]
    public void ObjectsKeepValuesForHostValidation()
    {
        const string raw = " { \"color\": \"blue\", \"detail\": { \"level\": 2 } } ";
        var call = new ModelToolCall("set_color", raw);

        Assert.Equal(ModelToolArgumentsStatus.Object, call.ReadArguments(out var value));
        Assert.Equal("blue", value.GetProperty("color").GetString());
        Assert.Equal(2, value.GetProperty("detail").GetProperty("level").GetInt32());
        Assert.Equal(raw, call.Arguments);
    }
}
