using System;

namespace AP.Contracts.Calculation
{
    public enum PeriodUnit { Days, Months }

    /// <summary>A length of time as written in a contract: a number of days or a number of months.</summary>
    public readonly struct Period
    {
        public Period(int count, PeriodUnit unit)
        {
            if (count < 0) throw new CalculationException("NegativePeriod", "Tidslängden får inte vara negativ.");
            Count = count; Unit = unit;
        }
        public int Count { get; }
        public PeriodUnit Unit { get; }
        public static Period Months(int count) => new Period(count, PeriodUnit.Months);
        public static Period Days(int count) => new Period(count, PeriodUnit.Days);
    }

    /// <summary>A "no later than" date: what the contract says, and the working day A&amp;P watches.</summary>
    public sealed class Deadline
    {
        public Deadline(DateTime contractualDate, DateTime watchDate) { ContractualDate = contractualDate; WatchDate = watchDate; }
        /// <summary>Last day according to the contract's wording, before the calendar rule.</summary>
        public DateTime ContractualDate { get; }
        /// <summary>The day to act on: the contractual date, moved back to a working day if needed. Never later than the contractual date.</summary>
        public DateTime WatchDate { get; }
        public bool Moved => WatchDate != ContractualDate;
    }

    /// <summary>Terms for automatic renewal, all taken from approved values.</summary>
    public sealed class RenewalTerms
    {
        public RenewalTerms(DateTime firstPeriodEnd, int renewalMonths, int? maxRenewals, Period notice)
        {
            DateRules.RequireDate(firstPeriodEnd, nameof(firstPeriodEnd));
            if (renewalMonths < 0) throw new CalculationException("InvalidRenewalTerm", "Förlängningsperioden får inte vara negativ.");
            if (maxRenewals < 0) throw new CalculationException("InvalidMaxRenewals", "Högsta antal förlängningar får inte vara negativt.");
            if (renewalMonths == 0 && maxRenewals != 0)
                throw new CalculationException("InvalidRenewalTerm", "Förlängningsperioden måste vara minst en månad när avtalet kan förlängas.");
            FirstPeriodEnd = firstPeriodEnd; RenewalMonths = renewalMonths; MaxRenewals = maxRenewals; Notice = notice;
        }
        /// <summary>Last day of the initial contract period.</summary>
        public DateTime FirstPeriodEnd { get; }
        public int RenewalMonths { get; }
        /// <summary>Null means no upper limit. 0 means the contract does not renew.</summary>
        public int? MaxRenewals { get; }
        public Period Notice { get; }
    }

    public sealed class ContractPeriod
    {
        public ContractPeriod(int renewalNumber, DateTime? start, DateTime end, Deadline? noticeDeadline, bool isFinal, int unconfirmedRenewals = 0)
        {
            RenewalNumber = renewalNumber; Start = start; End = end; NoticeDeadline = noticeDeadline; IsFinal = isFinal;
            UnconfirmedRenewals = unconfirmedRenewals;
        }
        /// <summary>
        /// Renewals that are only assumed because a notice day has passed, and that nobody has confirmed.
        /// Above zero means: flag the contract so that the contract administrator confirms or denies the renewal.
        /// </summary>
        public int UnconfirmedRenewals { get; }
        public bool NeedsConfirmation => UnconfirmedRenewals > 0;
        /// <summary>0 is the initial period, 1 the first renewal, and so on.</summary>
        public int RenewalNumber { get; }
        /// <summary>First day of the period. Null for the initial period, whose start is not an input.</summary>
        public DateTime? Start { get; }
        public DateTime End { get; }
        /// <summary>Last day to give notice so that the contract ends on <see cref="End"/>. Null in the final period, which ends without notice.</summary>
        public Deadline? NoticeDeadline { get; }
        public bool IsFinal { get; }
    }

    /// <summary>The calculation cannot be done with the given input. The code is stable; the message is Swedish and meant for the user.</summary>
    public sealed class CalculationException : Exception
    {
        public CalculationException(string code, string message) : base(message) { Code = code; }
        public string Code { get; }
    }
}
