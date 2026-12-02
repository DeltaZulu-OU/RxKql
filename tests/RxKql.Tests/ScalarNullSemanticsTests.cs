using System.Reactive.Kql;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RxKql.Tests;

[TestClass]
public sealed class ScalarNullSemanticsTests
{
    // Agent's declared nullable scalar carriers use explicit null. Strings
    // are supplied as strings; absence of evidence is not a string value.
    [TestMethod]
    public void DirectProjectionPreservesExplicitNullAndEmptyString()
    {
        var row = Row();
        var output = new ProjectOperator("Alias = Number, Text, Space").Project(row);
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
        var projected = new ProjectOperator("Alias = Number, Text").Project(Row());
        Assert.IsTrue(new WhereOperator("isnull(Alias)").Evaluate(projected));
        Assert.IsFalse(new WhereOperator("isnull(Text)").Evaluate(projected));
        Assert.IsNull(projected["Alias"]);
    }

    [TestMethod]
    public void ExtendAndChainedProjectionPreserveNullAndNonNullValues()
    {
        var row = Row();
        var extended = new ExtendOperator("Alias = Number").Extend(row);
        var projected = new ProjectOperator("Second = Alias, Text, Value").Project(extended);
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
        var output = new ProjectOperator("Id, ID").Project(row);
        Assert.AreEqual(1L, output["Id"]);
        Assert.AreEqual(2L, output["ID"]);
    }

    private static Dictionary<string, object> Row() => new(StringComparer.Ordinal)
    {
        ["Number"] = null,
        ["Text"] = string.Empty,
        ["Space"] = " ",
        ["Value"] = 42L,
    };
}
