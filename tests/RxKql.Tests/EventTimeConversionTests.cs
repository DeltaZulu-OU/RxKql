using System.Reactive.Kql;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RxKql.Tests;

[TestClass]
public sealed class EventTimeConversionTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("not a timestamp")]
    [DataRow("2024-02-30T10:11:12Z")]
    public void FailedConversionProducesNullRatherThanAbortingTheRow(string input)
    {
        var row = new Dictionary<string, object> { ["SourceTime"] = input };
        IDictionary<string, object> output = new ExtendOperator("EventTime = todatetime(SourceTime)").Extend(row);
        Assert.IsTrue(output.ContainsKey("EventTime"));
        Assert.IsNull(output["EventTime"]);
        Assert.IsTrue(new WhereOperator("isnull(EventTime)").Evaluate(output));
        Assert.AreEqual(input, output["SourceTime"]);
    }

    [TestMethod]
    [DataRow("2024-03-09T10:11:12Z", 0)]
    [DataRow("2024-03-09T12:11:12+02:00", 0)]
    [DataRow("2024-03-09T05:11:12-05:00", 0)]
    [DataRow("2024-03-09T10:11:12.1234567Z", 1234567)]
    [DataRow("2024-03-09 10:11:12.123", 1230000)]
    public void ConversionReturnsUtcDateTimeWithExactTicks(string input, int fractionTicks)
    {
        var expected = new DateTime(2024, 3, 9, 10, 11, 12, DateTimeKind.Utc).AddTicks(fractionTicks);
        var row = new Dictionary<string, object> { ["SourceTime"] = input, ["Expected"] = expected };
        IDictionary<string, object> output = new ExtendOperator("EventTime = todatetime(SourceTime)").Extend(row);
        Assert.IsInstanceOfType<DateTime>(output["EventTime"]);
        var actual = (DateTime)output["EventTime"];
        Assert.AreEqual(DateTimeKind.Utc, actual.Kind);
        Assert.AreEqual(expected.Ticks, actual.Ticks);
        Assert.IsTrue(new WhereOperator("EventTime == Expected").Evaluate(output));
        Assert.AreEqual(input, output["SourceTime"]);
    }

    [TestMethod]
    public void TypedInstantsDoNotRoundTripThroughCultureDependentText()
    {
        var expected = new DateTime(2024, 3, 9, 10, 11, 12, DateTimeKind.Utc).AddTicks(1234567);
        foreach (var value in new object[] { expected, new DateTimeOffset(expected).ToOffset(TimeSpan.FromHours(2)) })
        {
            var row = new Dictionary<string, object> { ["SourceTime"] = value };
            IDictionary<string, object> output = new ProjectOperator("EventTime = todatetime(SourceTime)").Project(row);
            Assert.IsInstanceOfType<DateTime>(output["EventTime"]);
            var actual = (DateTime)output["EventTime"];
            Assert.AreEqual(DateTimeKind.Utc, actual.Kind);
            Assert.AreEqual(expected.Ticks, actual.Ticks);
        }
    }

    [TestMethod]
    public void ExplicitNullConversionDoesNotPoisonFollowingRows()
    {
        var op = new ExtendOperator("EventTime = todatetime(SourceTime)");
        IDictionary<string, object> missing = op.Extend(new Dictionary<string, object> { ["SourceTime"] = null });
        Assert.IsNull(missing["EventTime"]);
        var expected = new DateTime(2024, 3, 9, 10, 11, 12, DateTimeKind.Utc);
        IDictionary<string, object> valid = op.Extend(new Dictionary<string, object> { ["SourceTime"] = expected });
        Assert.AreEqual(expected, valid["EventTime"]);
    }
}
