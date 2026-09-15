namespace Finance_Horizon.Models.Verdicts;

/// <summary>
/// Every question's id: a fixed slug.
/// </summary>
/// <remarks>
/// Fixed strings, as report and signal ids are, so a question can be named in code without a lookup.
/// </remarks>
public static class QuestionIdDictionary
{
    /// <summary>Is my wealth accumulating?</summary>
    public const string WealthAccumulating = "wealth-accumulating";

    /// <summary>Are my savings actually growing?</summary>
    public const string SavingsGrowing = "savings-growing";

    /// <summary>Am I becoming more reliant on credit?</summary>
    public const string CreditReliance = "credit-reliance";

    /// <summary>Is my credit usage under control?</summary>
    public const string CreditUnderControl = "credit-under-control";

    /// <summary>Are my finances more stable than they were?</summary>
    public const string MoreStable = "more-stable";

    /// <summary>Has my financial position improved recently?</summary>
    public const string ImprovedRecently = "improved-recently";

    /// <summary>Am I better off than this time last year?</summary>
    public const string BetterThanLastYear = "better-than-last-year";

    /// <summary>Is this recent change a real trend or just a blip?</summary>
    public const string TrendOrBlip = "trend-or-blip";

    /// <summary>Is my financial momentum improving or weakening?</summary>
    public const string Momentum = "momentum";

    /// <summary>Is my current trajectory sustainable?</summary>
    public const string Sustainable = "sustainable";

    /// <summary>Are my recurring commitments becoming a problem?</summary>
    public const string CommitmentsProblem = "commitments-problem";

    /// <summary>Are rising commitments affecting my progress?</summary>
    public const string CommitmentsAffectingProgress = "commitments-affecting-progress";

    /// <summary>Am I recovering from a recent setback?</summary>
    public const string RecoveringFromSetback = "recovering-from-setback";

    /// <summary>Am I on course to improve over the next year?</summary>
    public const string OnCourseToImprove = "on-course-to-improve";

    /// <summary>Is my financial picture genuinely changing?</summary>
    public const string PictureChanging = "picture-changing";
}
