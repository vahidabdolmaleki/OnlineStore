using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Orders;
using Shop.Application.Interfaces;
using Shop.Domain.Enums;
using System.Security.Claims;

namespace Shop.API.Controllers;

[Route("api/[controller]")]
// مسئولیت: چرخهٔ سفارش از ثبت و پرداخت تا ارسال، تحویل و اصلاح وضعیت. منطق تجاری در سرویس سفارش است.
// مسیر پایه: /api/Orders
[ApiController]
public class OrdersController(IOrderService orderService) : ControllerBase
{
    /// <summary>فهرست سفارش‌ها با امکان فیلتر</summary>
    /// <remarks>فهرست سفارش‌ها را با فیلترهای OrderFilterDto از Query می‌خواند؛ خطای شناخته‌شدهٔ سرویس ۴۰۰ است.</remarks>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] OrderFilterDto filter)
    {
        try
        {
            var result = await orderService.GetOrdersAsync(filter);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }



    /// <summary>ثبت سفارش از سبد خرید</summary>
    /// <remarks>با دادهٔ CheckoutDto سفارش ثبت می‌کند و شناسهٔ آن را برمی‌گرداند. در نسخهٔ فعلی شناسهٔ شخص موقتاً ۱ است.</remarks>
    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutDto checkoutDto)
    {
        //todo در مراحل بعدی احراز هویت با JWT، آیدی کاربر از توکن خوانده می‌شود
        // فعلاً برای تست، یک مقدار ثابت یا از هدر می‌گیریم
        // int personId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");


        try
        {
        // فعلاً برای تست سریع، فرض می‌کنیم کاربر ۱ است (بعداً با سیستم لاگین جایگزین کنید)
            int personId = 1;
            var orderId = await orderService.CheckoutAsync(personId, checkoutDto);
            return Ok(new { OrderId = orderId, Message = "سفارش با موفقیت ثبت شد." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "خطایی در ثبت سفارش رخ داد.", Details = ex.Message });
        }
    }
    /// <summary>ثبت پرداخت سفارش</summary>
    /// <remarks>پرداخت را برای شناسهٔ سفارش و با اطلاعات PayOrderDto به سرویس واگذار می‌کند؛ رد درخواست ۴۰۰ است.</remarks>
    [HttpPost("{orderId:int}/pay(پرداخت)")]
    public async Task<IActionResult> Pay(int orderId, [FromBody] PayOrderDto payDto)
    {
        try
        {
            await orderService.MarkPaidAsync(orderId, payDto.Method, payDto.ReferenceId);
            return Ok(new { message = "پرداخت با موفقیت ثبت شد." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>ثبت ارسال و کد مرسوله</summary>
    /// <remarks>اطلاعات ارسال را برای سفارش ثبت می‌کند و پیام ثبت کد مرسوله می‌دهد.</remarks>
    [HttpPost("{orderId:int}/ship")]
    public async Task<IActionResult> Ship(int orderId, [FromBody] ShipOrderDto shipDto)
    {
        await orderService.MarkShippedAsync(orderId, shipDto.TrackingCode, shipDto.CourierName);
        return Ok(new { message = "کد مرسوله ثبت شد." });
    }

    /// <summary>ثبت تحویل سفارش</summary>
    /// <remarks>تحویل سفارش را ثبت می‌کند؛ اگر سرویس عملیات را نپذیرد، پاسخ ۴۰۰ است.</remarks>
    [HttpPost("{orderId:int}/deliver")]
    public async Task<IActionResult> Deliver(int orderId)
    {
        try
        {
            await orderService.MarkDeliveredAsync(orderId);
            return Ok(new { message = "سفارش تحویل داده شد." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }


    /// <summary>جزئیات سفارش</summary>
    /// <remarks>جزئیات یک سفارش را با شناسهٔ آن از سرویس می‌گیرد و در بدنهٔ پاسخ برمی‌گرداند.</remarks>
    [HttpGet("{orderId:int}/details")]
    public async Task<IActionResult> Details(int orderId)
    {
        var details = await orderService.GetOrderDetailsAsync(orderId);
        return Ok(details);
    }
    /// <summary>
    /// ویرایش یا تصحیح کد مرسوله پستی و شرکت حمل
    /// </summary>
    [HttpPut("{orderId:int}/shipping")]
    public async Task<IActionResult> UpdateShipping(int orderId, [FromBody] UpdateShippingDto dto)
    {
        try
        {
            await orderService.UpdateShippingInfoAsync(orderId, dto);
            return Ok(new { Message = "اطلاعات مرسوله با موفقیت به‌روزرسانی شد." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }
    public sealed record UndoDeliveryRequest(string? Reason);

    //[Authorize(Policy = "ManageOrders")]
    /// <summary>واگرد تحویل سفارش</summary>
    /// <remarks>ثبت تحویل را با دلیل ارسالی واگرد می‌کند؛ موفقیت ۲۰۴ است و شناسهٔ عامل فعلاً مقدار موقت ۱ دارد.</remarks>
    [HttpPost("{id:int}/undo-delivery")]
    public async Task<IActionResult> UndoDelivery(int id,[FromBody] UndoDeliveryRequest request)
    {
        //todo OAuth
        //var personIdClaim = User.FindFirst("person_id")?.Value;
        var personId = 1;
        //if (!int.TryParse(personIdClaim, out var personId) || personId <= 0)
        //    return Forbid();

        try
        {
            await orderService.UndoDeliveryAsync(id, request.Reason, personId);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
    /// <summary>واگرد ارسال سفارش (محیط توسعه)</summary>
    /// <remarks>ثبت ارسال را با دلیل ارسالی واگرد می‌کند؛ فقط در Development فعال است و در موفقیت ۲۰۴ می‌دهد.</remarks>
    [HttpPost("{id:int}/undo-shipment")]
    public async Task<IActionResult> UndoShipment(
    int id,
    [FromBody] UndoDeliveryRequest request,
    [FromServices] IWebHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        const int testManagerPersonId = 1;

        try
        {
            await orderService.UndoShipmentAsync(
                id,
                request.Reason,
                testManagerPersonId);

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// ثبت مراحل آماده‌سازی سفارش
    /// </summary>
    [HttpPut("{orderId:int}/status")]
    public async Task<IActionResult> ChangeOrderStatus(int orderId, [FromQuery] OrderStatus newStatus)
    {
        try
        {
            await orderService.UpdateOrderStatusAsync(orderId, newStatus);
            return Ok(new { Message = $"وضعیت سفارش با موفقیت به '{newStatus}' تغییر یافت." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }


}
