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

    /// <summary>What direction are my current accounts heading?</summary>
    public const string CurrentAccountsDirection = "current-accounts-direction";

    /// <summary>What is the long term trajectory of my savings?</summary>
    public const string SavingsTrajectory = "savings-trajectory";

    /// <summary>What is the long term trajectory of my current accounts?</summary>
    public const string CurrentAccountsTrajectory = "current-accounts-trajectory";

    /// <summary>What is the long term trajectory of what I owe?</summary>
    public const string CardsTrajectory = "cards-trajectory";

    /// <summary>How settled have my savings been?</summary>
    public const string SavingsSettled = "savings-settled";

    /// <summary>How settled have my current accounts been?</summary>
    public const string CurrentAccountsSettled = "current-accounts-settled";

    /// <summary>How settled has what I owe been?</summary>
    public const string CardsSettled = "cards-settled";

    /// <summary>Am I consistently overdrawn?</summary>
    public const string ConsistentlyOverdrawn = "consistently-overdrawn";
}
