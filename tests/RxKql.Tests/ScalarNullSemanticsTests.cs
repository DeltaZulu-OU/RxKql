using System.Reactive.Kql;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RxKql.Tests;

[TestClass]
public sealed class ScalarNullSemanticsTests
{
    // Agent's declared nullable scalar carriers use explicit null. Strings
    // are supplied as strings; absence of evidence is not a string value.
    [TestMethod]
    public void ScalarPropertyPreservesExplicitNull()
    {
        Assert.IsNull(new ScalarProperty("Number").GetValue(Row()));
        Assert.AreEqual(string.Empty, new ScalarProperty("Text").GetValue(Row()));
    }

    [TestMethod]
    [DataRow("isnull(Text)", false)]
    [DataRow("isnotnull(Text)", true)]
    [DataRow("isnull(Space)", false)]
    [DataRow("isnotnull(Space)", true)]
    public void StringPredicatesRespectKqlNullContract(string predicate, bool expected)
    {
        Assert.AreEqual(expected, new WhereOperator(predicate).Evaluate(Row()));
    }

    [TestMethod]
    [DataRow("Number > 0", false)]
    [DataRow("0 < Number", false)]
    [DataRow("Number == 0", false)]
    [DataRow("0 == Number", false)]
    [DataRow("Number != 0", true)]
    [DataRow("0 != Number", true)]
    [DataRow("Number == Number", false)]
    public void NullableComparisonsRespectKqlWhereSemantics(string predicate, bool expected)
    {
        Assert.AreEqual(expected, new WhereOperator(predicate).Evaluate(Row()));
    }

    [TestMethod]
    public void IntermediateExpressionsPreserveNull()
    {
        IDictionary<string, object> output = new ProjectOperator("Sum = Number + 1, Eq = Number == Number, Greater = Number > 0").Project(Row());
        Assert.IsNull(output["Sum"]);
        Assert.IsNull(output["Eq"]);
        Assert.IsNull(output["Greater"]);
    }

    [TestMethod]
    public void DirectProjectionPreservesExplicitNullAndEmptyString()
    {
        var row = Row();
        IDictionary<string, object> output = new ProjectOperator("Alias = Number, Text, Space").Project(row);
        Assert.IsTrue(output.ContainsKey("Alias"));
        Assert.IsNull(output["Alias"]);
        Assert.AreEqual(string.Empty, output["Text"]);
        Assert.AreEqual(" ", output["Space"]);
    }

    [TestMethod]
    public void NullPredicatesDistinguishEmptyAndWhitespaceStrings()
    {
        var row = Row();
        Assert.IsTrue(new WhereOperator("isnull(Number)").Evaluate(row));
        Assert.IsFalse(new WhereOperator("isnotnull(Number)").Evaluate(row));
        Assert.IsFalse(new WhereOperator("isnull(Text)").Evaluate(row));
        Assert.IsTrue(new WhereOperator("isnotnull(Text)").Evaluate(row));
        Assert.IsFalse(new WhereOperator("isnull(Space)").Evaluate(row));
        Assert.IsTrue(new WhereOperator("isnotnull(Space)").Evaluate(row));
        Assert.IsTrue(new WhereOperator("isempty(Text)").Evaluate(row));
        Assert.IsFalse(new WhereOperator("isempty(Space)").Evaluate(row));
    }

    [TestMethod]
    public void IntermediateAliasPreservesNullForSubsequentPredicate()
    {
        IDictionary<string, object> projected = new ProjectOperator("Alias = Number, Text").Project(Row());
        Assert.IsTrue(new WhereOperator("isnull(Alias)").Evaluate(projected));
        Assert.IsFalse(new WhereOperator("isnull(Text)").Evaluate(projected));
        Assert.IsNull(projected["Alias"]);
    }

    [TestMethod]
    public void ExtendAndChainedProjectionPreserveNullAndNonNullValues()
    {
        var row = Row();
        IDictionary<string, object> extended = new ExtendOperator("Alias = Number").Extend(row);
        IDictionary<string, object> projected = new ProjectOperator("Second = Alias, Text, Value").Project(extended);
        Assert.IsNull(projected["Second"]);
        Assert.AreEqual(string.Empty, projected["Text"]);
        Assert.AreEqual(42L, projected["Value"]);
        Assert.IsFalse(row.ContainsKey("Alias"));
    }

    [TestMethod]
    public void CaseDistinctFieldsRemainDistinct()
    {
        var row = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["Id"] = 1L,
            ["ID"] = 2L,
        };
        IDictionary<string, object> output = new ProjectOperator("Id, ID").Project(row);
        Assert.AreEqual(1L, output["Id"]);
        Assert.AreEqual(2L, output["ID"]);
    }

    [TestMethod]
    [DataRow("Unknown and TrueValue", null)]
    [DataRow("TrueValue and Unknown", null)]
    [DataRow("Unknown and FalseValue", false)]
    [DataRow("FalseValue and Unknown", false)]
    [DataRow("Unknown and Unknown", null)]
    [DataRow("Unknown or TrueValue", true)]
    [DataRow("TrueValue or Unknown", true)]
    [DataRow("Unknown or FalseValue", null)]
    [DataRow("FalseValue or Unknown", null)]
    [DataRow("Unknown or Unknown", null)]
    [DataRow("not(Unknown)", null)]
    [DataRow("not(TrueValue)", false)]
    [DataRow("not(FalseValue)", true)]
    [DataRow("TrueValue and TrueValue", true)]
    [DataRow("TrueValue and FalseValue", false)]
    [DataRow("FalseValue and TrueValue", false)]
    [DataRow("FalseValue and FalseValue", false)]
    [DataRow("TrueValue or TrueValue", true)]
    [DataRow("TrueValue or FalseValue", true)]
    [DataRow("FalseValue or TrueValue", true)]
    [DataRow("FalseValue or FalseValue", false)]
    public void LogicalExpressionsPreserveNullableBooleanTruthTable(string expression, bool? expected)
    {
        var row = Row();
        row["Unknown"] = null;
        row["TrueValue"] = true;
        row["FalseValue"] = false;
        IDictionary<string, object> projected = new ProjectOperator("Result = " + expression).Project(row);
        Assert.AreEqual((object)expected, projected["Result"]);
        Assert.AreEqual(expected == true, new WhereOperator(expression).Evaluate(row));
    }

    [TestMethod]
    [DataRow("not(Number > 0)")]
    [DataRow("not(Number == Number)")]
    [DataRow("(Number > 0) and (Value > 0)")]
    [DataRow("(Number > 0) or (Value < 0)")]
    public void ComposedNullablePredicatesRemainNull(string expression)
    {
        IDictionary<string, object> projected = new ProjectOperator("Result = " + expression).Project(Row());
        Assert.IsNull(projected["Result"]);
        Assert.IsFalse(new WhereOperator(expression).Evaluate(Row()));
    }

    [TestMethod]
    [DataRow("Number in (0, 1)", false)]
    [DataRow("Number !in (0, 1)", true)]
    [DataRow("Number in (Number, 0)", null)]
    [DataRow("Number !in (Number, 0)", null)]
    [DataRow("Value in (Number, 42)", true)]
    [DataRow("Value !in (Number, 42)", false)]
    [DataRow("Value in (Number, 0)", false)]
    [DataRow("Value !in (Number, 0)", true)]
    [DataRow("Value in (42, 0)", true)]
    [DataRow("Value !in (42, 0)", false)]
    public void MembershipExpressionsRespectNullableEquality(string expression, bool? expected)
    {
        IDictionary<string, object> projected = new ProjectOperator("Result = " + expression).Project(Row());
        Assert.AreEqual((object)expected, projected["Result"]);
        Assert.AreEqual(expected == true, new WhereOperator(expression).Evaluate(Row()));
    }

    [TestMethod]
    [DataRow("Fraction > One", true)]
    [DataRow("One < Fraction", true)]
    [DataRow("Fraction <= One", false)]
    [DataRow("One >= Fraction", false)]
    [DataRow("One == Fraction", false)]
    [DataRow("Fraction == One", false)]
    [DataRow("One != Fraction", true)]
    [DataRow("Fraction != One", true)]
    [DataRow("Small < Large", true)]
    [DataRow("Large > Small", true)]
    [DataRow("Small == Large", false)]
    [DataRow("Large == Small", false)]
    [DataRow("Small == One", true)]
    [DataRow("Exact < Next", true)]
    [DataRow("Exact == Next", false)]
    public void NumericComparisonsRespectCanonicalCarriers(string expression, bool expected)
    {
        var row = Row();
        row["Fraction"] = 1.25d;
        row["One"] = 1L;
        row["Small"] = 1;
        row["Large"] = (long)int.MaxValue + 1;
        row["Exact"] = 9007199254740992L;
        row["Next"] = 9007199254740993L;
        Assert.AreEqual(expected, new WhereOperator(expression).Evaluate(row));
        IDictionary<string, object> projected = new ProjectOperator("Result = " + expression).Project(row);
        Assert.AreEqual(expected, projected["Result"]);
    }

    [TestMethod]
    public void ArithmeticPreservesIntegerResultCarrierAndPrecision()
    {
        var row = Row();
        row["Small"] = 1;
        row["Large"] = 9007199254740992L;
        row["Negative"] = -5L;
        IDictionary<string, object> result = new ProjectOperator("Sum = Large + Small, Difference = Large - Small, Product = Large * Small, Quotient = Negative / 2, IntSum = Small + Small").Project(row);
        Assert.AreEqual(9007199254740993L, result["Sum"]);
        Assert.AreEqual(9007199254740991L, result["Difference"]);
        Assert.AreEqual(9007199254740992L, result["Product"]);
        Assert.AreEqual(-2L, result["Quotient"]);
        Assert.AreEqual(2L, result["IntSum"]);
    }

    [TestMethod]
    public void ArithmeticPreservesRealResultCarrier()
    {
        var row = Row();
        row["Real"] = 2.0d;
        row["Int"] = 5L;
        IDictionary<string, object> result = new ProjectOperator("A = Int / Real, B = Real / Int, C = Real + Int").Project(row);
        Assert.AreEqual(2.5d, result["A"]);
        Assert.AreEqual(0.4d, result["B"]);
        Assert.AreEqual(7.0d, result["C"]);
    }

    [TestMethod]
    [DataRow("One in (Fraction)", false)]
    [DataRow("Fraction in (One)", false)]
    [DataRow("One !in (Fraction)", true)]
    [DataRow("Small in (Large)", false)]
    [DataRow("Small !in (Large)", true)]
    [DataRow("Small in (One)", true)]
    public void NumericMembershipUsesSameEqualityAsScalarComparison(string expression, bool expected)
    {
        var row = Row();
        row["Fraction"] = 1.25d;
        row["One"] = 1L;
        row["Small"] = 1;
        row["Large"] = (long)int.MaxValue + 1;
        IDictionary<string, object> output = new ProjectOperator("Result = " + expression).Project(row);
        Assert.AreEqual(expected, output["Result"]);
        Assert.AreEqual(expected, new WhereOperator(expression).Evaluate(row));
    }

    [TestMethod]
    public void DecimalArithmeticPreservesCarrierAndPrecision()
    {
        var row = Row();
        row["Amount"] = 9007199254740992.01m;
        row["Cent"] = 0.01m;
        row["Two"] = 2L;
        IDictionary<string, object> result = new ProjectOperator("Sum = Amount + Cent, Difference = Amount - Cent, Product = Cent * Two, Quotient = Cent / Two, Reverse = Two * Cent").Project(row);
        Assert.AreEqual(9007199254740992.02m, result["Sum"]);
        Assert.AreEqual(9007199254740992.00m, result["Difference"]);
        Assert.AreEqual(0.02m, result["Product"]);
        Assert.AreEqual(0.005m, result["Quotient"]);
        Assert.AreEqual(0.02m, result["Reverse"]);
    }

    [TestMethod]
    [DataRow("One < Fraction", true)]
    [DataRow("Fraction > One", true)]
    [DataRow("One == Fraction", false)]
    [DataRow("Fraction == One", false)]
    [DataRow("One in (Fraction)", false)]
    [DataRow("Fraction in (One)", false)]
    [DataRow("One !in (Fraction)", true)]
    public void DecimalAndIntegerComparisonIsSymmetric(string expression, bool expected)
    {
        var row = Row();
        row["One"] = 1L;
        row["Fraction"] = 1.25m;
        IDictionary<string, object> result = new ProjectOperator("Result = " + expression).Project(row);
        Assert.AreEqual(expected, result["Result"]);
        Assert.AreEqual(expected, new WhereOperator(expression).Evaluate(row));
    }

    [TestMethod]
    public void RealDivisionPreservesSpecialValues()
    {
        var row = Row();
        row["Zero"] = 0.0d;
        row["Positive"] = 1.0d;
        row["Negative"] = -1.0d;
        IDictionary<string, object> result = new ProjectOperator("Nan = Zero / Zero, PosInf = Positive / Zero, NegInf = Negative / Zero").Project(row);
        Assert.IsTrue(double.IsNaN((double)result["Nan"]));
        Assert.AreEqual(double.PositiveInfinity, result["PosInf"]);
        Assert.AreEqual(double.NegativeInfinity, result["NegInf"]);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("de-DE")]
    [DataRow("fr-FR")]
    public void CanonicalNumericEvaluationIsCultureIndependent(string cultureName)
    {
        var original = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(cultureName);
            var row = Row();
            row["Large"] = 9007199254740993L;
            row["One"] = 1;
            row["Fraction"] = 1.25d;
            row["Amount"] = 1234.56m;
            row["Cent"] = 0.01m;
            IDictionary<string, object> result = new ProjectOperator("Integral = Large + One, Mixed = One + Fraction, Money = Amount + Cent, Ordered = One < Fraction, Member = One in (Fraction)").Project(row);
            Assert.AreEqual(9007199254740994L, result["Integral"]);
            Assert.AreEqual(2.25d, result["Mixed"]);
            Assert.AreEqual(1234.57m, result["Money"]);
            Assert.AreEqual(true, result["Ordered"]);
            Assert.AreEqual(false, result["Member"]);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = original;
        }
    }

    [TestMethod]
    public void IntegerArithmeticDoesNotNarrowAtInt32Boundaries()
    {
        var row = Row();
        row["Maximum"] = int.MaxValue;
        row["Minimum"] = int.MinValue;
        row["One"] = 1;
        IDictionary<string, object> result = new ProjectOperator("Above = Maximum + One, Below = Minimum - One, Product = Maximum * Maximum").Project(row);
        Assert.AreEqual(2147483648L, result["Above"]);
        Assert.AreEqual(-2147483649L, result["Below"]);
        Assert.AreEqual(4611686014132420609L, result["Product"]);
    }

    [TestMethod]
    public void MixedLongRealBoundaryArithmeticUsesRealCarrier()
    {
        var row = Row();
        row["Next"] = 9007199254740993L;
        row["Real"] = 9007199254740992d;
        row["Maximum"] = long.MaxValue;
        row["Minimum"] = long.MinValue;
        row["Zero"] = 0d;
        IDictionary<string, object> result = new ProjectOperator("A = Next + Zero, B = Zero + Next, C = Maximum + Zero, D = Minimum + Zero, E = Next - Real, F = Real - Next").Project(row);
        Assert.AreEqual(9007199254740992d, result["A"]);
        Assert.AreEqual(result["A"], result["B"]);
        Assert.AreEqual((double)long.MaxValue, result["C"]);
        Assert.AreEqual((double)long.MinValue, result["D"]);
        Assert.AreEqual(0d, result["E"]);
        Assert.AreEqual(0d, result["F"]);
    }

    [TestMethod]
    [DataRow("Next", "Real")]
    [DataRow("Maximum", "AboveMaximum")]
    [DataRow("Minimum", "ExactMinimum")]
    public void MixedLongRealBoundaryComparisonsAreSymmetric(string left, string right)
    {
        var row = Row();
        row["Next"] = 9007199254740993L;
        row["Real"] = 9007199254740992d;
        row["Maximum"] = long.MaxValue;
        row["AboveMaximum"] = 9223372036854775808d;
        row["Minimum"] = long.MinValue;
        row["ExactMinimum"] = -9223372036854775808d;
        // Check consistency without choosing an unverified Kusto boundary comparison rule.
        IDictionary<string, object> result = new ProjectOperator($"Eq = {left} == {right}, ReverseEq = {right} == {left}, Less = {left} < {right}, ReverseGreater = {right} > {left}, Member = {left} in ({right}), NotMember = {left} !in ({right})").Project(row);
        Assert.AreEqual(result["Eq"], result["ReverseEq"]);
        Assert.AreEqual(result["Less"], result["ReverseGreater"]);
        Assert.AreEqual(result["Eq"], result["Member"]);
        Assert.AreEqual(!(bool)result["Eq"], result["NotMember"]);
    }

    [TestMethod]
    public void ExceptionalRealPredicatesAreInternallyConsistent()
    {
        var row = Row();
        row["Nan"] = double.NaN;
        row["PosInf"] = double.PositiveInfinity;
        row["NegInf"] = double.NegativeInfinity;
        row["Finite"] = 1d;
        IDictionary<string, object> result = new ProjectOperator("Eq = Nan == Nan, Ne = Nan != Nan, Member = Nan in (Nan), NotMember = Nan !in (Nan), Less = Nan < Finite, ReverseGreater = Finite > Nan, Positive = PosInf > Finite, Negative = NegInf < Finite, Different = PosInf != NegInf, Same = PosInf == PosInf, InfMember = PosInf in (NegInf, PosInf)").Project(row);
        // NaN equality is intentionally not pinned to CLR Equals or IEEE ==.
        Assert.AreEqual(result["Eq"], result["Member"]);
        Assert.AreEqual(result["Ne"], result["NotMember"]);
        Assert.AreEqual(!(bool)result["Eq"], result["Ne"]);
        Assert.AreEqual(result["Less"], result["ReverseGreater"]);
        Assert.AreEqual(true, result["Positive"]);
        Assert.AreEqual(true, result["Negative"]);
        Assert.AreEqual(true, result["Different"]);
        Assert.AreEqual(true, result["Same"]);
        Assert.AreEqual(true, result["InfMember"]);
    }

    [TestMethod]
    [DataRow("Maximum + One")]
    [DataRow("Minimum - One")]
    [DataRow("Maximum * Two")]
    [DataRow("Minimum / NegativeOne")]
    [DataRow("One / Zero")]
    public void ExceptionalIntegerArithmeticDoesNotProduceWrappedFiniteValues(string expression)
    {
        var row = Row();
        row["Maximum"] = long.MaxValue;
        row["Minimum"] = long.MinValue;
        row["One"] = 1L;
        row["Two"] = 2L;
        row["NegativeOne"] = -1L;
        row["Zero"] = 0L;
        // A safety invariant only. The exact Kusto exceptional-result contract
        // is not yet established; this does not require either null or an exception.
        try
        {
            IDictionary<string, object> result = new ProjectOperator("Result = " + expression).Project(row);
            Assert.IsNull(result["Result"], "Exceptional arithmetic must not silently return a finite wrapped value.");
        }
        catch (ArithmeticException)
        {
            // Current checked CLR path. Not a claim of Kusto runtime compatibility.
        }
    }

    [TestMethod]
    [DataRow("a + b")]
    [DataRow("b + a")]
    [DataRow("a - b")]
    [DataRow("b - a")]
    [DataRow("a * b")]
    [DataRow("b * a")]
    [DataRow("a / b")]
    [DataRow("b / a")]
    public void KustoBinderAcceptsMixedDecimalRealArithmeticWithDecimalResult(string expression)
    {
        var code = Kusto.Language.KustoCode.ParseAndAnalyze("datatable(a:decimal, b:real)[] | project Result = " + expression);
        Assert.IsFalse(code.GetDiagnostics().Any(), string.Join("; ", code.GetDiagnostics().Select(d => d.ToString())));
        Assert.IsInstanceOfType<Kusto.Language.Symbols.TableSymbol>(code.ResultType);
        var table = (Kusto.Language.Symbols.TableSymbol)code.ResultType;
        Assert.AreEqual(Kusto.Language.Symbols.ScalarTypes.Decimal, table.Columns.Single().Type);
    }

    [TestMethod]
    [DataRow("Number between (0 .. 10)", null)]
    [DataRow("Number !between (0 .. 10)", null)]
    [DataRow("Value between (Number .. 0)", false)]
    [DataRow("Value between (0 .. Number)", null)]
    [DataRow("Value !between (Number .. 0)", true)]
    [DataRow("Value !between (0 .. Number)", null)]
    [DataRow("Small between (Large .. Large)", false)]
    [DataRow("One between (Fraction .. Two)", false)]
    [DataRow("Fraction between (One .. Two)", true)]
    [DataRow("One !between (Fraction .. Two)", true)]
    [DataRow("Port between (49152 .. 65535)", true)]
    public void NumericBetweenUsesNullableInclusiveComparisons(string expression, bool? expected)
    {
        var row = Row();
        row["Small"] = 1;
        row["Large"] = (long)int.MaxValue + 1;
        row["One"] = 1L;
        row["Two"] = 2L;
        row["Fraction"] = 1.25d;
        row["Port"] = 49152;
        IDictionary<string, object> result = new ProjectOperator("Result = " + expression).Project(row);
        Assert.AreEqual((object)expected, result["Result"]);
        Assert.AreEqual(expected == true, new WhereOperator(expression).Evaluate(row));
    }

    [TestMethod]
    [DataRow("49152", 49152)]
    [DataRow("65535", 65535)]
    [DataRow("0042", 42)]
    [DataRow("invalid", null)]
    [DataRow("", null)]
    [DataRow("2147483648", null)]
    [DataRow(null, null)]
    public void ToIntConvertsLexicalValuesAndReturnsNullOnFailure(string input, int? expected)
    {
        var row = Row();
        row["Input"] = input;
        IDictionary<string, object> result = new ProjectOperator("Result = toint(Input)").Project(row);
        Assert.AreEqual((object)expected, result["Result"]);
    }

    [TestMethod]
    [DataRow("PositiveReal", 2)]
    [DataRow("NegativeReal", -2)]
    [DataRow("DecimalValue", 2)]
    [DataRow("LargeLong", null)]
    [DataRow("NaNValue", null)]
    [DataRow("Infinity", null)]
    public void ToIntTruncatesRepresentableNumericValues(string field, int? expected)
    {
        var row = Row();
        row["PositiveReal"] = 2.3d;
        row["NegativeReal"] = -2.3d;
        row["DecimalValue"] = 2.3m;
        row["LargeLong"] = (long)int.MaxValue + 1;
        row["NaNValue"] = double.NaN;
        row["Infinity"] = double.PositiveInfinity;
        IDictionary<string, object> result = new ProjectOperator("Result = toint(" + field + ")").Project(row);
        Assert.AreEqual((object)expected, result["Result"]);
    }

    private static Dictionary<string, object> Row() => new(StringComparer.Ordinal)
    {
        ["Number"] = null,
        ["Text"] = string.Empty,
        ["Space"] = " ",
        ["Value"] = 42L,
    };
}
