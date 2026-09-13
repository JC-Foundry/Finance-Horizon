using FH.Data.Models;

namespace FH.Data.Helpers;

/// <summary>
/// The snapshot window: which month the application is asking for, and when that changes.
/// </summary>
/// <remarks>
/// In the data library rather than the web application because the rule is the domain's, not a page's. A
/// background job deciding whom to notify has to reach the same answer as the page a user is looking at,
/// and the only way to guarantee that is for both to call this.
/// </remarks>
public static class DateHelper
{
    public const int MinMonth = 1;
    public const int MaxMonth = 12;
    public const int MinYear = 2010;
    public const int MaxYear = 3000;

    public static (ushort year, ushort month) Clamp(ushort year, ushort month)
    {
        year = (ushort)Math.Clamp((double)year, MinYear, MaxYear);
        month = (ushort)Math.Clamp((double)month, MinMonth, MaxMonth);
        return (year, month);
    }

    /// <summary>
    /// The month the open snapshot window records, as the first day of that month.
    /// </summary>
    /// <remarks>
    /// A snapshot day opens a window that runs until the same day of the following month, so until this
    /// month's snapshot day arrives the open window still belongs to last month. With the offset on, the
    /// window records the month before the one it opened in.
    /// <para>
    /// Year and month come back as one value, so a caller cannot read them either side of midnight.
    /// </para>
    /// </remarks>
    public static DateTime GetSnapshotPeriod(SnapshotSettings settings)
        //Server local time: the period is read back as a year and month, which carry no time zone
        => GetSnapshotPeriod(settings, DateTime.Now);

    /// <summary>
    /// The month the open snapshot window recorded on a given day, as the first day of that month.
    /// </summary>
    /// <param name="settings">The snapshot day and offset to work it out from.</param>
    /// <param name="asAt">The day to ask about.</param>
    /// <remarks>
    /// For asking what the application was requesting at some moment in the past, rather than now. Closing
    /// an account answers the month being asked for at the time, which is not the calendar month it happens
    /// to fall in: with a snapshot day of the 31st, closing on 12 September closes the account for August.
    /// <para>
    /// Worked out from the settings as they stand, because nothing records what they were at the time. A
    /// change to the snapshot day therefore moves the window every past closure is measured against, which
    /// can turn a complete month into a part recorded one without a snapshot having been touched.
    /// </para>
    /// </remarks>
    public static DateTime GetSnapshotPeriod(SnapshotSettings settings, DateTime asAt)
    {
        var windowMonth = GetWindowMonth(settings.SnapshotDay, asAt.Date);

        //AddMonths rather than subtracting from the month number, so January rolls back into December
        return settings.OffsetSnapshotMonth
            ? windowMonth.AddMonths(-1)
            : windowMonth;
    }

    /// <summary>
    /// When the open snapshot window closes and the next one opens: the start of next month's snapshot day,
    /// in server local time.
    /// </summary>
    /// <remarks>The offset plays no part. It changes which month a window records, not when it opens.</remarks>
    public static DateTime GetNextWindowOpening(SnapshotSettings settings)
    {
        var nextMonth = GetWindowMonth(settings.SnapshotDay, DateTime.Now.Date).AddMonths(1);
        var day = GetSnapshotDay(settings.SnapshotDay, nextMonth.Year, nextMonth.Month);
        return new DateTime(nextMonth.Year, nextMonth.Month, day, 0, 0, 0, DateTimeKind.Local);
    }

    /// <summary>
    /// The day a snapshot window opens in a given month: the configured day, or the month's last day where
    /// the month is shorter.
    /// </summary>
    public static int GetSnapshotDay(ushort snapshotDay, int year, int month)
        => Math.Min(snapshotDay, DateTime.DaysInMonth(year, month));

    // The month the open window opened in, before any offset: this month once its snapshot day has arrived,
    // otherwise last month.
    private static DateTime GetWindowMonth(ushort snapshotDay, DateTime today)
    {
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        return today.Day >= GetSnapshotDay(snapshotDay, today.Year, today.Month)
            ? thisMonth
            : thisMonth.AddMonths(-1);
    }

    public static string GetMonthDisplay(ushort month)
    {
        if (month < 1 || month > 12)
            return "Invalid Month";
        
        return new DateTime(MinYear, month, 1).ToString("MMMM");
    }

    /// <summary>The month's short name, for somewhere too tight to spell it out.</summary>
    public static string GetMonthShortDisplay(ushort month)
    {
        if (month is < MinMonth or > MaxMonth)
            return "Invalid Month";

        return new DateTime(MinYear, month, 1).ToString("MMM");
    }

    public static ushort GetMonth(ushort currentMonth, bool getNext)
    {
        var month = new DateTime(MinYear, currentMonth, 1);
        return getNext 
            ? (ushort)month.AddMonths(1).Month 
            : (ushort)month.AddMonths(-1).Month;
    }
}
