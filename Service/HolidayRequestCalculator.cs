using Infrastructure.Entities;

namespace Service;

public class HolidayRequestCalculator
{
    public List<HolidayRequestDay> Calculate(
        Guid employeeId,
        DateOnly startDate,
        DateOnly endDate,
        HolidayAccountType accountType,
        IEnumerable<EmployeeWorkSchedule> workSchedules,
        IEnumerable<NonWorkingDay> nonWorkingDays)
    {
        if (startDate > endDate)
        {
            throw new ArgumentException(
                "The start date cannot be after the end date.");
        }

        ArgumentNullException.ThrowIfNull(workSchedules);
        ArgumentNullException.ThrowIfNull(nonWorkingDays);

        var schedules = workSchedules.ToList();
        var daysOff = nonWorkingDays.ToList();

        var result = new List<HolidayRequestDay>();

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            if (date.DayOfWeek == DayOfWeek.Saturday ||
                date.DayOfWeek == DayOfWeek.Sunday)
            {
                continue;
            }

            if (daysOff.Any(day => day.Date == date))
            {
                continue;
            }

            var matchingSchedules = schedules
                .Where(schedule =>
                    schedule.EmployeeId == employeeId &&
                    schedule.DayOfWeek == date.DayOfWeek &&
                    schedule.EffectiveFrom <= date &&
                    (schedule.EffectiveUntil == null ||
                     schedule.EffectiveUntil >= date))
                .ToList();

            if (matchingSchedules.Count != 1)
            {
                throw new InvalidOperationException(
                    $"Expected exactly one active work schedule for {date}.");
            }

            var schedule = matchingSchedules[0];

            if (schedule.WorkingHours < 0)
            {
                throw new InvalidOperationException(
                    $"Working hours cannot be negative for {date}.");
            }

            if (schedule.WorkingHours == 0)
            {
                continue;
            }

            var requestDay = new HolidayRequestDay
            {
                Date = date
            };

            if (accountType == HolidayAccountType.Weeks1To5)
            {
                requestDay.DaysDeducted = 1;
            }
            else if (accountType == HolidayAccountType.Week6)
            {
                requestDay.HoursDeducted = schedule.WorkingHours;
            }
            else
            {
                throw new ArgumentOutOfRangeException(
                    nameof(accountType),
                    "Unknown holiday account type.");
            }

            result.Add(requestDay);
        }

        return result;
    }
}
