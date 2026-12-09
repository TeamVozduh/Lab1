using System.Numerics;
using ClassLibrary.BooleanFunctions;
using Xunit;

namespace BooleanTests;

public sealed class LogicTests
{
    [Fact]
    public void Number11MatchesAssignment()
    {
        var f = TruthFunction.FromNumber(3, "11");
        Assert.Equal(new[] { true, true, false, true, false, false, false, false }, f.Values);
        Assert.Equal(new[] { "p", "q", "r" }, f.Variables);
        Assert.Equal("011", f.Word(3));
        Assert.Equal(9, f.BuildNormalForm(true).Literals);
        Assert.Equal(3, f.BuildNormalForm(true).Terms);
        Assert.Equal(15, f.BuildNormalForm(false).Literals);
        Assert.Equal(5, f.BuildNormalForm(false).Terms);
    }

    [Fact]
    public void EveryFunctionOfUpToThreeVariablesRoundTripsThroughBothNormalForms()
    {
        // Полный перебор 4 + 16 + 256 функций, а не только трёх встроенных примеров.
        for (int n = 1; n <= 3; n++)
            for (int number = 0; number < (1 << (1 << n)); number++)
            {
                var f = TruthFunction.FromNumber(n, number.ToString());
                foreach (bool dnf in new[] { true, false })
                {
                    var form = LogicParser.Parse(f.BuildNormalForm(dnf).Formula);
                    var restored = TruthFunction.FromParsed(form, f.Variables);
                    Assert.Equal(f.Values, restored.Values);
                }
            }
    }

    [Theory]
    [InlineData("!p", "not p")]
    [InlineData("p & q", "p and q")]
    [InlineData("p | q", "p or q")]
    [InlineData("p ^ q", "(p & !q) | (!p & q)")]
    [InlineData("p -> q", "!p | q")]
    [InlineData("p = q", "(p & q) | (!p & !q)")]
    [InlineData("p && q || !r", "(p ∧ q) ∨ ¬r")]
    [InlineData("(p | q) -> r", "!(p | q) | r")]
    public void OperationsExpandToBasis(string original, string expected)
    {
        Assert.True(TruthFunction.Compare(new(false, original), new(false, expected)).Equivalent);
        string basis = LogicParser.Parse(original).BasisFormula;
        Assert.DoesNotContain("→", basis); Assert.DoesNotContain("⊕", basis); Assert.DoesNotContain("≡", basis);
    }

    [Fact]
    public void ExtendedOperatorsAgreeWithIndependentBooleanOperations()
    {
        // Эталон использует обычные операции C#, не парсер и не переписывающие правила.
        foreach (bool p in new[] { false, true })
            foreach (bool q in new[] { false, true })
            {
                var values = new Dictionary<string, bool> { ["p"] = p, ["q"] = q };
                Assert.Equal(p ^ q, LogicParser.Parse("p ^ q").Evaluate(values));
                Assert.Equal(!p || q, LogicParser.Parse("p -> q").Evaluate(values));
                Assert.Equal(p == q, LogicParser.Parse("p = q").Evaluate(values));
            }
    }

    [Theory]
    [InlineData("p | q & r", "p | (q & r)")]
    [InlineData("!p & q", "(!p) & q")]
    [InlineData("p -> q -> r", "p -> (q -> r)")]
    [InlineData("p ^ q | r", "(p ^ q) | r")]
    [InlineData("p = q -> r", "p = (q -> r)")]
    [InlineData("!!p", "p")]
    public void PrioritiesAndAssociativityAreExplicit(string a, string b) =>
        Assert.True(TruthFunction.Compare(new(false, a), new(false, b)).Equivalent);

    [Fact]
    public void ReversePolishNotationPreservesPrecedence() =>
        Assert.Equal("p q r ∧ ∨", LogicParser.Parse("p | q & r").RpnText);

    [Fact]
    public void CarsharingConditionIsEquivalentOnEveryAssignment()
    {
        var result = TruthFunction.Compare(new(false, "p & q & !r"), new(false, "!(!p | !q | r)"));
        Assert.True(result.Equivalent); Assert.Null(result.CounterWord);
        for (int t = 0; t < 8; t++)
            Assert.Equal((t & 4) != 0 && (t & 2) != 0 && (t & 1) == 0, result.Left.Values[t]);
        Assert.Equal(new BigInteger(64), result.Left.Number);
    }

    [Fact]
    public void RequiredComparisonUsesUnionOfVariableNames()
    {
        var result = TruthFunction.Compare(new(false, "(p & q) | (p & !q)"), new(false, "p"));
        Assert.True(result.Equivalent); Assert.Equal(4, result.Left.RowCount);
        Assert.Equal(new[] { "p", "q" }, result.Right.Variables);
    }

    [Fact]
    public void FirstCounterWordUsesIncreasingRowOrder()
    {
        var result = TruthFunction.Compare(new(false, "p | q"), new(false, "p & q"));
        Assert.False(result.Equivalent); Assert.Equal("01", result.CounterWord);
        Assert.Equal(1, result.CounterIndex); Assert.True(result.LeftValue); Assert.False(result.RightValue);
    }

    [Fact]
    public void DifferentVariableNamesDoNotCompareAsIfTheyWereTheSame()
    {
        var result = TruthFunction.Compare(new(false, "p"), new(false, "q"));
        Assert.False(result.Equivalent); Assert.Equal("01", result.CounterWord);
    }

    [Theory]
    [InlineData("true", "1")]
    [InlineData("false", "0")]
    [InlineData("p | !p", "1")]
    [InlineData("p & !p", "0")]
    public void ConstantsAndEmptyNormalFormFamiliesWork(string expression, string expected)
    {
        var f = TruthFunction.FromFormula(expression);
        Assert.Equal(expected, f.BuildNormalForm(true).Formula);
        Assert.Equal(expected, f.BuildNormalForm(false).Formula);
        Assert.Equal(0, f.BuildNormalForm(true).Literals);
    }

    [Fact]
    public void FunctionNumbersAreNotLimitedToMachineIntegers()
    {
        var number = (BigInteger.One << 127) + 1;
        var f = TruthFunction.FromNumber(7, number.ToString());
        Assert.Equal(number, f.Number); Assert.True(f.Values[0]); Assert.True(f.Values[127]);
        Assert.Equal(2, f.Values.Count(x => x));
    }

    [Fact]
    public void MaximumSupportedVariableCountWorks()
    {
        var f = TruthFunction.FromNumber(10, ((BigInteger.One << 1024) - 1).ToString());
        Assert.Equal(1024, f.RowCount); Assert.All(f.Values, Assert.True);
    }

    [Theory]
    [InlineData(0, "0")][InlineData(11, "0")][InlineData(1, "4")]
    [InlineData(3, "256")][InlineData(3, "-1")][InlineData(3, "1.5")][InlineData(3, "")]
    public void InvalidNumbersAndVariableCountsAreRejected(int n, string text) =>
        Assert.Throws<LogicException>(() => TruthFunction.FromNumber(n, text));

    [Theory]
    [InlineData("")][InlineData("p &")][InlineData("(p")][InlineData("p)")]
    [InlineData("p q")][InlineData("()")][InlineData("p !q")][InlineData("p + q")]
    [InlineData("p - q")][InlineData("2")][InlineData("p & | q")][InlineData("p(q)")]
    public void InvalidSyntaxHasRussianDiagnostic(string text)
    {
        var error = Assert.Throws<LogicException>(() => LogicParser.Parse(text));
        Assert.Matches("[А-Яа-я]", error.Message);
    }

    [Fact]
    public void ResourceLimitsRejectUnboundedInput()
    {
        Assert.Throws<LogicException>(() => LogicParser.Parse(new string('!', 4097) + "p"));
        Assert.Throws<LogicException>(() => LogicParser.Parse(string.Join(" & ", Enumerable.Range(0, 11).Select(i => "v" + i))));
        Assert.Throws<LogicException>(() => LogicParser.Parse(string.Join(" = ", Enumerable.Repeat("p", 20))));
    }

    [Fact]
    public void NumberAndFormulaCanBeComparedOnExplicitVariables()
    {
        Assert.True(TruthFunction.Compare(new(true, "11"), new(false, "(!p & !q) | (!p & r)"), 3).Equivalent);
        Assert.False(TruthFunction.Compare(new(true, "11"), new(true, "12"), 3).Equivalent);
        Assert.Throws<LogicException>(() => TruthFunction.Compare(new(true, "11"), new(false, "z"), 3));
    }

    [Fact]
    public void VariableNamesAreCaseSensitiveAndKeepWholeIdentifiers()
    {
        var parsed = LogicParser.Parse("carAvailable & User_2 & p & P");
        Assert.Equal(new[] { "P", "User_2", "carAvailable", "p" }, parsed.Variables);
        Assert.Throws<LogicException>(() => parsed.Evaluate(new Dictionary<string, bool>()));
    }
}
