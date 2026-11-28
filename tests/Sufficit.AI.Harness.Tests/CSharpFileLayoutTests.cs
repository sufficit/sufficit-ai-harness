namespace Sufficit.AI.Harness.Tests;

public sealed class CSharpFileLayoutTests
{
    [Fact]
    public void Repository_CSharp_files_follow_the_layout() =>
        Assert.Empty(CSharpFileLayout.InspectRepository(AppContext.BaseDirectory));

    [Theory]
    [InlineData("class First {} record Second;", 1)]
    [InlineData("class Outer { private class Inner {} }", 1)]
    [InlineData("partial class Outer { void Method() {} private record Inner; }", 1)]
    [InlineData("partial class Outer { private record Inner; }", 0)]
    [InlineData("partial class Outer { void Method() {} }", 0)]
    [InlineData("class Single { string text = \"class Another {}\"; } // class Third {}", 0)]
    [InlineData("class Single {} record struct Value;", 0)]
    public void Only_real_class_declarations_are_counted(string source, int expected) =>
        Assert.Equal(expected, CSharpFileLayout.Inspect("Sample.cs", source).Length);

    [Theory]
    [InlineData(400, false)]
    [InlineData(401, true)]
    public void The_limit_counts_physical_lines_including_an_unterminated_last_line(int lines, bool exceeds)
    {
        var source = string.Join("\r\n", Enumerable.Repeat("// comment", lines));
        Assert.Equal(exceeds, CSharpFileLayout.Inspect("Sample.cs", source).Length == 1);
    }
}
