using Service;
using Infrastructure.Entities;
using Xunit;

namespace UnitTests;

public class HolidayAdministrationCalculatorTests
{
    [Fact]
    public void FullTimeWeek1Accrual_Is185HoursPerYear()
    {
        var annual = Enumerable.Range(1, 12)
            .Sum(_ => (double)HolidayAdministrationCalculator
                .CalculateWeeks1To5AccrualHours(
                    2.08m,
                    37m,
                    37m,
                    1m));

        Assert.Equal(184.704m, (decimal)annual);
    }

    [Fact]
    public void PartTimeAccrual_IsProportionateToScheduledHours()
    {
        var accrual = HolidayAdministrationCalculator
            .CalculateWeeks1To5AccrualHours(
                2.08m,
                18.5m,
                37m,
                1m);

        Assert.Equal(7.696m, Math.Round(accrual, 3));
    }

    [Fact]
    public void Week6FullTimeAccrual_Is37HoursPerYear()
    {
        var annual = 0m;
        for (var month = 0; month < 12; month++)
        {
            annual += HolidayAdministrationCalculator
                .CalculateWeek6AccrualHours(
                    3.083m,
                    37m,
                    37m,
                    1m);
        }

        Assert.Equal(36.996m, annual);
    }

    [Fact]
    public void LiabilityIncludesBalanceShareAndSupplement()
    {
        var liability = HolidayAdministrationCalculator
            .CalculateLiabilityDkk(
                100000m,
                50m,
                100m,
                12.5m,
                1.48m);

        Assert.Equal(6990m, liability);
    }

    [Fact]
    public void Weeks1To5Transfer_IsDueByDecember31()
    {
        Assert.True(HolidayAdministrationCalculator
            .IsTransferDeadlineValid(
                HolidayAccountType.Weeks1To5,
                new DateOnly(2026, 12, 31),
                new DateOnly(2026, 12, 31)));

        Assert.False(HolidayAdministrationCalculator
            .IsTransferDeadlineValid(
                HolidayAccountType.Weeks1To5,
                new DateOnly(2027, 1, 1),
                new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void Week6Transfer_IsDueBySeptember30()
    {
        Assert.True(HolidayAdministrationCalculator
            .IsTransferDeadlineValid(
                HolidayAccountType.Week6,
                new DateOnly(2026, 9, 30),
                new DateOnly(2025, 12, 31)));

        Assert.False(HolidayAdministrationCalculator
            .IsTransferDeadlineValid(
                HolidayAccountType.Week6,
                new DateOnly(2026, 10, 1),
                new DateOnly(2025, 12, 31)));
    }

    [Fact]
    public void TransferDeadlines_UseConfiguredDatesAndRejectInvalidDates()
    {
        Assert.True(HolidayAdministrationCalculator.IsTransferDeadlineValid(
            HolidayAccountType.Weeks1To5,
            new DateOnly(2026, 11, 30),
            new DateOnly(2026, 12, 31),
            weeks1To5DeadlineMonth: 11,
            weeks1To5DeadlineDay: 30));

        Assert.False(HolidayAdministrationCalculator.IsTransferDeadlineValid(
            HolidayAccountType.Weeks1To5,
            new DateOnly(2026, 11, 30),
            new DateOnly(2026, 12, 31),
            weeks1To5DeadlineMonth: 2,
            weeks1To5DeadlineDay: 30));
    }

    [Fact]
    public void FifthWeekPayout_ProtectsTheFirstFourWeeks()
    {
        var unusedFirstFour = HolidayAdministrationCalculator
            .GetUnusedFirstFourWeeks(185m, 20m);
        var fifthWeekBeforeFourWeeksTaken =
            HolidayAdministrationCalculator.GetFifthWeekPayoutAmount(
                165m,
                185m,
                20m,
                0m);
        var fifthWeekAfterFourWeeksTaken =
            HolidayAdministrationCalculator.GetFifthWeekPayoutAmount(
                37m,
                185m,
                148m,
                0m);
        var transferredFifthWeek =
            HolidayAdministrationCalculator.GetFifthWeekPayoutAmount(
                37m,
                185m,
                148m,
                37m);

        Assert.Equal(128m, unusedFirstFour);
        Assert.Equal(0m, fifthWeekBeforeFourWeeksTaken);
        Assert.Equal(37m, fifthWeekAfterFourWeeksTaken);
        Assert.Equal(0m, transferredFifthWeek);
    }

    [Fact]
    public void Weeks1To5Period_HasSixteenMonthUsageWindow()
    {
        var period = HolidayAccountPeriodCalculator.ForMonth(
            HolidayAccountType.Weeks1To5,
            new DateOnly(2026, 9, 15));

        Assert.Equal(new DateOnly(2026, 9, 1), period.EarningPeriodStart);
        Assert.Equal(new DateOnly(2027, 8, 31), period.EarningPeriodEnd);
        Assert.Equal(new DateOnly(2026, 9, 1), period.UsagePeriodStart);
        Assert.Equal(new DateOnly(2027, 12, 31), period.UsagePeriodEnd);
    }

    [Fact]
    public void Week6Period_IsEarnedOneYearBeforeItsUsageWindow()
    {
        var period = HolidayAccountPeriodCalculator.ForMonth(
            HolidayAccountType.Week6,
            new DateOnly(2026, 2, 1));

        Assert.Equal(new DateOnly(2026, 1, 1), period.EarningPeriodStart);
        Assert.Equal(new DateOnly(2026, 12, 31), period.EarningPeriodEnd);
        Assert.Equal(new DateOnly(2027, 5, 1), period.UsagePeriodStart);
        Assert.Equal(new DateOnly(2028, 4, 30), period.UsagePeriodEnd);
    }

    [Fact]
    public void Weeks1To5Period_InAugustUsesPriorSeptemberEarningYear()
    {
        var period = HolidayAccountPeriodCalculator.ForMonth(
            HolidayAccountType.Weeks1To5,
            new DateOnly(2026, 8, 1));

        Assert.Equal(new DateOnly(2025, 9, 1), period.EarningPeriodStart);
        Assert.Equal(new DateOnly(2026, 8, 31), period.EarningPeriodEnd);
        Assert.Equal(new DateOnly(2026, 12, 31), period.UsagePeriodEnd);
    }

    [Fact]
    public void QualifyingSalary_SumsEffectiveMonthlyRatesAcrossPeriod()
    {
        var salaryHistory = new[]
        {
            new SalaryHistory
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                EffectiveUntil = new DateOnly(2026, 1, 15),
                HolidayQualifyingSalary = 3100m
            },
            new SalaryHistory
            {
                EffectiveFrom = new DateOnly(2026, 1, 16),
                EffectiveUntil = null,
                HolidayQualifyingSalary = 6200m
            }
        };

        var qualifyingSalary = SalaryPeriodCalculator
            .CalculateQualifyingSalary(
                salaryHistory,
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 1, 31));

        Assert.Equal(4700m, qualifyingSalary);
    }

    [Fact]
    public void SalaryCoverage_IdentifiesMissingDaysInPeriod()
    {
        var salaryHistory = new[]
        {
            new SalaryHistory
            {
                EffectiveFrom = new DateOnly(2026, 1, 1),
                EffectiveUntil = new DateOnly(2026, 1, 10),
                HolidayQualifyingSalary = 3100m
            },
            new SalaryHistory
            {
                EffectiveFrom = new DateOnly(2026, 1, 12),
                EffectiveUntil = null,
                HolidayQualifyingSalary = 6200m
            }
        };

        var firstUncoveredDate = SalaryPeriodCalculator.FindFirstUncoveredDate(
            salaryHistory,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 31));

        Assert.Equal(new DateOnly(2026, 1, 11), firstUncoveredDate);
    }
}
