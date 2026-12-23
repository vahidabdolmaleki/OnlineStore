using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Enums;
using Shop.Persistence.Context;

namespace Shop.API.Controllers;

// مسئولیت: درآمد ریالی پرداخت‌های اینترنتی موفق و فعال، بر اساس زمان پرداخت و مرز روز تهران؛ گزارش به‌خودی‌خود بازپرداخت را محاسبه نمی‌کند.
// مسیر پایه: /api/reports
[ApiController]
[Route("api/reports")]
public sealed class ReportsController(ShopDbContext db) : ControllerBase
{
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");

    /// <summary>جمع درآمد و تعداد پرداخت‌های آنلاین موفق روزانه</summary>
    /// <remarks>جمع مبلغ و تعداد پرداخت‌ها را برای date میلادی می‌دهد؛ اگر تاریخ ارسال نشود، روز جاری تهران مبناست.</remarks>
    [HttpGet("daily-revenue")]
    public async Task<ActionResult<DailyRevenueResponse>> GetDailyRevenue(
        [FromQuery] DateOnly? date, CancellationToken cancellationToken) =>
        await GetReportAsync(date, false, cancellationToken);

    /// <summary>جزئیات پرداخت‌های آنلاین موفق روزانه</summary>
    /// <remarks>همان گزارش روزانه را به همراه ردیف پرداخت‌های واجد شرایط برمی‌گرداند؛ date در Query اختیاری است.</remarks>
    [HttpGet("daily-revenue/details")]
    public async Task<ActionResult<DailyRevenueResponse>> GetDailyRevenueDetails(
        [FromQuery] DateOnly? date, CancellationToken cancellationToken) =>
        await GetReportAsync(date, true, cancellationToken);

    private async Task<ActionResult<DailyRevenueResponse>> GetReportAsync(
        DateOnly? date, bool includeDetails, CancellationToken cancellationToken)
    {
        var day = date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Tehran));
        if (day.Year is 1 or 9999)
            return BadRequest("Date is outside the supported range.");

        var start = StartOfDayUtc(day);
        var end = StartOfDayUtc(day.AddDays(1));
        var payments = db.Payments.Where(p => p.IsActive && p.Method == PaymentMethod.Online
            && p.Status == PaymentStatus.Paid && p.PaidAtUtc >= start && p.PaidAtUtc < end);

        if (includeDetails)
        {
            var rows = await payments
                .GroupBy(p => new { p.OrderId, p.Order.OrderNumber })
                .Select(g => new DailyRevenueOrder(g.Key.OrderId, g.Key.OrderNumber,
                    g.Sum(p => p.Amount), g.LongCount()))
                .ToListAsync(cancellationToken);
            rows.Sort((a, b) => b.OrderId.CompareTo(a.OrderId));
            return Ok(new DailyRevenueResponse(day, rows.Sum(r => r.AmountRials),
                rows.Sum(r => r.PaymentCount)) { Orders = rows });
        }

        var totals = await payments
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Sum(p => p.Amount), Count = g.LongCount() })
            .SingleOrDefaultAsync(cancellationToken);

        return Ok(new DailyRevenueResponse(day, totals?.Total ?? 0m, totals?.Count ?? 0L));
    }

    private static DateTime StartOfDayUtc(DateOnly day)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        // Some historical Tehran days skipped midnight when daylight saving began.
        while (Tehran.IsInvalidTime(local)) local = local.AddMinutes(1);
        return Tehran.IsAmbiguousTime(local)
            ? new DateTimeOffset(local, Tehran.GetAmbiguousTimeOffsets(local).Max()).UtcDateTime
            : TimeZoneInfo.ConvertTimeToUtc(local, Tehran);
    }
}

public sealed record DailyRevenueResponse(DateOnly Date, decimal TotalAmountRials, long SuccessfulPaymentCount)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<DailyRevenueOrder>? Orders { get; init; }
}

public sealed record DailyRevenueOrder(int OrderId, string OrderNumber, decimal AmountRials, long PaymentCount);
