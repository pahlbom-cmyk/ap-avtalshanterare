using System.Globalization;
using System.Text.Json;
using Xunit;

namespace AP.Contracts.Calculation.Tests;

public class CalendarAndInvariantTests
{
    private static readonly SwedishCalendar Calendar = new();
    private static DateTime D(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Theory]
    [InlineData(2024), InlineData(2025), InlineData(2026), InlineData(2027), InlineData(2028)]
    public void Holidays_match_the_hand_written_list(int year)
    {
        var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "datum", "helgdagar.json")));
        var expected = file.RootElement.GetProperty(year.ToString()).EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.GetString()!.TrimEnd('*'));
        var actual = Calendar.Holidays(year).ToDictionary(h => h.Key.ToString("yyyy-MM-dd"), h => h.Value);
        Assert.Equal(expected.OrderBy(x => x.Key), actual.OrderBy(x => x.Key));
    }

    [Fact]
    public void Without_eves_only_the_statutory_holidays_remain()
    {
        var strict = new SwedishCalendar(evesAreHolidays: false);
        Assert.Equal(13, strict.Holidays(2025).Count);
        Assert.False(strict.IsHoliday(D("2025-12-24")));
        // Case U07 depends on julafton: without it Tuesday 24 Dec 2024 is a working day.
        Assert.Equal(D("2024-12-24"), DateRules.LatestNoticeDay(D("2025-03-24"), Period.Months(3), strict).WatchDate);
        // Midsommarafton is still not a working day, as the Friday before a holiday on Saturday.
        Assert.False(strict.IsWorkingDay(D("2025-06-20")));
    }

    [Fact]
    public void A_date_with_a_time_of_day_is_rejected()
    {
        var ex = Assert.Throws<CalculationException>(() =>
            DateRules.LatestNoticeDay(new DateTime(2025, 12, 31, 13, 0, 0), Period.Months(3), Calendar));
        Assert.Equal("NotADate", ex.Code);
    }

    [Fact]
    public void A_watch_date_is_always_a_working_day_and_never_later_than_the_contractual_date()
    {
        // Every possible period end over 20 years, with several notice periods.
        Period[] notices = [Period.Months(1), Period.Months(3), Period.Months(6), Period.Months(12), Period.Days(30), Period.Days(90)];
        for (var end = D("2011-01-01"); end <= D("2030-12-31"); end = end.AddDays(1))
            foreach (var notice in notices)
            {
                var d = DateRules.LatestNoticeDay(end, notice, Calendar);
                Assert.True(d.WatchDate <= d.ContractualDate, $"{end:yyyy-MM-dd}: bevakningsdagen ligger efter avtalets dag.");
                Assert.True(Calendar.IsWorkingDay(d.WatchDate), $"{end:yyyy-MM-dd}: bevakningsdagen är inte arbetsdag.");
                // Longest run of non-working days: 21 Dec to 1 Jan when julafton is a Tuesday (12 days).
                Assert.True((d.ContractualDate - d.WatchDate).Days <= 12, $"{end:yyyy-MM-dd}: flyttad orimligt långt.");
                Assert.True(d.ContractualDate < end);
            }
    }

    [Fact]
    public void Notice_given_on_the_contractual_date_leaves_a_full_notice_period()
    {
        for (var end = D("2023-01-01"); end <= D("2028-12-31"); end = end.AddDays(1))
            foreach (var months in new[] { 1, 3, 6, 12 })
            {
                var last = DateRules.LatestNoticeDay(end, Period.Months(months), Calendar).ContractualDate;
                // The notice period starts the day after notice is given and must fit before the period is over.
                Assert.True(last.AddDays(1).AddMonths(months) <= end.AddDays(1), $"{end:yyyy-MM-dd}, {months} mån: uppsägningstiden får inte plats.");
            }
    }

    [Fact]
    public void Renewal_periods_follow_each_other_without_gap_or_overlap()
    {
        foreach (var first in new[] { "2025-01-30", "2024-02-29", "2025-12-31", "2025-06-14", "2025-08-30" })
            foreach (var months in new[] { 1, 3, 6, 12, 24, 36 })
                for (var n = 1; n <= 12; n++)
                {
                    var start = DateRules.RenewalStart(D(first), months, n);
                    var previousEnd = n == 1 ? D(first) : DateRules.RenewalEnd(D(first), months, n - 1);
                    Assert.Equal(previousEnd.AddDays(1), start);
                    Assert.True(DateRules.RenewalEnd(D(first), months, n) >= start);
                }
    }

    [Fact]
    public void Easter_matches_known_dates()
    {
        Assert.Equal(D("2008-03-23"), SwedishCalendar.EasterSunday(2008));
        Assert.Equal(D("2011-04-24"), SwedishCalendar.EasterSunday(2011));
        Assert.Equal(D("2019-04-21"), SwedishCalendar.EasterSunday(2019));
        Assert.Equal(D("2038-04-25"), SwedishCalendar.EasterSunday(2038));
    }
}
