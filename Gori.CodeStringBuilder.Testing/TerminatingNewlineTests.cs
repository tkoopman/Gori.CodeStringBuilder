namespace Gori.CodeStringBuilder.Testing;

/// <summary>
/// Tests configurable newline suppression across all writing modes.
/// </summary>
public class TerminatingNewlineTests
{
    public static TheoryData<IndentControl, bool, string?, string> LineCases
    {
        get
        {
            var cases = new TheoryData<IndentControl, bool, string?, string>();
            foreach (IndentControl mode in Enum.GetValues<IndentControl>())
            {
                foreach (bool suppress in new[] { false, true })
                {
                    cases.Add(mode, suppress, null, "\r\n");
                    cases.Add(mode, suppress, "", "\r\n");
                    cases.Add(mode, suppress, "A", "A\r\n");
                    foreach (string newline in new[] { "\n", "\r\n" })
                    {
                        cases.Add(mode, suppress, "A" + newline, suppress ? "A\r\n" : "A\r\n\r\n");
                        cases.Add(mode, suppress, "A" + newline + newline, suppress ? "A\r\n\r\n" : "A\r\n\r\n\r\n");
                        cases.Add(mode, suppress, newline, suppress ? "\r\n" : "\r\n\r\n");
                        cases.Add(mode, suppress, "A  " + newline, suppress ? "A  \r\n" : "A  \r\n\r\n");
                        cases.Add(mode, suppress, "A" + newline + "B" + newline, suppress ? "A\r\nB\r\n" : "A\r\nB\r\n\r\n");
                    }
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(LineCases))]
    public void WriteLine_SuppressionSetting_AppliesInEveryMode(IndentControl mode, bool suppress, string? text, string expected)
    {
        var builder = new CodeStringBuilder { IndentControl = mode, SuppressTerminatingNewline = suppress };
        _ = builder.WriteLine(text);

        Assert.Equal(expected, builder.ToString(), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void SuppressTerminatingNewline_DefaultEnabledIncludingCSharpPreset()
    {
        Assert.True(new CodeStringBuilder().SuppressTerminatingNewline);
        Assert.True(CodeStringBuilder.CreateCSharpBuilder().SuppressTerminatingNewline);
    }

    [Theory]
    [InlineData(IndentControl.Auto, false)]
    [InlineData(IndentControl.Auto, true)]
    [InlineData(IndentControl.FullAuto, false)]
    [InlineData(IndentControl.FullAuto, true)]
    [InlineData(IndentControl.BlankLineOnly, false)]
    [InlineData(IndentControl.BlankLineOnly, true)]
    [InlineData(IndentControl.None, false)]
    [InlineData(IndentControl.None, true)]
    public void WriteLine_VariableGeneratedNewline_UsesSetting(IndentControl mode, bool suppress)
    {
        var builder = new CodeStringBuilder { SuppressTerminatingNewline = suppress };
        _ = builder.WriteLine("${code}", new Dictionary<string, string> { ["code"] = "A\n" }, mode);

        Assert.Equal(suppress ? "A\r\n" : "A\r\n\r\n", builder.ToString(), ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(IndentControl.Auto, false)]
    [InlineData(IndentControl.Auto, true)]
    [InlineData(IndentControl.FullAuto, false)]
    [InlineData(IndentControl.FullAuto, true)]
    [InlineData(IndentControl.BlankLineOnly, false)]
    [InlineData(IndentControl.BlankLineOnly, true)]
    [InlineData(IndentControl.None, false)]
    [InlineData(IndentControl.None, true)]
    public void Write_Builder_AlwaysSuppressesExactlyOneNewline(IndentControl mode, bool suppress)
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("A").WriteLine();
        var destination = new CodeStringBuilder { IndentControl = mode, SuppressTerminatingNewline = suppress };
        _ = destination.Write(source).WriteLine("B");

        Assert.Equal("A\r\n\r\nB\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Write_Builder_PendingBlankRetainedWithEitherSetting(bool suppress)
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("A").ForceBlankLine();
        var destination = new CodeStringBuilder { SuppressTerminatingNewline = suppress };
        _ = destination.Write(source).WriteLine("B");

        Assert.Equal("A\r\n\r\nB\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(IndentControl.Auto)]
    [InlineData(IndentControl.FullAuto)]
    public void WriteLine_TerminatedControlCharsAndBraces_UpdateFormatting(IndentControl mode)
    {
        var builder = new CodeStringBuilder
        {
            IndentControl = mode,
            ForceIndentOn = '{',
            ForceIndentOff = '}',
            ForceBlankLineAfterOff = true
        };
        _ = builder.WriteLine("{\n").WriteLine($"A{CodeStringBuilder.BlankLinePost}\r\n").WriteLine("}\n").WriteLine("B\n");

        Assert.Equal("{\r\n    A\r\n}\r\n\r\nB\r\n", builder.ToString(), ignoreLineEndingDifferences: true);
        Assert.Equal(0, builder.Indents);
    }

    [Fact]
    public void WriteLineIf_UsesSuppressionAndDoesNotEvaluateSkippedFactory()
    {
        var builder = new CodeStringBuilder();
        _ = builder.WriteLineIf(true, "A\n").WriteLineIf(true, () => "B\r\n");
        _ = builder.WriteLineIf(false, () => throw new InvalidOperationException());

        Assert.Equal("A\r\nB\r\n", builder.ToString(), ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(IndentControl.Auto)]
    [InlineData(IndentControl.FullAuto)]
    [InlineData(IndentControl.BlankLineOnly)]
    public void WriteLine_NewlineOnly_AbsorbsPendingBlank(IndentControl mode)
    {
        var builder = new CodeStringBuilder { IndentControl = mode };
        _ = builder.WriteLine("A").ForceBlankLine().WriteLine("\n").WriteLine("B");

        Assert.Equal("A\r\n\r\nB\r\n", builder.ToString(), ignoreLineEndingDifferences: true);
    }
}
