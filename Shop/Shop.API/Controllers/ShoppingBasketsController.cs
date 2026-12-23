using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.ShoppingBasket;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

// مسئولیت: خواندن و تغییر سبد عضو یا مهمان؛ تغییر اقلام معمولاً سبد به‌روز را برمی‌گرداند.
// مسیر پایه: /api/ShoppingBaskets
[ApiController]
[Route("api/[controller]")]
public class ShoppingBasketsController(IShoppingBasketService service) : ControllerBase
{
    /// <summary>دریافت سبد خرید عضو یا مهمان</summary>
    /// <remarks>سبد را با personId یا guestToken جست‌وجو می‌کند؛ سبد یافت‌نشده یا خالی با ۴۰۴ گزارش می‌شود.</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBasket([FromQuery] int? personId, [FromQuery] string? guestToken)
    {
        var basket = await service.GetBasketAsync(personId, guestToken);
        return basket is null ? NotFound(new { message = "سبد خرید یافت نشد یا خالی است." }) : Ok(basket);
    }

    /// <summary>افزودن قلم به سبد خرید</summary>
    /// <remarks>قلم را با دادهٔ بدنه به سبد اضافه می‌کند؛ موفقیت با سبد به‌روز و خطای سرویس با ۴۰۰ برمی‌گردد.</remarks>
    [HttpPost("items")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddItem([FromBody] AddItemToBasketDto dto)
    {
        try
        {
            var basket = await service.AddItemAsync(dto);
            return Ok(basket);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>تغییر تعداد قلم سبد خرید</summary>
    /// <remarks>تعداد قلم مشخص‌شده با itemId را طبق بدنه تغییر می‌دهد و سبد به‌روز را برمی‌گرداند.</remarks>
    [HttpPut("items/{itemId:int}")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateQuantity(int itemId, [FromBody] UpdateBasketItemQuantityDto dto)
    {
        try
        {
            var basket = await service.UpdateItemQuantityAsync(itemId, dto);
            return Ok(basket);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>حذف یک قلم از سبد خرید</summary>
    /// <remarks>قلم مشخص‌شده را از سبد برمی‌دارد و وضعیت جدید سبد را می‌دهد؛ رد عملیات ۴۰۰ است.</remarks>
    [HttpDelete("items/{itemId:int}")]
    [ProducesResponseType(typeof(BasketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RemoveItem(int itemId)
    {
        try
        {
            var basket = await service.RemoveItemAsync(itemId);
            return Ok(basket);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>خالی‌کردن سبد خرید</summary>
    /// <remarks>همهٔ اقلام سبد را با شناسهٔ سبد پاک می‌کند؛ موفقیت ۲۰۴ و سبد ناموجود ۴۰۴ است.</remarks>
    [HttpDelete("{basketId:int}/clear")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ClearBasket(int basketId)
    {
        var cleared = await service.ClearBasketAsync(basketId);
        return cleared ? NoContent() : NotFound(new { message = "سبد خرید یافت نشد." });
    }
}
