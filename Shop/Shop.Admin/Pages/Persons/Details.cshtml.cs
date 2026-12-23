using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Persons;

public sealed class DetailsModel(IWebHostEnvironment environment, IHttpClientFactory clients) : PageModel
{
    public IndexModel.PersonRow? Person { get; private set; }
    public List<AddressRow>? Addresses { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        if (!IndexModel.IsAvailable(environment, HttpContext) || id <= 0) return NotFound();
        Response.Headers.CacheControl = "no-store";
        using var client = clients.CreateClient("ShopApi");
        try
        {
            using var response = await client.GetAsync($"api/Persons/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return NotFound();
            response.EnsureSuccessStatusCode();
            Person = await response.Content.ReadFromJsonAsync<IndexModel.PersonRow>(cancellationToken: ct);
        }
        catch (Exception ex) when (IsLoadError(ex, ct)) { return Page(); }
        if (Person is null) return Page();
        try
        {
            Addresses = await client.GetFromJsonAsync<List<AddressRow>>($"api/Persons/{id}/addresses", ct);
            Addresses = Addresses?.Where(a => a.PersonId == id).OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id).ToList();
        }
        catch (Exception ex) when (IsLoadError(ex, ct)) { Addresses = null; }
        return Page();
    }

    private static bool IsLoadError(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !ct.IsCancellationRequested);

    public sealed record AddressRow(int Id, int PersonId, int AddressDetailsId, string? Title, string? ReceiverName,
        string? ReceiverPhone, bool IsDefault, int StateCityId, string? Street, string? Alley, string? Number,
        string? Unit, string? PostalCode, string? Description, decimal? Latitude, decimal? Longitude);
}
