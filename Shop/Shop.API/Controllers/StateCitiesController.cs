using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.StateCities;
using Shop.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Shop.API.Controllers;

[Route("api/[controller]")]
// مسئولیت: دادهٔ مرجع استان‌ها و شهرها برای انتخاب موقعیت؛ این کنترلر عملیات نوشتن ندارد.
// مسیر پایه: /api/StateCities
[ApiController]
public class StateCitiesController(ShopDbContext context) : ControllerBase
{
    /// <summary>فهرست استان‌ها و شهرها</summary>
    /// <remarks>فهرست دادهٔ استان/شهر را از پایگاه داده می‌خواند و به شکل StateCityDto برمی‌گرداند.</remarks>
    [HttpGet]
    public async Task<ActionResult<List<StateCityDto>>> GetAll()
    {
        // واکشی کل لیست به صورت ساده
        var data = await context.StateCities
            .AsNoTracking()
            .Select(x => new StateCityDto(x.Id, x.Title, x.ParentId))
            .ToListAsync();

        return Ok(data);
    }
}
    