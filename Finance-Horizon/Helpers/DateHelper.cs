using Finance_Horizon.Models;

namespace Finance_Horizon.Helpers;

public static class DateHelper
{
    public const int MinMonth = 1;
    public const int MaxMonth = 12;
    public const int MinYear = 2010;
    public const int MaxYear = 3000;
    
    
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
    {
        //Server local time: the period is read back as a year and month, which carry no time zone
        var windowMonth = GetWindowMonth(settings.SnapshotDay, DateTime.Now.Date);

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

    public static ushort GetMonth(ushort currentMonth, bool getNext)
    {
        var month = new DateTime(MinYear, currentMonth, 1);
        return getNext 
            ? (ushort)month.AddMonths(1).Month 
            : (ushort)month.AddMonths(-1).Month;
    }
}
