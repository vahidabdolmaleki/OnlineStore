using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Products;

public sealed class RelationDetailsModel(IHttpClientFactory factory) : PageModel
{
    public int ProductId { get; private set; }
    public int? RelationTypeFilter { get; private set; }
    public EditModel.RelationRow? Relation { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int productId, int relationId, int? relationType, CancellationToken ct)
    {
        if (productId <= 0 || relationId <= 0) return NotFound();
        ProductId = productId;
        RelationTypeFilter = relationType is int type && EditModel.RelationTypes.ContainsKey(type) ? type : null;
        using var client = factory.CreateClient("ShopApi");
        var result = await EditModel.ReadAsync<EditModel.RelationRow>(client, $"api/ProductRelations/{relationId}", ct);
        if (result.Value is { } row && row.Id == relationId && row.ProductId == productId)
            Relation = row;
        else if (result.Status == HttpStatusCode.NotFound || result.Value is not null)
        {
            Response.StatusCode = 404;
            Error = "رابطه برای این محصول پیدا نشد یا حذف شده است.";
        }
        else
        {
            Response.StatusCode = 502;
            Error = result.Status is { } status && (int)status >= 400
                ? $"دریافت جزئیات رابطه انجام نشد (HTTP {(int)status})."
                : "پاسخ معتبر از API جزئیات رابطه دریافت نشد.";
        }
        return Page();
    }
}
