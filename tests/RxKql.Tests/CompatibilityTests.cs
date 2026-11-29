using System.Reactive.Kql;
using System.Reactive.Kql.CustomTypes;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RxKql.Tests;

[TestClass]
public sealed class CompatibilityTests
{
    [TestMethod]
    public void WherePreservesFilterSemantics()
    {
        var filter = new WhereOperator("EventId == 4688 and Name =~ 'CMD'");
        Assert.IsTrue(filter.Evaluate(Row(4688, "cmd")));
        Assert.IsFalse(filter.Evaluate(Row(4624, "cmd")));
    }

    [TestMethod]
    public void ProjectionPreservesTypedValuesAndDoesNotMutateInput()
    {
        var input = Row(4688, "cmd");
        IDictionary<string, object> output = new ProjectOperator("Name, Code = EventId").Project(input);
        Assert.AreEqual("cmd", output["Name"]);
        Assert.AreEqual(4688L, Convert.ToInt64(output["Code"]));
        Assert.IsFalse(output.ContainsKey("EventId"));
        Assert.IsTrue(input.ContainsKey("EventId"));
    }

    [TestMethod]
    public void ExtendPreservesOriginalFields()
    {
        var input = Row(4688, "cmd");
        IDictionary<string, object> output = new ExtendOperator("Code = EventId + 1").Extend(input);
        Assert.AreEqual(4689L, Convert.ToInt64(output["Code"]));
        Assert.AreEqual("cmd", output["Name"]);
        Assert.IsFalse(input.ContainsKey("Code"));
    }

    [TestMethod]
    public void UnsupportedSyntaxIsRejected()
    {
        Assert.ThrowsExactly<NotImplementedException>(() => new WhereOperator("EventId has_any (1, 2)"));
    }

    [TestMethod]
    public void TokenizedPipelinePreservesQuotedPipe()
    {
        using var source = new Subject<IDictionary<string, object>>();
        var rows = new List<IDictionary<string, object>>();
        using var subscription = source.KustoQuery("| where Name == 'a|b' | project Name").Subscribe(rows.Add);
        source.OnNext(Row(1, "a|b"));
        source.OnNext(Row(2, "a"));
        Assert.AreEqual(1, rows.Count);
        Assert.AreEqual("a|b", rows[0]["Name"]);
    }

    [TestMethod]
    public void NodeForwardsCompletion()
    {
        using var node = new KqlNode();
        var completed = 0;
        using var subscription = node.Output.Subscribe(_ => { }, () => completed++);
        node.OnCompleted();
        Assert.AreEqual(1, completed);
    }

    [TestMethod]
    public void NodeForwardsOriginalFailure()
    {
        using var node = new KqlNode();
        var failure = new InvalidOperationException("source failed");
        Exception observed = null;
        using var subscription = node.Output.Subscribe(_ => { }, error => observed = error);
        node.OnError(failure);
        Assert.AreSame(failure, observed);
    }

    private static Dictionary<string, object> Row(long id, string name) =>
        new() { ["EventId"] = id, ["Name"] = name };
}
