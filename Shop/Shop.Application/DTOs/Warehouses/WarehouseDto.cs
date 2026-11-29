namespace Shop.Application.DTOs.Warehouses;

public class WarehouseDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? AddressId { get; set; }

    public DateTime CreateDateUtc { get; set; }

    public DateTime? EditDateUtc { get; set; }
}
