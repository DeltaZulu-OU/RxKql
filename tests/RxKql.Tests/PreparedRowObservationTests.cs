using System.Reactive.Kql;
using System.Reactive.Kql.CustomTypes;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RxKql.Tests;

[TestClass]
public sealed class PreparedRowObservationTests
{
    [TestMethod]
    public void CapturePrecedesFirstFilterAndSurvivesFailureRecovery()
    {
        using var source = new Subject<IDictionary<string, object>>();
        var captures = new List<(KqlQuery Query, long Id, object Time)>();
        var outputs = new List<KqlOutput>();
        var failures = new List<IDictionary<string, object>>();
        var subscriptions = 0;
        var hub = new KqlNodeHub(outputs.Add, (query, row) =>
            captures.Add((query, (long)row["Id"], row["EventTime"])));
        using var node = hub._node;
        using var output = hub._outputSubscription;
        node.EnableFailedKqlQueryEvents = true;
        node.KqlKqlQueryFailed += (_, args) => failures.Add(args.EventDictionary);
        node.AddKqlQuery(new CslParagraph {
            Query = "Source | extend Prepared = 42 / Before | extend EventTime = todatetime(Text) | where Keep == 1 | extend Quotient = 42 / After | where Id > 0 | project Id",
            Comment = "capture"
        });
        Assert.IsEmpty(node.FailedKqlQueryList);
        hub.AddInput("Source", Observable.Defer(() => {
            subscriptions++;
            return source;
        }));
        using var input = hub._inputSubscriptions["Source"];

        var failedBefore = Row(1, 1, 0, 2, "2024-03-09T10:11:12Z");
        var failedAfter = Row(2, 1, 2, 0, "2024-03-09T12:11:12+02:00");
        source.OnNext(failedBefore);
        source.OnNext(failedAfter);
        source.OnNext(Row(3, 0, 2, 2, "2024-03-09T10:11:12Z"));
        source.OnNext(Row(4, 1, 2, 2, "malformed"));
        source.OnNext(Row(5, 1, 2, 2, "2024-03-09T10:11:12Z"));

        Assert.AreEqual(1, subscriptions);
        Assert.AreEqual(2, failures.Count);
        Assert.AreSame(failedBefore, failures[0]);
        Assert.AreSame(failedAfter, failures[1]);
        CollectionAssert.AreEqual(new long[] { 2, 3, 4, 5 }, captures.Select(c => c.Id).ToArray());
        var expected = new DateTime(2024, 3, 9, 10, 11, 12, DateTimeKind.Utc);
        Assert.AreEqual(expected, captures[0].Time);
        Assert.AreEqual(expected, captures[1].Time);
        Assert.IsNull(captures[2].Time);
        Assert.AreEqual(expected, captures[3].Time);
        Assert.IsTrue(captures.All(c => ReferenceEquals(c.Query, node.KqlQueryList.Single())));
        CollectionAssert.AreEqual(new long[] { 4, 5 }, outputs.Select(o => (long)o.Output["Id"]).ToArray());
        Assert.IsTrue(outputs.All(o => !o.Output.ContainsKey("EventTime")));
    }

    [TestMethod]
    [DataRow("Source")]
    [DataRow("Source | extend EventTime = todatetime(Text)")]
    [DataRow("Source | where Keep == 1")]
    public void IdentityFirstFilterAndNoFilterBoundariesAreObserved(string query)
    {
        var captures = new List<IDictionary<string, object>>();
        using var node = new KqlNode((_, row) => captures.Add(row));
        var outputs = new List<KqlOutput>();
        using var subscription = node.Output.Subscribe(outputs.Add);
        node.AddKqlQuery(new CslParagraph { Query = query, Comment = "boundary" });
        Assert.IsEmpty(node.FailedKqlQueryList);
        node.OnNext(Row(1, 0, 2, 2, "2024-03-09T10:11:12Z"));
        Assert.AreEqual(1, captures.Count);
        Assert.AreEqual(query.Contains("where") ? 0 : 1, outputs.Count);
        Assert.AreEqual(query.Contains("extend"), captures[0].ContainsKey("EventTime"));
    }

    [TestMethod]
    public void ObserverFailureIsAttributedToTheRowAndRecoveryContinues()
    {
        var captures = new List<long>();
        using var node = new KqlNode((_, row) => {
            var id = (long)row["Id"];
            if (id == 1)
                throw new InvalidOperationException("synthetic capture failure");
            captures.Add(id);
        }) { EnableFailedKqlQueryEvents = true };
        var failures = new List<IDictionary<string, object>>();
        var outputs = new List<KqlOutput>();
        using var subscription = node.Output.Subscribe(outputs.Add);
        node.KqlKqlQueryFailed += (_, args) => failures.Add(args.EventDictionary);
        node.AddKqlQuery(new CslParagraph { Query = "Source | extend EventTime = todatetime(Text) | where Keep == 1", Comment = "callback" });
        Assert.IsEmpty(node.FailedKqlQueryList);
        var failed = Row(1, 1, 2, 2, "2024-03-09T10:11:12Z");
        node.OnNext(failed);
        node.OnNext(Row(2, 1, 2, 2, "2024-03-09T10:11:12Z"));
        Assert.AreEqual(1, failures.Count);
        Assert.AreSame(failed, failures[0]);
        CollectionAssert.AreEqual(new long[] { 2 }, captures);
        Assert.AreEqual(1, outputs.Count);
    }

    private static Dictionary<string, object> Row(long id, long keep, long before, long after, string text) =>
        new() { ["Id"] = id, ["Keep"] = keep, ["Before"] = before, ["After"] = after, ["Text"] = text };
}
