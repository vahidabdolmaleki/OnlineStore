using Shop.Application.DTOs.Categories;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Domain.Interfaces;

namespace Shop.Application.Services;

public class CategoryService(IUnitOfWork unitOfWork) : ICategoryService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<IEnumerable<CategoryDto>> GetAllAsync()
    {
        var categories = await _unitOfWork.Repository<Category>().GetAllAsync();
        var categoryDict = categories.ToDictionary(c => c.Id, c => c.Title);

        return categories.Select(c => new CategoryDto
        {
            Id = c.Id,
            Title = c.Title,
            Slug = c.Slug,
            Description = c.Description,
            ParentId = c.ParentId,
            ParentTitle = c.ParentId.HasValue && categoryDict.TryGetValue(c.ParentId.Value, out var parentTitle)
                ? parentTitle
                : null,
            SortOrder = c.SortOrder,
            MetaTitle = c.MetaTitle,
            MetaDescription = c.MetaDescription,
            CreateDateUtc = c.CreateDateUtc
        });
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        var category = await _unitOfWork.Repository<Category>().GetByIdAsync(id);
        if (category == null) return null;

        string? parentTitle = null;
        if (category.ParentId.HasValue)
        {
            var parent = await _unitOfWork.Repository<Category>().GetByIdAsync(category.ParentId.Value);
            parentTitle = parent?.Title;
        }

        return new CategoryDto
        {
            Id = category.Id,
            Title = category.Title,
            Slug = category.Slug,
            Description = category.Description,
            ParentId = category.ParentId,
            ParentTitle = parentTitle,
            SortOrder = category.SortOrder,
            MetaTitle = category.MetaTitle,
            MetaDescription = category.MetaDescription,
            CreateDateUtc = category.CreateDateUtc
        };
    }

    public async Task<int> CreateAsync(CreateCategoryDto dto)
    {
        var id = 0;
        await _unitOfWork.ExecuteInTransactionAsync(async _ =>
        {
            await ValidateParentAsync(null, dto.ParentId);
            var category = new Category
            {
                Title = dto.Title, Slug = dto.Slug, Description = dto.Description,
                ParentId = dto.ParentId, SortOrder = dto.SortOrder, MetaTitle = dto.MetaTitle,
                MetaDescription = dto.MetaDescription, IsActive = true
            };
            await _unitOfWork.Repository<Category>().AddAsync(category);
            await _unitOfWork.CompleteAsync();
            id = category.Id;
        });
        return id;
    }

    public async Task<bool> UpdateAsync(UpdateCategoryDto dto)
    {
        var found = false;
        await _unitOfWork.ExecuteInTransactionAsync(async _ =>
        {
            var category = await _unitOfWork.Repository<Category>().GetByIdAsync(dto.Id);
            if (category is null) return;
            await ValidateParentAsync(dto.Id, dto.ParentId);
            if (!dto.IsActive) await EnsureUnusedAsync(dto.Id);
            category.Title = dto.Title;
            category.Slug = dto.Slug;
            category.Description = dto.Description;
            category.ParentId = dto.ParentId;
            category.SortOrder = dto.SortOrder;
            category.MetaTitle = dto.MetaTitle;
            category.MetaDescription = dto.MetaDescription;
            category.IsActive = dto.IsActive;
            category.EditDateUtc = DateTime.UtcNow;
            await _unitOfWork.CompleteAsync();
            found = true;
        });
        return found;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var found = false;
        await _unitOfWork.ExecuteInTransactionAsync(async _ =>
        {
            var category = await _unitOfWork.Repository<Category>().GetByIdAsync(id);
            if (category is null || !category.IsActive) return;
            await EnsureUnusedAsync(id);
            _unitOfWork.Repository<Category>().Delete(category);
            await _unitOfWork.CompleteAsync();
            found = true;
        });
        return found;
    }

    private async Task ValidateParentAsync(int? id, int? parentId)
    {
        var seen = new HashSet<int>();
        if (id is { } current) seen.Add(current);
        while (parentId is { } parent)
        {
            if (!seen.Add(parent)) throw new CategoryRuleException("والد نمی‌تواند خود دسته یا یکی از زیرشاخه‌های آن باشد.");
            var row = await _unitOfWork.Repository<Category>().GetByIdAsync(parent);
            if (row is null || !row.IsActive) throw new CategoryRuleException("دستهٔ والد فعال پیدا نشد.");
            parentId = row.ParentId;
        }
    }

    private async Task EnsureUnusedAsync(int id)
    {
        if (await _unitOfWork.Repository<Category>().GetFirstOrDefaultAsync(x => x.ParentId == id && x.IsActive) is not null)
            throw new CategoryRuleException("ابتدا زیرشاخه‌های فعال را منتقل یا حذف کنید.");
        if (await _unitOfWork.Repository<Product>().GetFirstOrDefaultAsync(x => x.CategoryId == id && x.IsActive) is not null)
            throw new CategoryRuleException("ابتدا کالاهای فعال را به دستهٔ دیگری منتقل کنید.");
    }
}

public sealed class CategoryRuleException(string message) : Exception(message) { }
