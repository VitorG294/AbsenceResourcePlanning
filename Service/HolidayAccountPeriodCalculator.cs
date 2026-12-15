using Infrastructure.Entities;

namespace Service;

public readonly record struct HolidayAccountPeriod(
    DateOnly EarningPeriodStart,
    DateOnly EarningPeriodEnd,
    DateOnly UsagePeriodStart,
    DateOnly UsagePeriodEnd);

public static class HolidayAccountPeriodCalculator
{
    public static HolidayAccountPeriod ForMonth(
        HolidayAccountType accountType,
        DateOnly month)
    {
        var monthStart = new DateOnly(month.Year, month.Month, 1);

        return accountType switch
        {
            HolidayAccountType.Weeks1To5 => Weeks1To5ForMonth(monthStart),
            HolidayAccountType.Week6 => Week6(monthStart.Year),
            _ => throw new ArgumentOutOfRangeException(nameof(accountType))
        };
    }

    public static HolidayAccountPeriod Weeks1To5(DateOnly earningPeriodStart)
    {
        var start = earningPeriodStart.Month == 9 &&
                    earningPeriodStart.Day == 1
            ? earningPeriodStart
            : throw new ArgumentException(
                "The weeks 1–5 earning period must start on September 1.",
                nameof(earningPeriodStart));

        var earningEnd = start.AddYears(1).AddDays(-1);

        return new HolidayAccountPeriod(
            start,
            earningEnd,
            start,
            new DateOnly(start.Year + 1, 12, 31));
    }

    public static HolidayAccountPeriod Week6(int earningYear)
    {
        return new HolidayAccountPeriod(
            new DateOnly(earningYear, 1, 1),
            new DateOnly(earningYear, 12, 31),
            new DateOnly(earningYear + 1, 5, 1),
            new DateOnly(earningYear + 2, 4, 30));
    }

    private static HolidayAccountPeriod Weeks1To5ForMonth(
        DateOnly monthStart)
    {
        var earningYear = monthStart.Month >= 9
            ? monthStart.Year
            : monthStart.Year - 1;

        return Weeks1To5(new DateOnly(earningYear, 9, 1));
    }
}
