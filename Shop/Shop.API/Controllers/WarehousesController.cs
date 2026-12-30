using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Warehouses;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WarehousesController(IWarehouseService warehouseService)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var warehouses = await warehouseService.GetAllAsync();
        return Ok(warehouses);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (id <= 0)
            return BadRequest(new { message = "شناسه انبار نامعتبر است." });

        var warehouse = await warehouseService.GetByIdAsync(id);

        if (warehouse is null)
            return NotFound(new { message = "انبار یافت نشد." });

        return Ok(warehouse);
    }

    [HttpPost("VvVvVv")]
    public async Task<IActionResult> Create([FromBody] CreateWarehouseDto dto)
    {
        var result = await warehouseService.CreateAsync(dto);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Data!.Id },
            result.Data);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateWarehouseDto dto)
    {
        if (id <= 0)
            return BadRequest(new { message = "شناسه انبار نامعتبر است." });

        var result = await warehouseService.UpdateAsync(id, dto);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(new { message = result.Message });
    }
    [HttpPost("{id:int}/stock/receive")]
    public async Task<IActionResult> ReceiveStock(
    [FromRoute] int id,
    [FromBody] ReceiveStockDto dto,
    [FromServices] IWarehouseStockService warehouseStockService)
    {
        var result = await warehouseStockService.ReceiveAsync(id, dto);

        return StatusCode(result.StatusCode, new { message = result.Message });
    }
    public sealed record ReceiptCorrection(int? Quantity, string? Reason);

    [HttpPut("{id:int}/stock/movements/{movementId:int}")]
    public async Task<IActionResult> CorrectReceipt(int id, int movementId, [FromBody] ReceiptCorrection dto,
        [FromServices] IWarehouseStockService service)
    {
        if (!dto.Quantity.HasValue) return BadRequest(new { message = "تعداد صحیح را وارد کنید." });
        var result = await service.CorrectReceiptAsync(id, movementId, dto.Quantity.Value, dto.Reason ?? "");
        return StatusCode(result.StatusCode, new { message = result.Message });
    }

    [HttpGet("{id:int}/stock")]
    public async Task<IActionResult> GetStock(
    [FromRoute] int id,
    [FromServices] IWarehouseStockService warehouseStockService)
    {
        var stock = await warehouseStockService.GetStockAsync(id);

        if (stock is null)
            return NotFound(new { message = "انبار یافت نشد یا غیرفعال است." });

        return Ok(stock);
    }
    [HttpGet("{id:int}/stock/movements")]
    public async Task<IActionResult> GetMovements(
    [FromRoute] int id,
    [FromServices] IWarehouseStockService warehouseStockService,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
    {
        if (id <= 0 || page is < 1 or > 1_000_000 || pageSize is < 1 or > 100)
        {
            return BadRequest(new
            {
                message = "شناسه انبار باید مثبت، شماره صفحه بین ۱ و ۱٬۰۰۰٬۰۰۰ و اندازه صفحه بین ۱ و ۱۰۰ باشد."
            });
        }

        var result = await warehouseStockService.GetMovementsAsync(id, page, pageSize);

        if (result is null)
            return NotFound(new { message = "انبار یافت نشد یا غیرفعال است." });

        return Ok(result);
    }

}
