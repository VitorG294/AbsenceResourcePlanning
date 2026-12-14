using Infrastructure.Entities;

namespace Service;

public static class HolidayAdministrationCalculator
{
    public static decimal GetTotalFundedAmount(HolidayAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);

        var earnedAndTransferred =
            account.EarnedInCurrentPeriod +
            account.TransferredIn +
            account.TransferredInUsed;
        return earnedAndTransferred > 0
            ? earnedAndTransferred
            : account.Balance + account.TakenInCurrentPeriod;
    }

    public static decimal CalculateWeeks1To5AccrualHours(
        decimal daysPerMonth,
        decimal scheduledHoursPerWeek,
        decimal fullTimeHoursPerWeek,
        decimal employmentFraction)
    {
        if (fullTimeHoursPerWeek <= 0)
        {
            return 0;
        }

        var fullTimeDayHours = 7.4m;
        return daysPerMonth *
               fullTimeDayHours *
               (scheduledHoursPerWeek / fullTimeHoursPerWeek) *
               employmentFraction;
    }

    public static decimal CalculateWeek6AccrualHours(
        decimal hoursPerMonth,
        decimal scheduledHoursPerWeek,
        decimal fullTimeHoursPerWeek,
        decimal employmentFraction)
    {
        if (fullTimeHoursPerWeek <= 0)
        {
            return 0;
        }

        return hoursPerMonth *
               (scheduledHoursPerWeek / fullTimeHoursPerWeek) *
               employmentFraction;
    }

    public static decimal CalculateLiabilityDkk(
        decimal qualifyingSalary,
        decimal balance,
        decimal earned,
        decimal payoutPercentage,
        decimal supplementPercentage)
    {
        if (earned <= 0)
        {
            return 0;
        }

        var remainingShare = balance / earned;
        remainingShare = Math.Clamp(remainingShare, 0, 1);

        return Math.Round(
            qualifyingSalary *
            (payoutPercentage / 100m) *
            remainingShare +
            qualifyingSalary *
            (supplementPercentage / 100m) *
            remainingShare,
            2,
            MidpointRounding.AwayFromZero);
    }

    public static bool IsTransferDeadlineValid(
        HolidayAccountType accountType,
        DateOnly agreementDate,
        DateOnly periodEnd,
        int weeks1To5DeadlineMonth = 12,
        int weeks1To5DeadlineDay = 31,
        int week6DeadlineMonth = 9,
        int week6DeadlineDay = 30)
    {
        return accountType switch
        {
            HolidayAccountType.Weeks1To5 => IsValidDeadline(
                agreementDate,
                periodEnd.Year,
                weeks1To5DeadlineMonth,
                weeks1To5DeadlineDay),
            HolidayAccountType.Week6 => IsValidDeadline(
                agreementDate,
                periodEnd.Year + 1,
                week6DeadlineMonth,
                week6DeadlineDay),
            _ => false
        };
    }

    public static decimal GetUnusedFirstFourWeeks(
        decimal earned,
        decimal taken)
    {
        return Math.Max(0m, earned * 4m / 5m - taken);
    }

    public static decimal GetFifthWeekPayoutAmount(
        decimal balance,
        decimal earned,
        decimal taken,
        decimal transferredAmount)
    {
        var firstFourUnused = GetUnusedFirstFourWeeks(earned, taken);
        if (firstFourUnused > 0)
        {
            return 0m;
        }

        var eligibleFifthWeek = Math.Min(
            balance,
            earned / 5m);
        return Math.Max(0m, eligibleFifthWeek - transferredAmount);
    }

    private static bool IsValidDeadline(
        DateOnly agreementDate,
        int year,
        int month,
        int day)
    {
        return month is >= 1 and <= 12 &&
               day >= 1 &&
               day <= DateTime.DaysInMonth(year, month) &&
               agreementDate <= new DateOnly(year, month, day);
    }
}
