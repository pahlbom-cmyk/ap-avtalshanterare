using System;
using System.Collections.Generic;

namespace AP.Contracts.Calculation
{
    /// <summary>
    /// Working days according to A&amp;P's calendar rules (docs/systemdesign.md, "Kalenderregler för frister", decided 2026-12-13).
    ///
    /// A day is NOT a working day if it is
    ///   1. a Saturday or Sunday,
    ///   2. a holiday,
    ///   3. a Friday when the Thursday is a holiday,
    ///   4. a Monday when the Tuesday is a holiday,
    ///   5. a Friday when the Saturday is a holiday.
    ///
    /// Holidays: lagen (1989:253) om allmänna helgdagar. With <c>evesAreHolidays</c> (default) also
    /// midsommarafton, julafton and nyårsafton. That addition is a proposal awaiting A&amp;P's confirmation.
    /// Everything is computed; no external service or table is used.
    /// </summary>
    public sealed class SwedishCalendar
    {
        private readonly bool _evesAreHolidays;
        private readonly Dictionary<int, Dictionary<DateTime, string>> _cache = new Dictionary<int, Dictionary<DateTime, string>>();

        public SwedishCalendar(bool evesAreHolidays = true) { _evesAreHolidays = evesAreHolidays; }

        /// <summary>Easter Sunday in the Gregorian calendar. Anonymous Gregorian algorithm (Meeus, Astronomical Algorithms, ch. 8).</summary>
        public static DateTime EasterSunday(int year)
        {
            int a = year % 19, b = year / 100, c = year % 100;
            int d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30;
            int i = c / 4, k = c % 4;
            int l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(year, month, day);
        }

        private static DateTime FirstSaturdayOnOrAfter(DateTime d)
        {
            while (d.DayOfWeek != DayOfWeek.Saturday) d = d.AddDays(1);
            return d;
        }

        /// <summary>All holidays of a year, with Swedish names.</summary>
        public IReadOnlyDictionary<DateTime, string> Holidays(int year)
        {
            DateRules.RequireSupportedYear(year);
            lock (_cache)
            {
                if (_cache.TryGetValue(year, out var known)) return known;
                var easter = EasterSunday(year);
                var midsummerDay = FirstSaturdayOnOrAfter(new DateTime(year, 6, 20));   // Saturday 20–26 June
                var allSaints = FirstSaturdayOnOrAfter(new DateTime(year, 10, 31));     // Saturday 31 Oct – 6 Nov
                var h = new Dictionary<DateTime, string>
                {
                    [new DateTime(year, 1, 1)] = "nyårsdagen",
                    [new DateTime(year, 1, 6)] = "trettondedag jul",
                    [easter.AddDays(-2)] = "långfredagen",
                    [easter] = "påskdagen",
                    [easter.AddDays(1)] = "annandag påsk",
                    [new DateTime(year, 5, 1)] = "första maj",
                    [easter.AddDays(39)] = "Kristi himmelsfärdsdag",
                    [easter.AddDays(49)] = "pingstdagen",
                    [new DateTime(year, 6, 6)] = "nationaldagen",
                    [midsummerDay] = "midsommardagen",
                    [allSaints] = "alla helgons dag",
                    [new DateTime(year, 12, 25)] = "juldagen",
                    [new DateTime(year, 12, 26)] = "annandag jul",
                };
                if (_evesAreHolidays)
                {
                    h[midsummerDay.AddDays(-1)] = "midsommarafton";
                    h[new DateTime(year, 12, 24)] = "julafton";
                    h[new DateTime(year, 12, 31)] = "nyårsafton";
                }
                return _cache[year] = h;
            }
        }

        public bool IsHoliday(DateTime date) => Holidays(DateRules.RequireDate(date, nameof(date)).Year).ContainsKey(date);

        public bool IsWorkingDay(DateTime date) => NonWorkingReason(date) == null;

        /// <summary>Why the day is not a working day, in Swedish, or null if it is a working day.</summary>
        public string? NonWorkingReason(DateTime date)
        {
            DateRules.RequireDate(date, nameof(date));
            if (date.DayOfWeek == DayOfWeek.Saturday) return "lördag";
            if (date.DayOfWeek == DayOfWeek.Sunday) return "söndag";
            if (Holidays(date.Year).TryGetValue(date, out var name)) return name;
            if (date.DayOfWeek == DayOfWeek.Friday && IsHoliday(date.AddDays(-1))) return "fredag efter helgdag på torsdag";
            if (date.DayOfWeek == DayOfWeek.Monday && IsHoliday(date.AddDays(1))) return "måndag före helgdag på tisdag";
            if (date.DayOfWeek == DayOfWeek.Friday && IsHoliday(date.AddDays(1))) return "fredag före helgdag på lördag";
            return null;
        }

        /// <summary>The date itself if it is a working day, otherwise the nearest earlier working day. Never moves forward.</summary>
        public DateTime SameOrPreviousWorkingDay(DateTime date)
        {
            DateRules.RequireDate(date, nameof(date));
            while (!IsWorkingDay(date)) date = date.AddDays(-1);
            return date;
        }
    }
}
