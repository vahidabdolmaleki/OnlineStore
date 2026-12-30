using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Warehouses;

public sealed class IndexModel(IHttpClientFactory factory, ILogger<IndexModel> logger) : PageModel
{
    public WarehouseInput WarehouseForm { get; set; } = new();
    public ReceiptInput Receipt { get; set; } = new();
    [TempData] public string? Notice { get; set; }
    public List<string> Errors { get; } = new();
    public Warehouse[] Warehouses { get; private set; } = [];
    public Product[] Products { get; private set; } = [];
    public Variant[] Variants { get; private set; } = [];
    public Stock[]? Balances { get; private set; }
    public MovementPage? Movements { get; private set; }
    public int WarehouseId { get; private set; }
    public int ProductId { get; private set; }
    public int MovementPageNumber { get; private set; }

    public Task<IActionResult> OnGetAsync(int warehouseId, int productId, int movementPage, CancellationToken ct)
        => LoadAsync(warehouseId, productId, movementPage, ct);

    public async Task<IActionResult> OnPostWarehouseAsync([Bind(Prefix = "WarehouseForm")] WarehouseInput input, CancellationToken ct)
    {
        WarehouseForm = input;
        if (ModelState.IsValid && await PostAsync("api/Warehouses/VvVvVv", WarehouseForm, ct))
        {
            Notice = "انبار ثبت شد.";
            return RedirectToPage("./Index");
        }
        return await LoadAsync(0, 0, 1, ct);
    }

    public async Task<IActionResult> OnPostReceiveAsync([Bind(Prefix = "Receipt")] ReceiptInput input, CancellationToken ct)
    {
        Receipt = input;
        if (ModelState.IsValid && await PostAsync($"api/Warehouses/{Receipt.WarehouseId}/stock/receive",
            new { Receipt.ProductId, Receipt.ProductVariantId, Receipt.Quantity, Receipt.Description }, ct))
        {
            Notice = "ورود کالا ثبت شد.";
            return RedirectToPage("./Index", new { warehouseId = Receipt.WarehouseId, productId = Receipt.ProductId });
        }
        return await LoadAsync(Receipt.WarehouseId, Receipt.ProductId, 1, ct);
    }

    public async Task<IActionResult> OnPostCorrectAsync(int warehouseId, int movementId, int productId, int movementPage,
        [Bind(Prefix = "Correction")] CorrectionInput input, CancellationToken ct)
    {
        if (ModelState.IsValid && warehouseId > 0 && movementId > 0 &&
            await PostAsync($"api/Warehouses/{warehouseId}/stock/movements/{movementId}", input, ct, HttpMethod.Put))
        {
            Notice = "اصلاح ورود کالا ثبت شد.";
            return RedirectToPage("./Index", new { warehouseId, productId, movementPage });
        }
        return await LoadAsync(warehouseId, productId, movementPage, ct);
    }

    public static string MovementLabel(string type) => type switch
    {
        "Purchase" => "خرید (ورود کالا)", "Sale" => "فروش", "Return" => "مرجوعی",
        "Adjustment" => "اصلاح موجودی", "TransferIn" => "انتقال ورودی", "TransferOut" => "انتقال خروجی",
        "Reservation" => "رزرو", "ReservationRelease" => "آزادسازی رزرو", _ => "نوع نامشخص"
    };

    private async Task<IActionResult> LoadAsync(int warehouseId, int productId, int movementPage, CancellationToken ct)
    {
        using var client = factory.CreateClient("ShopApi");
        Warehouses = await ReadAsync<Warehouse[]>(client, "api/Warehouses", "انبارها", ct) ?? [];
        WarehouseId = Warehouses.Any(x => x.Id == warehouseId) ? warehouseId : Warehouses.FirstOrDefault()?.Id ?? 0;
        if (WarehouseId == 0) return Page();
        Products = await ReadAsync<Product[]>(client, "api/Products", "محصولات", ct) ?? [];
        ProductId = Products.Any(x => x.Id == productId) ? productId : 0;
        if (ProductId > 0)
            Variants = await ReadAsync<Variant[]>(client, $"api/Products/{ProductId}/variants", "تنوع‌های محصول", ct) ?? [];
        MovementPageNumber = Math.Clamp(movementPage, 1, 1_000_000);
        Balances = await ReadAsync<Stock[]>(client, $"api/Warehouses/{WarehouseId}/stock", "موجودی", ct);
        Movements = await ReadAsync<MovementPage>(client, $"api/Warehouses/{WarehouseId}/stock/movements?page={MovementPageNumber}&pageSize=20", "گردش انبار", ct);
        return Page();
    }

    public string ProductLabel(int id) => Products.FirstOrDefault(x => x.Id == id)?.Name ?? $"محصول {id}";

    private async Task<T?> ReadAsync<T>(HttpClient client, string path, string label, CancellationToken ct) where T : class
    {
        try
        {
            using var response = await client.GetAsync(path, ct);
            if (!response.IsSuccessStatusCode)
            {
                Errors.Add($"دریافت {label} انجام نشد (HTTP {(int)response.StatusCode}).");
                return null;
            }
            return await response.Content.ReadFromJsonAsync<T>(ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is (HttpRequestException or OperationCanceledException or JsonException))
        {
            logger.LogWarning(ex, "Warehouse read failed: {Path}", path);
            Errors.Add($"دریافت {label} انجام نشد.");
            return null;
        }
    }

    private async Task<bool> PostAsync(string path, object payload, CancellationToken ct, HttpMethod? method = null)
    {
        try
        {
            using var client = factory.CreateClient("ShopApi");
            using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(payload) };
            using var response = await client.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return true;
            var message = $"ثبت انجام نشد (HTTP {(int)response.StatusCode}).";
            if ((int)response.StatusCode is 400 or 404 or 409 or 422)
            {
                try
                {
                    var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
                    if (body.ValueKind == JsonValueKind.Object && body.TryGetProperty("message", out var value) && value.ValueKind == JsonValueKind.String)
                        message = value.GetString() ?? message;
                }
                catch (JsonException) { }
            }
            if ((int)response.StatusCode >= 500) message = "نتیجهٔ ثبت مشخص نیست؛ پیش از ثبت دوباره گردش انبار را بررسی کنید.";
            Errors.Add(message);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is (HttpRequestException or OperationCanceledException))
        {
            logger.LogWarning(ex, "Warehouse write failed: {Path}", path);
            Errors.Add("نتیجهٔ ثبت مشخص نیست؛ پیش از ثبت دوباره فهرست انبارها یا گردش انبار را بررسی کنید.");
        }
        return false;
    }

    public sealed class WarehouseInput
    {
        [Required(ErrorMessage = "نام انبار را وارد کنید."), StringLength(200)] public string Title { get; set; } = "";
        [Required(ErrorMessage = "کد انبار را وارد کنید."), StringLength(50)] public string Code { get; set; } = "";
        [StringLength(1000)] public string? Description { get; set; }
    }
    public sealed class ReceiptInput
    {
        [Range(1, int.MaxValue)] public int WarehouseId { get; set; }
        [Range(1, int.MaxValue)] public int ProductId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "تنوع کالا را انتخاب کنید.")] public int ProductVariantId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "تعداد ورود باید بیشتر از صفر باشد.")] public int Quantity { get; set; } = 1;
        [StringLength(500)] public string? Description { get; set; }
    }
    public sealed record Warehouse(int Id, string Title, string Code);
    public sealed record Product(int Id, string Name);
    public sealed record Variant(int Id, string? Sku);
    public sealed record Stock(int ProductId, int ProductVariantId, int Quantity, int ReservedQuantity, int AvailableQuantity);
    public sealed record Movement(int Id, int ProductId, int ProductVariantId, string TransactionType, int Quantity, string? Description, int? ReferenceId, string? ReferenceType, long? EffectiveQuantity);
    public sealed class CorrectionInput
    {
        [Required, Range(0, int.MaxValue)] public int? Quantity { get; set; }
        [Required, StringLength(500)] public string Reason { get; set; } = "";
    }
    public sealed record MovementPage(bool HasNextPage, Movement[] Items);
}
