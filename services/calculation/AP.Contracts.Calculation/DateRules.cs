using System;
using System.Collections.Generic;

namespace AP.Contracts.Calculation
{
    /// <summary>
    /// Pure date calculations for contract watching. No I/O, no clock, no state: "today" is always an argument.
    /// Assumptions per kind of date are documented in docs/datumberakning.md and must be kept in step with this file.
    /// </summary>
    public static class DateRules
    {
        /// <summary>Written to Avtalsdatum.Beräkningsversion. Raise it whenever a rule changes.</summary>
        public const string Version = "1.1.0";

        // Before 2005 the holidays were different (nationaldagen was not a holiday, annandag pingst was).
        public const int MinYear = 2005;
        public const int MaxYear = 2199;

        internal static void RequireSupportedYear(int year)
        {
            if (year < MinYear || year > MaxYear)
                throw new CalculationException("YearOutOfRange", $"År {year} ligger utanför det intervall som beräkningen stöder ({MinYear}–{MaxYear}).");
        }

        internal static DateTime RequireDate(DateTime date, string name)
        {
            if (date.TimeOfDay != TimeSpan.Zero)
                throw new CalculationException("NotADate", $"{name} ska vara ett datum utan klockslag.");
            RequireSupportedYear(date.Year);
            return date;
        }

        private static DateTime Subtract(DateTime date, Period p) =>
            p.Unit == PeriodUnit.Months ? date.AddMonths(-p.Count) : date.AddDays(-p.Count);

        /// <summary>
        /// "No later than": the last day on which something can be done so that a full <paramref name="lead"/>
        /// has passed when <paramref name="effectiveDate"/> begins.
        ///
        /// Contractual date = effectiveDate − lead − 1 day. When the month subtraction lands on a day that does not
        /// exist (31 → 30, 30 → 28), .NET uses the last day of the month, which is earlier. Earlier is the safe side
        /// for a deadline. The watch date is then moved back to a working day and is never later than the contractual date.
        /// </summary>
        public static Deadline LatestDayBefore(DateTime effectiveDate, Period lead, SwedishCalendar calendar)
        {
            RequireDate(effectiveDate, nameof(effectiveDate));
            if (calendar == null) throw new ArgumentNullException(nameof(calendar));
            var contractual = Subtract(effectiveDate, lead).AddDays(-1);
            RequireSupportedYear(contractual.Year);
            return new Deadline(contractual, calendar.SameOrPreviousWorkingDay(contractual));
        }

        /// <summary>
        /// Last day to give notice (or to call an option) when the contract period ends on <paramref name="periodEnd"/>.
        /// The period ends when its last day is over, so the lead time is counted back from the day after.
        /// </summary>
        public static Deadline LatestNoticeDay(DateTime periodEnd, Period notice, SwedishCalendar calendar) =>
            LatestDayBefore(RequireDate(periodEnd, nameof(periodEnd)).AddDays(1), notice, calendar);

        /// <summary>First day of renewal period <paramref name="renewalNumber"/> (1 = first renewal).</summary>
        public static DateTime RenewalStart(DateTime firstPeriodEnd, int renewalMonths, int renewalNumber)
        {
            RequireDate(firstPeriodEnd, nameof(firstPeriodEnd));
            if (renewalMonths < 1) throw new CalculationException("InvalidRenewalTerm", "Förlängningsperioden måste vara minst en månad.");
            if (renewalNumber < 1) throw new CalculationException("InvalidRenewalNumber", "Förlängningens nummer måste vara minst 1.");
            // Always counted from the first period, so that month-end rounding cannot accumulate over several renewals.
            var start = firstPeriodEnd.AddDays(1).AddMonths(checked(renewalMonths * (renewalNumber - 1)));
            RequireSupportedYear(start.Year);
            return start;
        }

        /// <summary>Last day of renewal period <paramref name="renewalNumber"/>. Also used for an option period.</summary>
        public static DateTime RenewalEnd(DateTime firstPeriodEnd, int renewalMonths, int renewalNumber)
        {
            RenewalStart(firstPeriodEnd, renewalMonths, renewalNumber);
            var next = firstPeriodEnd.AddDays(1).AddMonths(checked(renewalMonths * renewalNumber));
            RequireSupportedYear(next.Year);
            return next.AddDays(-1);
        }

        /// <summary>Period number <paramref name="renewalNumber"/> of a contract (0 = the initial period).</summary>
        public static ContractPeriod PeriodAt(RenewalTerms terms, int renewalNumber, SwedishCalendar calendar)
        {
            if (terms == null) throw new ArgumentNullException(nameof(terms));
            if (renewalNumber < 0 || (terms.MaxRenewals.HasValue && renewalNumber > terms.MaxRenewals.Value))
                throw new CalculationException("InvalidRenewalNumber", "Avtalet har ingen sådan period.");
            var start = renewalNumber == 0 ? (DateTime?)null : RenewalStart(terms.FirstPeriodEnd, terms.RenewalMonths, renewalNumber);
            var end = renewalNumber == 0 ? terms.FirstPeriodEnd : RenewalEnd(terms.FirstPeriodEnd, terms.RenewalMonths, renewalNumber);
            var isFinal = terms.MaxRenewals.HasValue && renewalNumber == terms.MaxRenewals.Value;
            return new ContractPeriod(renewalNumber, start, end, isFinal ? null : LatestNoticeDay(end, terms.Notice, calendar), isFinal);
        }

        /// <summary>
        /// The period that the next decision concerns, seen from <paramref name="asOf"/>: the first period whose notice
        /// watch date has not passed, or the final period if it has not ended. Null when the contract has expired.
        ///
        /// Assumes that no notice has been given. A passed notice day therefore means that the contract is treated
        /// as renewed, but only as an assumption: every renewal beyond <paramref name="confirmedRenewals"/> is counted
        /// in <see cref="ContractPeriod.UnconfirmedRenewals"/>, so that the caller can ask the contract administrator
        /// to confirm or deny it (decided by A&amp;P 2026-12-13).
        /// </summary>
        /// <param name="confirmedRenewals">Number of renewals that a person has confirmed took place.</param>
        public static ContractPeriod? NextNoticeOpportunity(RenewalTerms terms, DateTime asOf, SwedishCalendar calendar, int confirmedRenewals = 0)
        {
            if (terms == null) throw new ArgumentNullException(nameof(terms));
            RequireDate(asOf, nameof(asOf));
            if (confirmedRenewals < 0 || (terms.MaxRenewals.HasValue && confirmedRenewals > terms.MaxRenewals.Value))
                throw new CalculationException("InvalidConfirmedRenewals", "Antalet bekräftade förlängningar stämmer inte med avtalets villkor.");
            for (var n = confirmedRenewals; ; n++)
            {
                var p = PeriodAt(terms, n, calendar);
                var result = new ContractPeriod(p.RenewalNumber, p.Start, p.End, p.NoticeDeadline, p.IsFinal, n - confirmedRenewals);
                if (p.IsFinal) return asOf <= p.End ? result : null;
                if (asOf <= p.NoticeDeadline!.WatchDate) return result;
            }
        }

        /// <summary>
        /// True if <paramref name="date"/> lies from <paramref name="asOf"/> up to and including the day
        /// <paramref name="horizon"/> later. Used for "all contracts with a decision within 6 or 12 months".
        /// Dates before <paramref name="asOf"/> are not included.
        /// </summary>
        public static bool IsWithinHorizon(DateTime date, DateTime asOf, Period horizon)
        {
            RequireDate(date, nameof(date));
            RequireDate(asOf, nameof(asOf));
            var last = horizon.Unit == PeriodUnit.Months ? asOf.AddMonths(horizon.Count) : asOf.AddDays(horizon.Count);
            return date >= asOf && date <= last;
        }

        /// <summary>
        /// "No earlier than": the first day on which something is allowed, <paramref name="wait"/> after <paramref name="from"/>.
        /// When the month addition lands on a day that does not exist, the result is the first day of the following
        /// month, because later is the safe side for an earliest date. The date is not moved to a working day.
        /// </summary>
        public static DateTime EarliestDate(DateTime from, Period wait)
        {
            RequireDate(from, nameof(from));
            if (wait.Unit == PeriodUnit.Days) return RequireDate(from.AddDays(wait.Count), nameof(from));
            var result = from.AddMonths(wait.Count);
            if (result.Day < from.Day) result = result.AddDays(1);
            return RequireDate(result, nameof(from));
        }

        /// <summary>
        /// Days on which reminders are sent before a watch date: 90, 60 and 30 calendar days before, each moved back
        /// to a working day. Returned in date order.
        /// </summary>
        public static IReadOnlyList<DateTime> ReminderDays(DateTime watchDate, SwedishCalendar calendar, params int[] daysBefore)
        {
            RequireDate(watchDate, nameof(watchDate));
            if (calendar == null) throw new ArgumentNullException(nameof(calendar));
            if (daysBefore == null || daysBefore.Length == 0) daysBefore = new[] { 90, 60, 30 };
            var result = new List<DateTime>();
            foreach (var days in daysBefore)
            {
                if (days < 0) throw new CalculationException("NegativePeriod", "Antal dagar före får inte vara negativt.");
                result.Add(calendar.SameOrPreviousWorkingDay(watchDate.AddDays(-days)));
            }
            result.Sort();
            return result;
        }
    }
}
