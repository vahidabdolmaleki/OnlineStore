using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Shop.Admin.Pages.Persons;

public sealed class IndexModel(IWebHostEnvironment environment, IHttpClientFactory clients, ILogger<IndexModel> logger) : PageModel
{
    private const int PageSize = 20;
    [BindProperty(SupportsGet = true)] public string? Query { get; set; }
    [BindProperty(SupportsGet = true)] public int? TypeId { get; set; }
    [BindProperty(SupportsGet = true)] public int Number { get; set; } = 1;
    public int Pages { get; private set; }
    public int Total { get; private set; }
    public bool Failed { get; private set; }
    public IReadOnlyList<PersonRow> Rows { get; private set; } = [];
    public IReadOnlyList<PersonRow> Types { get; private set; } = [];

    public static bool IsAvailable(IWebHostEnvironment environment, HttpContext context) =>
        environment.IsDevelopment() && context.Connection.RemoteIpAddress is { } ip &&
        IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip) &&
        context.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!IsAvailable(environment, HttpContext)) return NotFound();
        Response.Headers.CacheControl = "no-store";
        try
        {
            using var client = clients.CreateClient("ShopApi");
            var people = await client.GetFromJsonAsync<List<PersonRow>>("api/Persons", ct) ?? throw new InvalidOperationException("Empty persons response");
            Types = people.DistinctBy(p => p.PersonTypeId).OrderBy(p => p.PersonTypeTitle).ToList();
            var terms = Normalize(Query is { Length: > 100 } ? Query[..100] : Query).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var matches = people.Where(p => !TypeId.HasValue || p.PersonTypeId == TypeId).Where(p =>
            {
                var text = Normalize($"{p.FirstName} {p.LastName} {p.PhoneNumber} {p.Email} {p.Id.ToString(CultureInfo.InvariantCulture)}");
                return terms.All(t => text.Contains(t, StringComparison.OrdinalIgnoreCase));
            }).OrderByDescending(p => p.Id).ToList();
            Total = matches.Count;
            Pages = Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
            Number = Math.Clamp(Number, 1, Pages);
            Rows = matches.Skip((Number - 1) * PageSize).Take(PageSize).ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or InvalidOperationException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("Could not load persons: {ErrorType}", ex.GetType().Name);
            Failed = true;
        }
        return Page();
    }

    private static string Normalize(string? text) => string.Concat((text ?? "").Select(c => c switch
    {
        >= '۰' and <= '۹' => (char)('0' + c - '۰'),
        >= '٠' and <= '٩' => (char)('0' + c - '٠'),
        'ي' or 'ى' => 'ی', 'ك' => 'ک', '\u200c' => ' ', _ => c
    }));

    public sealed record PersonRow(int Id, string? FirstName, string? LastName, string? PhoneNumber,
        string? Email, int PersonTypeId, string? PersonTypeTitle, int Score);
}
