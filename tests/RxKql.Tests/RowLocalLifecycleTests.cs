using System.Reactive.Kql;
using System.Reactive.Kql.CustomTypes;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RxKql.Tests;

[TestClass]
public sealed class RowLocalLifecycleTests
{
    [TestMethod]
    [DataRow("Source | extend Quotient = 42 / Denominator | where EventId == 1 | project Quotient")]
    [DataRow("Source | extend Alias = Denominator | where EventId == 1 | extend Quotient = 42 / Alias | project Quotient")]
    [DataRow("Source | extend Alias = Denominator | where EventId == 1 | project Quotient = 42 / Alias")]
    [DataRow("Source | extend Alias = Denominator | where 42 / Alias > 0 and EventId == 1 | project Quotient = 42 / Alias")]
    public void NodeRecoversEvaluationFailuresAtEveryRowLocalStage(string query)
    {
        using var node = new KqlNode { EnableFailedKqlQueryEvents = true };
        var outputs = new List<KqlOutput>();
        var failures = new List<IDictionary<string, object>>();
        using var subscription = node.Output.Subscribe(outputs.Add);
        node.KqlKqlQueryFailed += (_, args) => failures.Add(args.EventDictionary);
        node.AddKqlQuery(new CslParagraph { Query = query, Comment = "lifecycle" });
        Assert.IsEmpty(node.FailedKqlQueryList);

        var failed = Row(1, 0);
        node.OnNext(failed);
        node.OnNext(Row(2, 2));
        node.OnNext(Row(1, 2));
        node.OnNext(Row(1, 0));
        node.OnNext(Row(1, 3));

        Assert.AreEqual(2, failures.Count);
        Assert.AreSame(failed, failures[0]);
        Assert.AreEqual(2, outputs.Count);
        Assert.AreEqual(21L, outputs[0].Output["Quotient"]);
        Assert.AreEqual(14L, outputs[1].Output["Quotient"]);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void RowLocalObservablePropagatesExactlyOneSourceTermination(bool error)
    {
        using var input = new Subject<IDictionary<string, object>>();
        var completions = 0;
        var errors = new List<Exception>();
        var outputs = new List<IDictionary<string, object>>();
        var disposals = 0;
        using var subscription = input.Finally(() => disposals++)
            .KustoQuery("extend Alias = Denominator | where EventId == 1 | project Alias")
            .Subscribe(outputs.Add, errors.Add, () => completions++);
        input.OnNext(Row(1, 2));
        var failure = new InvalidOperationException("source terminated");
        if (error)
            input.OnError(failure);
        else
            input.OnCompleted();
        input.OnNext(Row(1, 3));
        input.OnCompleted();

        Assert.AreEqual(1, outputs.Count);
        Assert.AreEqual(1, disposals);
        Assert.AreEqual(error ? 0 : 1, completions);
        Assert.AreEqual(error ? 1 : 0, errors.Count);
        if (error)
            Assert.AreSame(failure, errors[0]);
    }

    private static Dictionary<string, object> Row(int id, long denominator) =>
        new() { ["EventId"] = id, ["Denominator"] = denominator };
}
