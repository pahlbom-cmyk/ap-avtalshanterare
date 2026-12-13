using System.Globalization;
using System.Text.Json;
using Xunit;

namespace AP.Contracts.Calculation.Tests;

/// <summary>
/// Runs every case in testdata/datum/datumfall.json. The expected values there were worked out by hand
/// (see "hur" in each case) and are never produced by this library.
/// </summary>
public class HandCalculatedCases
{
    private static readonly SwedishCalendar Calendar = new();

    private static readonly Lazy<Dictionary<string, JsonElement>> Cases = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "datum", "datumfall.json")))
            .RootElement.EnumerateArray().ToDictionary(c => c.GetProperty("id").GetString()!, c => c));

    public static IEnumerable<object[]> Ids => Cases.Value.Keys.Select(id => new object[] { id });

    private static DateTime D(JsonElement e, string name) =>
        DateTime.ParseExact(e.GetProperty(name).GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? S(DateTime? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static Period P(JsonElement i) => new(i.GetProperty("antal").GetInt32(),
        i.GetProperty("enhet").GetString() switch
        {
            "manader" => PeriodUnit.Months, "dagar" => PeriodUnit.Days,
            var other => throw new InvalidOperationException("Okänd enhet: " + other),
        });

    [Fact]
    public void There_are_at_least_30_cases() => Assert.True(Cases.Value.Count >= 30, $"Bara {Cases.Value.Count} fall.");

    [Theory, MemberData(nameof(Ids))]
    public void Case(string id)
    {
        var c = Cases.Value[id];
        var i = c.GetProperty("in");
        var o = c.GetProperty("ut");
        var type = c.GetProperty("typ").GetString();

        if (Text(o, "fel") is { } expectedError)
        {
            var ex = Assert.Throws<CalculationException>(() => Run(type, i, o));
            Assert.Equal(expectedError, ex.Code);
            return;
        }
        Run(type, i, o);
    }

    private static void AssertDeadline(JsonElement o, Deadline? d)
    {
        Assert.Equal(Text(o, "enligt_avtal"), S(d?.ContractualDate));
        Assert.Equal(Text(o, "bevakningsdag"), S(d?.WatchDate));
    }

    private static void Run(string? type, JsonElement i, JsonElement o)
    {
        switch (type)
        {
            case "uppsagning_senast":
            case "option_senast":
                AssertDeadline(o, DateRules.LatestNoticeDay(D(i, "avtalsslut"), P(i), Calendar));
                break;
            case "avisering_senast":
                AssertDeadline(o, DateRules.LatestDayBefore(D(i, "galler_fran"), P(i), Calendar));
                break;
            case "forlangning":
                var months = i.GetProperty("forlangning_manader").GetInt32();
                var number = i.GetProperty("forlangning_nr").GetInt32();
                Assert.Equal(Text(o, "periodstart"), S(DateRules.RenewalStart(D(i, "forsta_avtalsslut"), months, number)));
                Assert.Equal(Text(o, "periodslut"), S(DateRules.RenewalEnd(D(i, "forsta_avtalsslut"), months, number)));
                break;
            case "arbetsdag":
                Assert.Equal(o.GetProperty("arbetsdag").GetBoolean(), Calendar.IsWorkingDay(D(i, "datum")));
                Assert.Equal(Text(o, "narmast_foregaende"), S(Calendar.SameOrPreviousWorkingDay(D(i, "datum"))));
                break;
            case "nasta_uppsagningstillfalle":
                var max = i.GetProperty("max_forlangningar");
                var terms = new RenewalTerms(D(i, "forsta_avtalsslut"), i.GetProperty("forlangning_manader").GetInt32(),
                    max.ValueKind == JsonValueKind.Null ? null : max.GetInt32(), P(i));
                var confirmed = i.TryGetProperty("bekraftade_forlangningar", out var cf) ? cf.GetInt32() : 0;
                var period = DateRules.NextNoticeOpportunity(terms, D(i, "per_datum"), Calendar, confirmed);
                if (o.TryGetProperty("lopt_ut", out _)) { Assert.Null(period); break; }
                Assert.NotNull(period);
                Assert.Equal(o.GetProperty("forlangning_nr").GetInt32(), period!.RenewalNumber);
                Assert.Equal(Text(o, "periodslut"), S(period.End));
                Assert.Equal(o.GetProperty("sista_period").GetBoolean(), period.IsFinal);
                AssertDeadline(o, period.NoticeDeadline);
                if (o.TryGetProperty("obekraftade_forlangningar", out var unconfirmed))
                {
                    Assert.Equal(unconfirmed.GetInt32(), period.UnconfirmedRenewals);
                    Assert.Equal(unconfirmed.GetInt32() > 0, period.NeedsConfirmation);
                }
                break;
            case "inom_tidsspann":
                Assert.Equal(o.GetProperty("inom").GetBoolean(), DateRules.IsWithinHorizon(D(i, "datum"), D(i, "per_datum"), P(i)));
                break;
            case "paminnelser":
                Assert.Equal(o.GetProperty("dagar").EnumerateArray().Select(x => x.GetString()),
                    DateRules.ReminderDays(D(i, "bevakningsdag"), Calendar).Select(d => S(d)));
                break;
            case "tidigast":
                Assert.Equal(Text(o, "datum"), S(DateRules.EarliestDate(D(i, "fran"), P(i))));
                break;
            default:
                throw new InvalidOperationException("Okänd typ: " + type);
        }
    }
}
