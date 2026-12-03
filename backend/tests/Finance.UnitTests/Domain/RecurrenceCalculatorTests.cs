using Finance.Api.Domain;
using Finance.Api.Entities;

namespace Finance.UnitTests.Domain;

public sealed class RecurrenceCalculatorTests
{
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    [Fact]
    public void Monthly_on_the_31st_clamps_to_short_months_and_returns_to_the_31st()
    {
        var start = D(2026, 1, 31);
        Assert.Equal(D(2026, 2, 28), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, 1));
        Assert.Equal(D(2026, 3, 31), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, 2));
        Assert.Equal(D(2026, 4, 30), RecurrenceCalculator.Occurrence(start, RecurrenceFrequency.Monthly, 3));
    }

    [Fact]
    public void Leap_year_february_gets_the_29th()
    {
        Assert.Equal(D(2028, 2, 29), RecurrenceCalculator.Occurrence(D(2028, 1, 30), RecurrenceFrequency.Monthly, 1));
        Assert.Equal(D(2028, 2, 29), RecurrenceCalculator.NextAfter(D(2027, 12, 31), RecurrenceFrequency.Monthly, D(2028, 1, 31)));
    }

    [Fact]
    public void Weekly_steps_by_seven_days_across_years()
    {
        Assert.Equal(D(2027, 1, 5), RecurrenceCalculator.NextAfter(D(2026, 12, 29), RecurrenceFrequency.Weekly, D(2026, 12, 29)));
        Assert.Equal(D(2027, 1, 5), RecurrenceCalculator.NextAfter(D(2026, 12, 29), RecurrenceFrequency.Weekly, D(2027, 1, 4)));
    }

    [Theory]
    [InlineData(2026, 3, 10, 2026, 3, 10)] // on an occurrence
    [InlineData(2026, 3, 11, 2026, 4, 10)] // just after
    [InlineData(2025, 12, 1, 2026, 1, 10)] // before the start
    public void First_on_or_after(int y, int m, int d, int ey, int em, int ed) =>
        Assert.Equal(D(ey, em, ed), RecurrenceCalculator.FirstOnOrAfter(D(2026, 1, 10), RecurrenceFrequency.Monthly, D(y, m, d)));

    [Fact]
    public void Due_catches_up_every_missed_occurrence_and_moves_the_next_run_past_today()
    {
        var start = D(2026, 1, 31);
        var due = RecurrenceCalculator.Due(start, RecurrenceFrequency.Monthly, start, D(2026, 5, 15));

        Assert.Equal([D(2026, 1, 31), D(2026, 2, 28), D(2026, 3, 31), D(2026, 4, 30)], due.Dates);
        Assert.Equal(D(2026, 5, 31), due.NextRunDate);
    }

    [Fact]
    public void Due_is_empty_before_the_next_run_and_includes_today()
    {
        var start = D(2026, 3, 1);
        Assert.Empty(RecurrenceCalculator.Due(start, RecurrenceFrequency.Weekly, start, D(2026, 2, 28)).Dates);
        var today = RecurrenceCalculator.Due(start, RecurrenceFrequency.Weekly, start, start);
        Assert.Equal([start], today.Dates);
        Assert.Equal(D(2026, 3, 8), today.NextRunDate);
    }

    [Fact]
    public void Catch_up_is_capped()
    {
        var due = RecurrenceCalculator.Due(D(2000, 1, 1), RecurrenceFrequency.Weekly, D(2000, 1, 1), D(2026, 1, 1));
        Assert.Equal(RecurrenceCalculator.MaxCatchUp, due.Dates.Count);
        Assert.Equal(RecurrenceCalculator.NextAfter(D(2000, 1, 1), RecurrenceFrequency.Weekly, due.Dates[^1]), due.NextRunDate);
    }
}
