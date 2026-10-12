namespace Bookself.Helpers;

public static class TruncateDateTimeHelper
{
    public static DateTime TruncateToMilliseconds(this DateTime dateTime)
    {
        return dateTime.AddTicks(-(dateTime.Ticks % TimeSpan.TicksPerMillisecond));
    }
}