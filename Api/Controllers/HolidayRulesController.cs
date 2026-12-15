using Api.Dtos;
using Infrastructure.Data;
using Infrastructure.Entities;
using LinqToDB;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/rules")]
[Authorize(Policy = "Accounting")]
public class HolidayRulesController : ControllerBase
{
    private readonly AbsenceResourcePlanningDataConnection _db;

    public HolidayRulesController(
        AbsenceResourcePlanningDataConnection db)
    {
        _db = db;
    }

    [HttpGet]
    public ActionResult<IEnumerable<HolidayRuleParameter>> GetParameters()
    {
        return Ok(_db.HolidayRuleParameters
            .OrderBy(p => p.Key)
            .ThenBy(p => p.EffectiveFrom)
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<HolidayRuleParameter>> SetParameter(
        RuleParameterRequest request)
    {
        if (request.DecimalValue == null &&
            string.IsNullOrWhiteSpace(request.TextValue))
        {
            return BadRequest("A decimal or text parameter value is required.");
        }

        if (request.DecimalValue.HasValue &&
            !string.IsNullOrWhiteSpace(request.TextValue))
        {
            return BadRequest(
                "A rule parameter must use either a decimal or text value, not both.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.EffectiveFrom < today)
        {
            return BadRequest(
                "Rules cannot be backdated. Add a new effective date today or later.");
        }

        var existing = _db.HolidayRuleParameters
            .FirstOrDefault(p =>
                p.Key == request.Key &&
                p.EffectiveFrom == request.EffectiveFrom);

        if (existing != null)
        {
            if (existing.DecimalValue == request.DecimalValue &&
                existing.TextValue == request.TextValue)
            {
                return Ok(existing);
            }

            if (HasBeenUsedSince(existing.EffectiveFrom))
            {
                return Conflict(
                    "This effective-dated rule has already been used. Add a later effective date instead.");
            }

            using var transaction = _db.BeginTransaction();
            existing.DecimalValue = request.DecimalValue;
            existing.TextValue = request.TextValue;
            await _db.UpdateAsync(existing);
            await MarkCustomRulesActive();
            transaction.Commit();
        }
        else
        {
            existing = new HolidayRuleParameter
            {
                Key = request.Key.Trim(),
                DecimalValue = request.DecimalValue,
                TextValue = request.TextValue,
                EffectiveFrom = request.EffectiveFrom
            };
            using var transaction = _db.BeginTransaction();
            await _db.InsertAsync(existing);
            await MarkCustomRulesActive();
            transaction.Commit();
        }

        return Ok(existing);
    }

    [HttpGet("presets")]
    public ActionResult<IEnumerable<HolidayRulePreset>> GetPresets()
    {
        var presets = _db.HolidayRulePresets.ToList();

        if (presets.Count == 0)
        {
            presets =
            [
                new HolidayRulePreset
                {
                    Name = "Ferieloven (minimum)",
                    Description = "Five weeks under the Holiday Act."
                },
                new HolidayRulePreset
                {
                    Name = "Ferieloven + 6. ferieuge (KL 05.11 model)",
                    Description = "Business Esbjerg five-week plus sixth-week model."
                },
                new HolidayRulePreset
                {
                    Name = "Ferieloven + feriefridage",
                    Description = "Holiday Act with collective-agreement extra days."
                },
                new HolidayRulePreset
                {
                    Name = "Hourly-paid staff",
                    Description = "Percentage holiday pay instead of paid time off."
                }
            ];
        }

        return Ok(presets);
    }

    [HttpPost("presets/{name}/apply")]
    public async Task<IActionResult> ApplyPreset(
        string name,
        [FromQuery] DateOnly? effectiveFrom)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startDate = effectiveFrom ?? today;
        if (startDate < today)
        {
            return BadRequest(
                "A preset cannot be applied retroactively. Choose an effective date today or later.");
        }

        var presetName = name.Trim();
        var preset = _db.HolidayRulePresets
            .FirstOrDefault(p => p.Name == presetName);
        if (preset == null)
        {
            return NotFound("The requested rule preset does not exist.");
        }

        var parameters = GetPresetParameters(presetName, startDate);
        if (parameters == null)
        {
            return BadRequest("The requested rule preset is not supported.");
        }

        using var transaction = _db.BeginTransaction();
        foreach (var parameter in parameters)
        {
            var existing = _db.HolidayRuleParameters
                .FirstOrDefault(p =>
                    p.Key == parameter.Key &&
                    p.EffectiveFrom == parameter.EffectiveFrom);

            if (existing == null)
            {
                await _db.InsertAsync(parameter);
            }
            else if (existing.DecimalValue != parameter.DecimalValue ||
                     existing.TextValue != parameter.TextValue)
            {
                if (HasBeenUsedSince(existing.EffectiveFrom))
                {
                    return Conflict(
                        $"Rule '{parameter.Key}' has already been used since {existing.EffectiveFrom:yyyy-MM-dd}; choose a later effective date.");
                }

                existing.DecimalValue = parameter.DecimalValue;
                existing.TextValue = parameter.TextValue;
                await _db.UpdateAsync(existing);
            }
        }

        await _db.HolidayRulePresets
            .Where(p => p.IsActive)
            .Set(p => p.IsActive, false)
            .UpdateAsync();
        await _db.HolidayRulePresets
            .Where(p => p.Name == presetName)
            .Set(p => p.IsActive, true)
            .UpdateAsync();

        transaction.Commit();
        return Ok(new
        {
            preset.Name,
            ParametersApplied = parameters.Count
        });
    }

    private List<HolidayRuleParameter>? GetPresetParameters(
        string name,
        DateOnly effectiveFrom)
    {
        var values = new List<HolidayRuleParameter>
        {
            Parameter("weeks_1_5_days_per_month", 2.08m, effectiveFrom),
            Parameter("full_time_hours_per_week", 37m, effectiveFrom),
            Parameter("holiday_supplement_base_percent", 1m, effectiveFrom),
            Parameter("holiday_supplement_raised_percent", 1.48m, effectiveFrom),
            Parameter("weeks_1_5_payout_percent", 12.5m, effectiveFrom),
            Parameter("main_holiday_working_days", 15m, effectiveFrom),
            Parameter("main_holiday_notice_months", 3m, effectiveFrom),
            Parameter("other_holiday_notice_months", 1m, effectiveFrom),
            Parameter("weeks_1_5_transfer_deadline_month", 12m, effectiveFrom),
            Parameter("weeks_1_5_transfer_deadline_day", 31m, effectiveFrom),
            Parameter("week_6_transfer_deadline_month", 9m, effectiveFrom),
            Parameter("week_6_transfer_deadline_day", 30m, effectiveFrom)
        };

        switch (name)
        {
            case "Ferieloven (minimum)":
                values.Add(Parameter("week_6_enabled", 0m, effectiveFrom));
                break;
            case "Ferieloven + 6. ferieuge (KL 05.11 model)":
                values.Add(Parameter("week_6_enabled", 1m, effectiveFrom));
                values.Add(Parameter(
                    "week_6_hours_per_month",
                    3.083m,
                    effectiveFrom));
                values.Add(Parameter("week_6_payout_percent", 2.5m, effectiveFrom));
                break;
            case "Ferieloven + feriefridage":
                values.Add(Parameter("week_6_enabled", 0m, effectiveFrom));
                values.Add(Parameter(
                    "feriefridage_days_per_year",
                    5m,
                    effectiveFrom));
                break;
            case "Hourly-paid staff":
                values.Add(Parameter("week_6_enabled", 1m, effectiveFrom));
                values.Add(Parameter(
                    "week_6_hours_per_month",
                    3.083m,
                    effectiveFrom));
                values.Add(Parameter("week_6_payout_percent", 2.5m, effectiveFrom));
                values.Add(Parameter(
                    "holiday_pay_method",
                    "percentage",
                    effectiveFrom));
                break;
            default:
                return null;
        }

        return values;
    }

    private bool HasBeenUsedSince(DateOnly effectiveFrom)
    {
        var effectiveStart = new DateTimeOffset(
            effectiveFrom.ToDateTime(TimeOnly.MinValue),
            TimeSpan.Zero);
        return _db.HolidayAccountTransactions.Any(
                   transaction => transaction.TransactionDate >= effectiveFrom) ||
               _db.HolidayPayouts.Any(
                   payout => payout.TriggerDate >= effectiveFrom) ||
               _db.HolidayRequests.Any(
                   request => request.SubmittedAt >= effectiveStart);
    }

    private async Task MarkCustomRulesActive()
    {
        await _db.HolidayRulePresets
            .Where(p => p.IsActive)
            .Set(p => p.IsActive, false)
            .UpdateAsync();

        var customPreset = _db.HolidayRulePresets
            .FirstOrDefault(p => p.Name == "Custom rules");
        if (customPreset == null)
        {
            await _db.InsertAsync(new HolidayRulePreset
            {
                Name = "Custom rules",
                Description = "Administrator-defined effective-dated rules.",
                IsActive = true
            });
        }
        else
        {
            await _db.HolidayRulePresets
                .Where(p => p.Name == customPreset.Name)
                .Set(p => p.IsActive, true)
                .UpdateAsync();
        }
    }

    private static HolidayRuleParameter Parameter(
        string key,
        decimal value,
        DateOnly effectiveFrom)
    {
        return new HolidayRuleParameter
        {
            Key = key,
            DecimalValue = value,
            EffectiveFrom = effectiveFrom
        };
    }

    private static HolidayRuleParameter Parameter(
        string key,
        string value,
        DateOnly effectiveFrom)
    {
        return new HolidayRuleParameter
        {
            Key = key,
            TextValue = value,
            EffectiveFrom = effectiveFrom
        };
    }
}
