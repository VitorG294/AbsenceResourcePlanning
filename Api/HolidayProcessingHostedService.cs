using Infrastructure.Data;
using Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Service;

namespace Api;

public sealed class HolidayProcessingHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<HolidayProcessingHostedService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception,
                    "Automatic holiday accrual and deadline processing failed.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<AbsenceResourcePlanningDbContext>();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await RunMonthlyAccrualAsync(db, today, cancellationToken);
        await ProcessDeadlinesAsync(db, today, cancellationToken);
    }

    private static async Task RunMonthlyAccrualAsync(
        AbsenceResourcePlanningDbContext db,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var month = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var monthEnd = month.AddMonths(1).AddDays(-1);

        var employees = await db.Employees
            .Where(e =>
                e.EmploymentStartDate <= monthEnd &&
                (e.EmploymentEndDate == null ||
                 e.EmploymentEndDate >= month))
            .ToListAsync(cancellationToken);

        foreach (var employee in employees)
        {
            var firstDay = employee.EmploymentStartDate > month
                ? employee.EmploymentStartDate
                : month;
            var lastDay = employee.EmploymentEndDate.HasValue &&
                          employee.EmploymentEndDate.Value < monthEnd
                ? employee.EmploymentEndDate.Value
                : monthEnd;

            if (firstDay > lastDay)
            {
                continue;
            }

            var schedules = await db.EmployeeWorkSchedules
                .Where(s =>
                    s.EmployeeId == employee.EmployeeId &&
                    s.EffectiveFrom <= monthEnd &&
                    (s.EffectiveUntil == null ||
                     s.EffectiveUntil >= month))
                .ToListAsync(cancellationToken);

            var scheduledHoursPerWeek = schedules
                .GroupBy(s => s.DayOfWeek)
                .Sum(g => g
                    .Where(s =>
                        s.EffectiveFrom <= monthEnd &&
                        (s.EffectiveUntil == null ||
                         s.EffectiveUntil >= month))
                    .OrderByDescending(s => s.EffectiveFrom)
                    .First().WorkingHours);

            var calendarDays = DateTime.DaysInMonth(month.Year, month.Month);
            var employedDays =
                lastDay.DayNumber - firstDay.DayNumber + 1;
            var fraction = (decimal)employedDays / calendarDays;

            var daysPerMonth = GetParameter(
                db,
                "weeks_1_5_days_per_month",
                month,
                2.08m);
            var week6PerMonth = GetParameter(
                db,
                "week_6_hours_per_month",
                month,
                3.083m);
            var fullTimeHours = GetParameter(
                db,
                "full_time_hours_per_week",
                month,
                37m);

            var period1 = HolidayAccountPeriodCalculator.ForMonth(
                HolidayAccountType.Weeks1To5,
                month);
            var account1 = await db.HolidayAccounts.FirstOrDefaultAsync(a =>
                a.EmployeeId == employee.EmployeeId &&
                a.AccountType == HolidayAccountType.Weeks1To5 &&
                a.EarningPeriodStart == period1.EarningPeriodStart,
                cancellationToken);

            if (account1 == null)
            {
                account1 = new HolidayAccount
                {
                    EmployeeId = employee.EmployeeId,
                    AccountType = HolidayAccountType.Weeks1To5,
                    Balance = 0,
                    EarningPeriodStart = period1.EarningPeriodStart,
                    EarningPeriodEnd = period1.EarningPeriodEnd,
                    UsagePeriodStart = period1.UsagePeriodStart,
                    UsagePeriodEnd = period1.UsagePeriodEnd
                };
                db.HolidayAccounts.Add(account1);
                await db.SaveChangesAsync(cancellationToken);
            }

            var description1 =
                $"Monthly accrual for {month:yyyy-MM}.";
            if (!await db.HolidayAccountTransactions.AnyAsync(t =>
                t.HolidayAccountId == account1.HolidayAccountId &&
                t.TransactionType == HolidayTransactionType.Accrual &&
                t.Description == description1,
                cancellationToken))
            {
                var accrual1 = HolidayAdministrationCalculator
                    .CalculateWeeks1To5AccrualHours(
                        daysPerMonth,
                        scheduledHoursPerWeek,
                        fullTimeHours,
                        fraction);

                account1.Balance += accrual1;
                account1.EarnedInCurrentPeriod += accrual1;
                db.HolidayAccountTransactions.Add(
                    new HolidayAccountTransaction
                    {
                        HolidayAccountId = account1.HolidayAccountId,
                        TransactionType = HolidayTransactionType.Accrual,
                        Amount = accrual1,
                        TransactionDate = monthEnd,
                        Description = description1
                    });
            }

            var week6Enabled = GetParameter(
                db,
                "week_6_enabled",
                month,
                1m);

            if (week6Enabled >= 1m)
            {
                var period6 = HolidayAccountPeriodCalculator.ForMonth(
                    HolidayAccountType.Week6,
                    month);
                var account6 = await db.HolidayAccounts
                    .FirstOrDefaultAsync(a =>
                        a.EmployeeId == employee.EmployeeId &&
                        a.AccountType == HolidayAccountType.Week6 &&
                        a.EarningPeriodStart == period6.EarningPeriodStart,
                        cancellationToken);

                if (account6 == null)
                {
                    account6 = new HolidayAccount
                    {
                        EmployeeId = employee.EmployeeId,
                        AccountType = HolidayAccountType.Week6,
                        Balance = 0,
                        EarningPeriodStart = period6.EarningPeriodStart,
                        EarningPeriodEnd = period6.EarningPeriodEnd,
                        UsagePeriodStart = period6.UsagePeriodStart,
                        UsagePeriodEnd = period6.UsagePeriodEnd
                    };
                    db.HolidayAccounts.Add(account6);
                    await db.SaveChangesAsync(cancellationToken);
                }

                var description6 =
                    $"Monthly sixth-week accrual for {month:yyyy-MM}.";
                if (!await db.HolidayAccountTransactions.AnyAsync(t =>
                    t.HolidayAccountId == account6.HolidayAccountId &&
                    t.TransactionType == HolidayTransactionType.Accrual &&
                    t.Description == description6,
                    cancellationToken))
                {
                    var accrual6 = HolidayAdministrationCalculator
                        .CalculateWeek6AccrualHours(
                            week6PerMonth,
                            scheduledHoursPerWeek,
                            fullTimeHours,
                            fraction);

                    account6.Balance += accrual6;
                    account6.EarnedInCurrentPeriod += accrual6;
                    db.HolidayAccountTransactions.Add(
                        new HolidayAccountTransaction
                        {
                            HolidayAccountId = account6.HolidayAccountId,
                            TransactionType = HolidayTransactionType.Accrual,
                            Amount = accrual6,
                            TransactionDate = monthEnd,
                            Description = description6
                        });
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task ProcessDeadlinesAsync(
        AbsenceResourcePlanningDbContext db,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var week6Accounts = await db.HolidayAccounts
            .Where(a =>
                a.AccountType == HolidayAccountType.Week6 &&
                a.UsagePeriodEnd < today &&
                a.Balance > 0)
            .ToListAsync(cancellationToken);

        foreach (var account in week6Accounts)
        {
            await SettleTransfersAsync(db, account, cancellationToken);

            var exists = await db.HolidayPayouts.AnyAsync(p =>
                p.EmployeeId == account.EmployeeId &&
                p.AccountType == HolidayAccountType.Week6 &&
                p.Trigger == HolidayPayoutTrigger.Week6Deadline &&
                p.TriggerDate == account.UsagePeriodEnd,
                cancellationToken);

            if (!exists)
            {
                if (account.Balance > 0)
                {
                    db.HolidayPayouts.Add(CreatePayout(
                        db,
                        account,
                        HolidayPayoutTrigger.Week6Deadline,
                        account.UsagePeriodEnd,
                        account.Balance,
                        HolidayPayoutDestination.Direct));
                }
            }
        }

        var fifthWeekAccounts = await db.HolidayAccounts
            .Where(a =>
                a.AccountType == HolidayAccountType.Weeks1To5 &&
                a.UsagePeriodEnd < today &&
                a.Balance > 0)
            .ToListAsync(cancellationToken);

        foreach (var account in fifthWeekAccounts)
        {
            await SettleTransfersAsync(db, account, cancellationToken);

            var earned = HolidayAdministrationCalculator
                .GetTotalFundedAmount(account);
            var firstFourUnused =
                HolidayAdministrationCalculator.GetUnusedFirstFourWeeks(
                    earned,
                    account.TakenInCurrentPeriod);
            var firstFourAmount = Math.Min(
                account.Balance,
                firstFourUnused);
            var fifthWeekAmount =
                HolidayAdministrationCalculator.GetFifthWeekPayoutAmount(
                    account.Balance,
                    earned,
                    account.TakenInCurrentPeriod,
                    0m);

            var firstFourPayoutExists = await db.HolidayPayouts.AnyAsync(p =>
                p.EmployeeId == account.EmployeeId &&
                p.AccountType == HolidayAccountType.Weeks1To5 &&
                p.Trigger == HolidayPayoutTrigger.UnusedFirstFourWeeks &&
                p.TriggerDate == account.UsagePeriodEnd,
                cancellationToken);

            if (!firstFourPayoutExists && firstFourAmount > 0)
            {
                db.HolidayPayouts.Add(CreatePayout(
                    db,
                    account,
                    HolidayPayoutTrigger.UnusedFirstFourWeeks,
                    account.UsagePeriodEnd,
                    firstFourAmount,
                    HolidayPayoutDestination.HolidayFund));
            }

            var fifthWeekPayoutExists = await db.HolidayPayouts.AnyAsync(p =>
                p.EmployeeId == account.EmployeeId &&
                p.AccountType == HolidayAccountType.Weeks1To5 &&
                p.Trigger == HolidayPayoutTrigger.FifthWeekDeadline &&
                p.TriggerDate == account.UsagePeriodEnd,
                cancellationToken);

            if (!fifthWeekPayoutExists && fifthWeekAmount > 0)
            {
                db.HolidayPayouts.Add(CreatePayout(
                    db,
                    account,
                    HolidayPayoutTrigger.FifthWeekDeadline,
                    account.UsagePeriodEnd,
                    fifthWeekAmount,
                    HolidayPayoutDestination.Direct));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static HolidayPayout CreatePayout(
        AbsenceResourcePlanningDbContext db,
        HolidayAccount account,
        HolidayPayoutTrigger trigger,
        DateOnly triggerDate,
        decimal balanceAtTrigger,
        HolidayPayoutDestination destination)
    {
        var employee = db.Employees.FirstOrDefault(e =>
            e.EmployeeId == account.EmployeeId)
            ?? throw new InvalidOperationException(
                $"Employee {account.EmployeeId} for holiday account {account.HolidayAccountId} was not found.");
        var salaryPeriodStart = account.EarningPeriodStart >
                                employee.EmploymentStartDate
            ? account.EarningPeriodStart
            : employee.EmploymentStartDate;
        var salaryPeriodEnd = employee.EmploymentEndDate.HasValue &&
                              employee.EmploymentEndDate.Value <
                              account.EarningPeriodEnd
            ? employee.EmploymentEndDate.Value
            : account.EarningPeriodEnd;
        var salaryHistory = db.SalaryHistories
            .Where(s =>
                s.EmployeeId == account.EmployeeId &&
                s.EffectiveFrom <= salaryPeriodEnd &&
                (s.EffectiveUntil == null ||
                 s.EffectiveUntil >= salaryPeriodStart))
            .ToList();
        decimal salary;
        if (salaryPeriodStart > salaryPeriodEnd)
        {
            salary = 0m;
        }
        else
        {
            var missingDate = SalaryPeriodCalculator.FindFirstUncoveredDate(
                salaryHistory,
                salaryPeriodStart,
                salaryPeriodEnd);
            if (missingDate.HasValue)
            {
                throw new InvalidOperationException(
                    $"Salary history for employee {account.EmployeeId} is missing on {missingDate:yyyy-MM-dd}; the holiday payout cannot be calculated.");
            }

            salary = SalaryPeriodCalculator.CalculateQualifyingSalary(
                salaryHistory,
                salaryPeriodStart,
                salaryPeriodEnd);
        }

        var percentageKey = account.AccountType ==
            HolidayAccountType.Weeks1To5
            ? "weeks_1_5_payout_percent"
            : "week_6_payout_percent";
        var percentageFallback = account.AccountType ==
            HolidayAccountType.Weeks1To5
            ? 12.5m
            : 2.5m;
        var percentage = GetParameter(
            db,
            percentageKey,
            account.EarningPeriodEnd,
            percentageFallback);
        var supplement = GetParameter(
                db,
                "holiday_supplement_base_percent",
                account.EarningPeriodEnd,
                1m) +
            GetParameter(
                db,
                "holiday_supplement_raised_percent",
                account.EarningPeriodEnd,
                0m);
        var earned = HolidayAdministrationCalculator
            .GetTotalFundedAmount(account);

        return new HolidayPayout
        {
            HolidayAccountId = account.HolidayAccountId,
            EmployeeId = account.EmployeeId,
            AccountType = account.AccountType,
            Trigger = trigger,
            BalanceAtTrigger = balanceAtTrigger,
            AmountDkk =
                HolidayAdministrationCalculator.CalculateLiabilityDkk(
                    salary,
                    balanceAtTrigger,
                    earned,
                    percentage,
                    supplement),
            PercentageUsed = percentage,
            TriggerDate = triggerDate,
            Status = HolidayPayoutStatus.Pending,
            Destination = destination
        };
    }

    private static async Task SettleTransfersAsync(
        AbsenceResourcePlanningDbContext db,
        HolidayAccount source,
        CancellationToken cancellationToken)
    {
        var agreements = await db.HolidayTransferAgreements
            .Where(a =>
                a.EmployeeId == source.EmployeeId &&
                a.AccountType == source.AccountType &&
                a.FromPeriodEnd == source.EarningPeriodEnd &&
                a.SettledAmount < a.TransferredAmount)
            .OrderBy(a => a.AgreementDate)
            .ToListAsync(cancellationToken);

        var outstanding = agreements
            .Sum(a => a.TransferredAmount - a.UsedAmount - a.SettledAmount);
        if (outstanding <= 0)
        {
            return;
        }

        if (outstanding > source.Balance)
        {
            throw new InvalidOperationException(
                $"Unsettled transfer amount for account {source.HolidayAccountId} exceeds its remaining balance.");
        }

        var nextPeriod = HolidayAccountPeriodCalculator.ForMonth(
            source.AccountType,
            source.EarningPeriodEnd.AddDays(1));
        var destination = await db.HolidayAccounts.FirstOrDefaultAsync(a =>
            a.EmployeeId == source.EmployeeId &&
            a.AccountType == source.AccountType &&
            a.EarningPeriodStart == nextPeriod.EarningPeriodStart,
            cancellationToken);

        if (destination == null)
        {
            destination = new HolidayAccount
            {
                EmployeeId = source.EmployeeId,
                AccountType = source.AccountType,
                EarningPeriodStart = nextPeriod.EarningPeriodStart,
                EarningPeriodEnd = nextPeriod.EarningPeriodEnd,
                UsagePeriodStart = nextPeriod.UsagePeriodStart,
                UsagePeriodEnd = nextPeriod.UsagePeriodEnd
            };
            db.HolidayAccounts.Add(destination);
        }

        var remaining = outstanding;
        foreach (var agreement in agreements)
        {
            if (remaining <= 0)
            {
                break;
            }

            var amount = Math.Min(
                agreement.TransferredAmount -
                agreement.UsedAmount -
                agreement.SettledAmount,
                remaining);
            agreement.SettledAmount += amount;
            remaining -= amount;

            db.HolidayAccountTransactions.Add(new HolidayAccountTransaction
            {
                HolidayAccountId = source.HolidayAccountId,
                TransactionType = HolidayTransactionType.Transfer,
                Amount = -amount,
                TransactionDate = source.UsagePeriodEnd,
                Description =
                    $"Transfer agreement {agreement.HolidayTransferAgreementId} settled to the next earning period."
            });
            db.HolidayAccountTransactions.Add(new HolidayAccountTransaction
            {
                HolidayAccountId = destination.HolidayAccountId,
                TransactionType = HolidayTransactionType.Transfer,
                Amount = amount,
                TransactionDate = source.UsagePeriodEnd,
                Description =
                    $"Transfer agreement {agreement.HolidayTransferAgreementId} received from the prior earning period."
            });
        }

        source.Balance -= outstanding;
        destination.Balance += outstanding;
        destination.TransferredIn += outstanding;
    }

    private static decimal GetParameter(
        AbsenceResourcePlanningDbContext db,
        string key,
        DateOnly date,
        decimal fallback)
    {
        return db.HolidayRuleParameters
            .Where(p =>
                p.Key == key &&
                p.EffectiveFrom <= date)
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(p => p.DecimalValue)
            .FirstOrDefault() ?? fallback;
    }
}
