using Finance_Horizon.Enums.Reports;

namespace Finance_Horizon.Models.Reports;

/// <summary>How far a figure moved across a span: from its value at one reading to its value at the next.</summary>
/// <param name="Span">The readings it is measured between.</param>
/// <param name="From">The figure at the span's start.</param>
/// <param name="To">The figure at the span's end, which is where the movement is plotted.</param>
public sealed record Movement(ReportSpan Span, decimal From, decimal To)
{
    /// <summary>Signed, and positive where the figure rose.</summary>
    public decimal Change => To - From;
}

/// <summary>A rolling average at each month it was asked for, and how many months each one averages.</summary>
/// <param name="Averages">A month is absent where nothing in its window was recorded.</param>
/// <param name="MonthsAveraged">
/// For each month in <paramref name="Averages"/>, how many months of its window held a figure.
/// </param>
public sealed record RollingAverage(MonthlySeries Averages, IReadOnlyDictionary<DateTime, int> MonthsAveraged);

/// <summary>Which way a figure is heading, and what that was judged from.</summary>
/// <param name="Change">How far the figure moved across the months judged, added up.</param>
/// <param name="MonthsJudged">How many months of the window held a movement.</param>
public sealed record DirectionJudgement(TrendDirection Direction, decimal Change, int MonthsJudged);

/// <summary>A movement that stood out, and the range a movement usually falls within.</summary>
/// <param name="UsualLow">The lowest movement that would not have stood out.</param>
/// <param name="UsualHigh">The highest movement that would not have stood out.</param>
public sealed record UnusualMovement(Movement Movement, decimal UsualLow, decimal UsualHigh);

/// <summary>The figure a projection starts from: each account's latest figure at the open window, added up.</summary>
/// <param name="Month">The open window's month.</param>
/// <param name="CarriedForward">
/// The accounts not yet recorded for the open window, each counted at its latest figure from an earlier month.
/// </param>
public sealed record ProjectionStart(DateTime Month, decimal Value, IReadOnlyList<CarriedFigure> CarriedForward);

/// <summary>An account's latest figure, counted at a later month it has not been recorded for.</summary>
/// <param name="Month">The month the figure was recorded for.</param>
public sealed record CarriedFigure(string AccountName, DateTime Month, decimal Value);

/// <summary>One month of a projection: where the figure is heading, and how far either way it could run.</summary>
public sealed record ProjectedMonth(DateTime Month, decimal Value, decimal Low, decimal High);
