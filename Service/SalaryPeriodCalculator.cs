using Infrastructure.Entities;

namespace Service;

public static class SalaryPeriodCalculator
{
    public static DateOnly? FindFirstUncoveredDate(
        IEnumerable<SalaryHistory> salaryHistory,
        DateOnly periodStart,
        DateOnly periodEnd)
    {
        ArgumentNullException.ThrowIfNull(salaryHistory);

        if (periodStart > periodEnd)
        {
            throw new ArgumentException(
                "The salary period start cannot be after its end.");
        }

        var records = salaryHistory.ToList();
        for (var date = periodStart; date <= periodEnd; date = date.AddDays(1))
        {
            var covered = records.Any(record =>
                record.EffectiveFrom <= date &&
                (record.EffectiveUntil == null ||
                 record.EffectiveUntil >= date));

            if (!covered)
            {
                return date;
            }
        }

        return null;
    }

    public static decimal CalculateQualifyingSalary(
        IEnumerable<SalaryHistory> salaryHistory,
        DateOnly periodStart,
        DateOnly periodEnd)
    {
        ArgumentNullException.ThrowIfNull(salaryHistory);

        if (periodStart > periodEnd)
        {
            throw new ArgumentException(
                "The salary period start cannot be after its end.");
        }

        var records = salaryHistory.ToList();
        var total = 0m;

        for (var date = periodStart; date <= periodEnd; date = date.AddDays(1))
        {
            var salary = records
                .Where(record =>
                    record.EffectiveFrom <= date &&
                    (record.EffectiveUntil == null ||
                     record.EffectiveUntil >= date))
                .OrderByDescending(record => record.EffectiveFrom)
                .FirstOrDefault();

            if (salary == null)
            {
                continue;
            }

            total += salary.HolidayQualifyingSalary /
                     DateTime.DaysInMonth(date.Year, date.Month);
        }

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }
}
