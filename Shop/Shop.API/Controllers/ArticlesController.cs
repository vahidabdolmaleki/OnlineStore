using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs.Articles;
using Shop.Application.Interfaces;

namespace Shop.API.Controllers;

[ApiController]
[Route("api/articles")]
public sealed class ArticlesController(IArticleService articles, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(string? category, string? tag, bool? featured, string? search,
        [FromQuery, Range(1, 100000)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Respond(await articles.List(category, tag, featured, search, page, pageSize, ct));
    }

    [HttpGet("by-slug/{slug}")]
    public async Task<IActionResult> Detail(string slug, CancellationToken ct)
    {
        return Respond(await articles.Detail(slug, ct));
    }

    [HttpGet("manage")]
    public async Task<IActionResult> Manage([FromQuery, Range(1, 100000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20, CancellationToken ct = default)
    {
        //if (!environment.IsDevelopment()) return NotFound();
        return Respond(await articles.Manage(page, pageSize, ct));
    }

    [HttpGet("manage/{id:int}")]
    public async Task<IActionResult> ManageDetail(int id, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())return NotFound(); 
        return Respond(await articles.ManageDetail(id, ct));
    }

    [HttpPost("manage")]
    public async Task<IActionResult> Create(ArticleInput input, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())return NotFound();
        return Respond(await articles.Create(input, ct));
    }

    [HttpPut("manage/{id:int}")]
    public async Task<IActionResult> Update(int id, ArticleInput input, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())return NotFound();

        return Respond(await articles.Update(id, input, ct));
    }

    [HttpDelete("manage/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())            return NotFound();
        return Respond(await articles.Delete(id, ct));
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct)
    {
        return Respond(await articles.Categories(ct));
    }

    [HttpGet("tags")]
    public async Task<IActionResult> Tags(CancellationToken ct)
    {
        return Respond(await articles.Tags(ct));
    }

    [HttpPost("manage/categories")]
    public async Task<IActionResult> CreateCategory(CategoryInput input, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())return NotFound();
        return Respond(await articles.CreateCategory(input, ct));
    }

    [HttpPut("manage/categories/{id:int}")]
    public async Task<IActionResult> UpdateCategory(int id, CategoryInput input, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())return NotFound();
        return Respond(await articles.UpdateCategory(id, input, ct));
    }

    [HttpDelete("manage/categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
    {
        //if (!environment.IsDevelopment())return NotFound();
        return Respond(await articles.DeleteCategory(id, ct));
    }

    [HttpPost("manage/tags")]
    public async Task<IActionResult> CreateTag(TagInput input, CancellationToken ct)
    {
        //if (!environment.IsDevelopment()) return NotFound();
        return Respond(await articles.CreateTag(input, ct));
    }

    [HttpPut("manage/tags/{id:int}")]
    public async Task<IActionResult> UpdateTag(int id, TagInput input, CancellationToken ct)
    {
 return NotFound();
        return Respond(await articles.UpdateTag(id, input, ct));
    }

    [HttpDelete("manage/tags/{id:int}")]
    public async Task<IActionResult> DeleteTag(int id, CancellationToken ct)
    {
 return NotFound();
        return Respond(await articles.DeleteTag(id, ct));
    }

    private IActionResult Respond(ArticleResult result) => result.Outcome switch
    {
        ArticleOutcome.Success => Ok(result.Value),
        ArticleOutcome.Created when result.Value is ArticleSavedDto article && ControllerContext.ActionDescriptor.ActionName == nameof(Create)
            => CreatedAtAction(nameof(ManageDetail), new { id = article.Id }, article),
        ArticleOutcome.Created => StatusCode(StatusCodes.Status201Created, result.Value),
        ArticleOutcome.NoContent => NoContent(),
        ArticleOutcome.NotFound => NotFound(),
        ArticleOutcome.Invalid => BadRequest(result.Value),
        ArticleOutcome.Conflict => Conflict(result.Value),
        _ => throw new InvalidOperationException("Unknown article operation result.")
    };
}
