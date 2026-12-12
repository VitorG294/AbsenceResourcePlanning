
using Infrastructure.Entities;
using Service;

namespace UnitTests;

public class HolidayRequestCalculatorTests
{
    private readonly HolidayRequestCalculator _calculator = new();

    [Fact]
    public void Calculate_Weeks1To5_DeductsOneDayPerWorkingDay()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);
        var nonWorkingDays = new List<NonWorkingDay>();

        var result = _calculator.Calculate(
            employeeId,
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 1, 9),
            HolidayAccountType.Weeks1To5,
            schedules,
            nonWorkingDays);

        Assert.Equal(5, result.Count);
        Assert.All(result, day =>
        {
            Assert.Equal(1, day.DaysDeducted);
            Assert.Equal(0, day.HoursDeducted);
        });
    }

    [Fact]
    public void Calculate_SkipsWeekendsAndNonWorkingDays()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);

        var nonWorkingDays = new List<NonWorkingDay>
        {
            new()
            {
                Date = new DateOnly(2026, 1, 7),
                Name = "Public Holiday",
                Type = NonWorkingDayType.PublicHoliday
            }
        };

        var result = _calculator.Calculate(
            employeeId,
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 1, 11),
            HolidayAccountType.Weeks1To5,
            schedules,
            nonWorkingDays);

        Assert.Equal(4, result.Count);
        Assert.DoesNotContain(
            result,
            day => day.Date == new DateOnly(2026, 1, 7));

        Assert.DoesNotContain(
            result,
            day => day.Date.DayOfWeek == DayOfWeek.Saturday ||
                   day.Date.DayOfWeek == DayOfWeek.Sunday);
    }

    [Fact]
    public void Calculate_Week6_UsesScheduledWorkingHours()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);
        var nonWorkingDays = new List<NonWorkingDay>();

        var result = _calculator.Calculate(
            employeeId,
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 1, 9),
            HolidayAccountType.Week6,
            schedules,
            nonWorkingDays);

        Assert.Equal(5, result.Count);
        Assert.Equal(37m, result.Sum(day => day.HoursDeducted));

        Assert.All(result, day =>
        {
            Assert.Equal(0, day.DaysDeducted);
        });
    }

    [Fact]
    public void Calculate_StartDateAfterEndDate_ThrowsException()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);
        var nonWorkingDays = new List<NonWorkingDay>();

        Assert.Throws<ArgumentException>(() =>
            _calculator.Calculate(
                employeeId,
                new DateOnly(2026, 1, 9),
                new DateOnly(2026, 1, 5),
                HolidayAccountType.Weeks1To5,
                schedules,
                nonWorkingDays));
    }

    [Fact]
    public void Calculate_MissingWorkSchedule_ThrowsException()
    {
        var employeeId = Guid.NewGuid();
        var schedules = new List<EmployeeWorkSchedule>();
        var nonWorkingDays = new List<NonWorkingDay>();

        Assert.Throws<InvalidOperationException>(() =>
            _calculator.Calculate(
                employeeId,
                new DateOnly(2026, 1, 5),
                new DateOnly(2026, 1, 5),
                HolidayAccountType.Weeks1To5,
                schedules,
                nonWorkingDays));
    }

    [Fact]
    public void Calculate_PartTimeEmployee_DeductsOnlyScheduledWorkingDays()
    {
        var employeeId = Guid.NewGuid();

        var schedules = new List<EmployeeWorkSchedule>
        {
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Monday,
                WorkingHours = 4,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Tuesday,
                WorkingHours = 0,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Wednesday,
                WorkingHours = 4,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Thursday,
                WorkingHours = 0,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Friday,
                WorkingHours = 4,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            }
        };

        var result = _calculator.Calculate(
            employeeId,
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 1, 9),
            HolidayAccountType.Weeks1To5,
            schedules,
            new List<NonWorkingDay>());

        Assert.Equal(3, result.Count);

        Assert.Equal(
            new[]
            {
                DayOfWeek.Monday,
                DayOfWeek.Wednesday,
                DayOfWeek.Friday
            },
            result.Select(day => day.Date.DayOfWeek));
    }

    [Fact]
    public void Calculate_ZeroWorkingHours_SkipsDay()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);

        schedules[0].WorkingHours = 0;

        var result = _calculator.Calculate(
            employeeId,
            new DateOnly(2026, 1, 5),
            new DateOnly(2026, 1, 5),
            HolidayAccountType.Weeks1To5,
            schedules,
            new List<NonWorkingDay>());

        Assert.Empty(result);
    }

    [Fact]
    public void Calculate_NegativeWorkingHours_ThrowsException()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);

        schedules[0].WorkingHours = -1;

        Assert.Throws<InvalidOperationException>(() =>
            _calculator.Calculate(
                employeeId,
                new DateOnly(2026, 1, 5),
                new DateOnly(2026, 1, 5),
                HolidayAccountType.Weeks1To5,
                schedules,
                new List<NonWorkingDay>()));
    }

    [Fact]
    public void Calculate_MultipleActiveSchedules_ThrowsException()
    {
        var employeeId = Guid.NewGuid();
        var schedules = CreateWeekdaySchedules(employeeId);

        schedules.Add(new EmployeeWorkSchedule
        {
            EmployeeId = employeeId,
            DayOfWeek = DayOfWeek.Monday,
            WorkingHours = 4,
            EffectiveFrom = new DateOnly(2026, 1, 1)
        });

        Assert.Throws<InvalidOperationException>(() =>
            _calculator.Calculate(
                employeeId,
                new DateOnly(2026, 1, 5),
                new DateOnly(2026, 1, 5),
                HolidayAccountType.Weeks1To5,
                schedules,
                new List<NonWorkingDay>()));
    }

    private static List<EmployeeWorkSchedule> CreateWeekdaySchedules(
        Guid employeeId)
    {
        return new List<EmployeeWorkSchedule>
        {
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Monday,
                WorkingHours = 7.5m,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Tuesday,
                WorkingHours = 7.5m,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Wednesday,
                WorkingHours = 7.5m,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Thursday,
                WorkingHours = 7.5m,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new()
            {
                EmployeeId = employeeId,
                DayOfWeek = DayOfWeek.Friday,
                WorkingHours = 7m,
                EffectiveFrom = new DateOnly(2026, 1, 1)
            }
        };
    }
}
