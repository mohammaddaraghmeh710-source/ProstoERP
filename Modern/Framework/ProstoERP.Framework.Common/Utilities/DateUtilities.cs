namespace ProstoERP.Framework.Common.Utilities;

public static class DateUtilities
{
    public static (DateTime StartOfWeek, DateTime EndOfWeek) GetWeekRange(int weekStartDay = 1)
    {
        // Validate input (1 = Sunday, 2 = Monday)
        if (weekStartDay != 1 && weekStartDay != 2)
            throw new ArgumentException("Invalid week start day. Use 1 for Sunday or 2 for Monday.",
                nameof(weekStartDay));

        var today = DateTime.UtcNow.Date; // Use UTC to be consistent, or DateTime.Now if local
        var currentDayOfWeek = (int)today.DayOfWeek; // Sunday=0, Monday=1, ..., Saturday=6

        // Adjust because user wants Sunday=1, Monday=2
        var desiredStart = weekStartDay == 1 ? 0 : 1;

        // Calculate difference to week start
        var diff = (7 + (currentDayOfWeek - desiredStart)) % 7;

        var startOfWeek = today.AddDays(-diff);
        var endOfWeek = startOfWeek.AddDays(6);

        return (startOfWeek, endOfWeek);
    }

    public static bool IsValidWeekRange(DateTime from, DateTime to, int weekStartDay = 1)
    {
        // Validate input (1 = Sunday, 2 = Monday)
        if (weekStartDay != 1 && weekStartDay != 2)
            throw new ArgumentException("Invalid week start day. Use 1 for Sunday or 2 for Monday.",
                nameof(weekStartDay));

        // Normalize input dates (ignore time)
        from = from.Date;
        to = to.Date;

        // Calculate expected range based on 'from'
        var currentDayOfWeek = (int)from.DayOfWeek;
        var desiredStart = weekStartDay == 1 ? 0 : 1;
        var diff = (7 + (currentDayOfWeek - desiredStart)) % 7;

        var expectedStart = from.AddDays(-diff);
        var expectedEnd = expectedStart.AddDays(6);

        return from == expectedStart && to == expectedEnd;
    }

    public static List<(DateTime StartOfWeek, DateTime EndOfWeek)> GetFutureWeeksRange(int numberOfWeeks,
        int weekStartDay = 1)
    {
        // Validate input (1 = Sunday, 2 = Monday)
        if (weekStartDay != 1 && weekStartDay != 2)
            throw new ArgumentException("Invalid week start day. Use 1 for Sunday or 2 for Monday.",
                nameof(weekStartDay));

        var (currentStart, currentEnd) = GetWeekRange(weekStartDay);

        var result = new List<(DateTime StartOfWeek, DateTime EndOfWeek)>();

        for (var i = 1; i <= numberOfWeeks; i++)
        {
            var start = currentStart.AddDays(i * 7);
            var end = currentEnd.AddDays(i * 7);
            result.Add((start, end));
        }

        return result;
    }

    public static string FormatDateRange(DateTimeOffset from, DateTimeOffset to)
    {
        return $"{from.ToString("yyyy-MM-dd")} - {to.ToString("yyyy-MM-dd")}";
    }
}
