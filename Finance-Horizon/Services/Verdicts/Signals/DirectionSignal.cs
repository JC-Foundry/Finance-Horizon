using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Which way each type is heading: its total's average monthly movement over the horizon against how much it usually
/// swings.
/// </summary>
/// <remarks>
/// The Dashboard trend tiles' judgement, made on the total as recorded rather than on its rolling average.
/// </remarks>
public class DirectionSignal : PositionSignal
{
    public DirectionSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.Direction,
        "Direction",
        "How far the total moved over the last few months, against how far its usual monthly swing alone could have carried it.",
        SignalKind.Direction,
        // An average gives up how the months ran, but reads them unsmoothed, so it sits between a comparison and the rest
        SignalWeight.Medium,
        SignalHorizons.All)
    {
        ReportId = ReportIdDictionary.Movement
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
        => MeasureDirection(context, context.Total);
}
