using System.Globalization;

namespace Shop.Admin;

public static class TehranDate
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
    public static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
    public static string Stamp(DateTime utc)
    {
        if (utc.Year < 1000) return "—";
        var local = Local(utc);
        var calendar = new PersianCalendar();
        return FormattableString.Invariant($"{calendar.GetYear(local):0000}/{calendar.GetMonth(local):00}/{calendar.GetDayOfMonth(local):00} – {local:HH:mm}");
    }
}
