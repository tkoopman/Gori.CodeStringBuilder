namespace Gori.CodeStringBuilder.Testing;

/// <summary>
/// Tests snapshot composition and transfer of pending blank-line requests.
/// </summary>
public class WriteBuilderTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteBuilder_Statements_NoExtraBlankBeforeClosingBrace(bool fullAuto)
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("__uncompressed_A = \"a\";").WriteLine("__uncompressed_B = \"b\";");
        var destination = CodeStringBuilder.CreateCSharpBuilder(fullAuto: fullAuto);
        _ = destination.WriteLine("static Sample()").WriteLine("{");

        CodeStringBuilder returned = destination.Write(source);
        _ = destination.WriteLine("}");

        string result = destination.ToString();
        output.WriteLine(result);
        Assert.Same(destination, returned);
        Assert.Equal("static Sample()\r\n{\r\n    __uncompressed_A = \"a\";\r\n    __uncompressed_B = \"b\";\r\n}\r\n", result, ignoreLineEndingDifferences: true);
        Assert.Equal(0, destination.Indents);
    }

    [Theory]
    [InlineData(IndentControl.Auto)]
    [InlineData(IndentControl.FullAuto)]
    [InlineData(IndentControl.BlankLineOnly)]
    [InlineData(IndentControl.None)]
    public void WriteBuilder_ExplicitTrailingBlankLines_Preserved(IndentControl mode)
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("A").WriteLine().WriteLine();
        var destination = new CodeStringBuilder { IndentControl = mode };

        _ = destination.Write(source).WriteLine("B");

        string result = destination.ToString();
        output.WriteLine(result);
        Assert.Equal("A\r\n\r\n\r\nB\r\n", result, ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteBuilder_NestedCode_PreservesRelativeIndentation(bool fullAuto)
    {
        var source = CodeStringBuilder.CreateCSharpBuilder();
        _ = source.WriteLine("if (ready)").WriteLine("{").WriteLine("Run();").WriteLine("}");
        var destination = CodeStringBuilder.CreateCSharpBuilder(fullAuto: fullAuto);
        _ = destination.WriteLine("static Sample()").WriteLine("{");

        _ = destination.Write(source).WriteLine("}");

        string result = destination.ToString();
        output.WriteLine(result);
        Assert.Equal("static Sample()\r\n{\r\n    if (ready)\r\n    {\r\n        Run();\r\n    }\r\n}\r\n", result, ignoreLineEndingDifferences: true);
        Assert.Equal(0, destination.Indents);
    }

    [Theory]
    [InlineData(false, "B", "A\r\n\r\nB\r\n")]
    [InlineData(true, "B", "A\r\n\r\nB\r\n")]
    [InlineData(false, "", "A\r\n\r\n")]
    [InlineData(true, "", "A\r\n\r\n")]
    [InlineData(false, "}", "A\r\n}\r\n")]
    [InlineData(true, "}", "A\r\n}\r\n")]
    [InlineData(false, "{", "A\r\n\r\n{\r\n")]
    [InlineData(true, "{", "A\r\n\r\n{\r\n")]
    public void WriteBuilder_PendingBlank_UsesDestinationRules(bool fullAuto, string nextLine, string expected)
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("A").ForceBlankLine();
        var destination = CodeStringBuilder.CreateCSharpBuilder(fullAuto: fullAuto);

        _ = destination.Write(source).WriteLine(nextLine);

        string result = destination.ToString();
        output.WriteLine(result);
        Assert.Equal(expected, result, ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void WriteBuilder_PendingBlank_NoTrailingBlankAndSourceUnchanged()
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("A").ForceBlankLine();
        var destination = new CodeStringBuilder();

        _ = destination.Write(source);

        Assert.Equal("A\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
        Assert.Equal("A\r\n", source.ToString(), ignoreLineEndingDifferences: true);
        _ = source.WriteLine("B");
        Assert.Equal("A\r\n\r\nB\r\n", source.ToString(), ignoreLineEndingDifferences: true);
        Assert.Equal("A\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
        _ = destination.WriteLine("C");
        Assert.Equal("A\r\n\r\nC\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WriteBuilder_ImplicitPendingBlank_Transferred(bool closingBrace)
    {
        var source = CodeStringBuilder.CreateCSharpBuilder();
        _ = closingBrace
            ? source.WriteLine("{").WriteLine("}")
            : source.WriteLine($"A{CodeStringBuilder.BlankLinePost}");
        var destination = new CodeStringBuilder();

        _ = destination.Write(source).WriteLine("B");

        string result = destination.ToString();
        output.WriteLine(result);
        Assert.Equal(closingBrace ? "{\r\n}\r\n\r\nB\r\n" : "A\r\n\r\nB\r\n", result, ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WriteBuilder_EmptySource_MergesPendingRequests(bool destinationPending, bool sourcePending)
    {
        var source = new CodeStringBuilder();
        var destination = new CodeStringBuilder();
        _ = destination.WriteLine("A");
        if (destinationPending)
        {
            _ = destination.ForceBlankLine();
        }

        if (sourcePending)
        {
            _ = source.ForceBlankLine();
        }

        _ = destination.Write(source);
        Assert.Equal("A\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
        _ = destination.WriteLine("B");

        Assert.Equal(destinationPending || sourcePending ? "A\r\n\r\nB\r\n" : "A\r\nB\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void WriteBuilder_BlankOnlySource_PreservesOneBlankLine()
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine();
        var destination = new CodeStringBuilder();
        _ = destination.WriteLine("A").ForceBlankLine().Write(source).WriteLine("B");

        Assert.Equal("A\r\n\r\nB\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void WriteBuilder_DestinationPendingBlank_PreservedBeforeContent()
    {
        var source = new CodeStringBuilder();
        _ = source.WriteLine("B").WriteLine("C");
        var destination = new CodeStringBuilder();
        _ = destination.WriteLine("A").ForceBlankLine().Write(source).WriteLine("D");

        Assert.Equal("A\r\n\r\nB\r\nC\r\nD\r\n", destination.ToString(), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void WriteBuilder_Self_CopiesSnapshotAndRetainsPendingBlank()
    {
        var builder = new CodeStringBuilder();
        _ = builder.WriteLine("A").ForceBlankLine().Write(builder).WriteLine("B");

        Assert.Equal("A\r\n\r\nA\r\n\r\nB\r\n", builder.ToString(), ignoreLineEndingDifferences: true);
    }
}
