var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddHttpClient("Categories", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ShopApi:BaseUrl"] ?? "https://api.zorofland.ir/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/storefront/categories", async (IHttpClientFactory factory, CancellationToken cancellationToken) =>
{
    try
    {
        var categories = await factory.CreateClient("Categories")
            .GetFromJsonAsync<CategoryMenuItem[]>("/api/Categories", cancellationToken);
        return categories is null ? Results.StatusCode(502) : Results.Ok(categories);
    }
    catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
    {
        return Results.StatusCode(502);
    }
});
app.MapGet("/storefront/categories/{categoryId:int}/products", async (int categoryId, IHttpClientFactory factory, CancellationToken ct) =>
{
    if (categoryId <= 0) return Results.BadRequest();
    try
    {
        var client = factory.CreateClient("Categories");
        var categories = await client.GetFromJsonAsync<CategoryMenuItem[]>("/api/Categories", ct);
        if (categories is null) return Results.StatusCode(502);
        var category = categories.FirstOrDefault(c => c.Id == categoryId);
        if (category is null) return Results.NotFound(new { code = "category_not_found" });
        var products = await client.GetFromJsonAsync<CategoryProduct[]>("/api/Products", ct);
        if (products is null) return Results.StatusCode(502);
        return Results.Ok(new { category, products = products.Where(p => p.IsActive && p.CategoryId == categoryId).ToArray() });
    }
    catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
    {
        return Results.StatusCode(502);
    }
});
app.MapGet("/storefront/products/{id:int}", async (int id, IHttpClientFactory factory, CancellationToken ct) =>
{
    var client = factory.CreateClient("Categories");
    async Task<System.Text.Json.JsonElement?> Read(string path)
    {
        using var response = await client.GetAsync(path, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(cancellationToken: ct);
    }
    try
    {
        var product = await Read($"/api/Products/{id}");
        if (product is null || !product.Value.GetProperty("isActive").GetBoolean()) return Results.NotFound();
        var details = Read($"/api/Products/{id}/details");
        var colors = Read($"/api/Products/{id}/colors");
        var variants = Read($"/api/Products/{id}/variants");
        var images = Read($"/api/ProductImages/product/{id}");
        await Task.WhenAll(details, colors, variants, images);
        return Results.Ok(new { product, details = details.Result, colors = colors.Result, variants = variants.Result, images = images.Result, imageBase = client.BaseAddress });
    }
    catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
    {
        return Results.StatusCode(502);
    }
});
app.MapGet("/storefront/offers", async (IHttpClientFactory factory, CancellationToken ct) =>
{
    try
    {
        var products = await factory.CreateClient("Categories")
            .GetFromJsonAsync<CategoryProduct[]>("/api/Products", ct);
        return products is null ? Results.StatusCode(502) : Results.Ok(products
            .Where(p => p.IsActive && p.DiscountPrice > 0 && p.DiscountPrice < p.Price)
            .OrderByDescending(p => (p.Price - p.DiscountPrice) / p.Price)
            .ThenBy(p => p.Id).ToArray());
    }
    catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
    {
        return Results.StatusCode(502);
    }
});
app.MapRazorPages();
app.Run();

record CategoryMenuItem(int Id, string Title, string? Slug, int? ParentId, int SortOrder);
record CategoryProduct(int Id, string Name, decimal Price, decimal DiscountPrice, int? CategoryId, bool IsActive);
