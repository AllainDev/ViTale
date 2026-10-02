using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Domain.Common;
using WebApi.Middleware;
using WebApi.Security;
using Application.Interfaces.Persistence;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Domain.Constants;

namespace WebApi.Controllers.Admin;

[Route("api/v1/admin")]
[Authorize(Policy = StaffPolicies.Manager)]
public class CatalogController : StaffControllerBase
{
    private readonly IStorageService _storage;
    private readonly ISecureRandomService _random;
    private readonly ILogger<CatalogController> _logger;
    private readonly IUnitOfWork _uow;
    private readonly IStaffAudit _audit;

    public CatalogController(
        IStorageService storage,
        ISecureRandomService random,
        ILogger<CatalogController> logger,
        IUnitOfWork uow,
        IStaffAudit audit)
    {
        _storage = storage;
        _random = random;
        _logger = logger;
        _uow = uow;
        _audit = audit;
    }

    /// <summary>POST /api/v1/admin/upload-product-image</summary>
    [HttpPost("upload-product-image")]
    [RequestSizeLimit(5 * 1024 * 1024)] // 5MB limit
    public async Task<IActionResult> UploadProductImage(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "No file provided." });
        if (file.Length > 5 * 1024 * 1024) return BadRequest(new { message = "File exceeds 5MB limit." });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var fileBytes = ms.ToArray();

        var validationResult = FileValidator.ValidateImage(fileBytes, file.FileName);
        if (!validationResult.IsSuccess)
        {
            _logger.LogWarning("Blocked malicious/invalid image upload: {Reason}", validationResult.Error);
            return BadRequest(new { message = validationResult.Error });
        }

        var hash = _random.GenerateFileHash(Convert.ToBase64String(fileBytes));
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var key = $"products/image-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{hash[..8]}{ext}";

        var url = await _storage.UploadAsync(fileBytes, key, validationResult.Value!, ct);
        if (url == null) return StatusCode(500, new { message = "Failed to upload to storage." });

        return Ok(new { url });
    }

    // H-3: Allowed file types for presigned uploads. Extension + MIME must both match.
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", // product images
        ".glb", ".gltf"                   // 3D models
    };

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp",
        "model/gltf-binary", "model/gltf+json"
    };

    /// <summary>GET /api/v1/admin/upload-presigned-url</summary>
    [HttpGet("upload-presigned-url")]
    public IActionResult GetUploadPresignedUrl([FromQuery] string fileName, [FromQuery] string contentType)
    {
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrEmpty(contentType))
            return BadRequest(new { message = "fileName and contentType are required." });

        // H-3: Validate extension
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            return BadRequest(new { message = $"File extension '{ext}' is not allowed. Allowed: {string.Join(", ", AllowedExtensions)}" });

        // H-3: Validate MIME type
        if (!AllowedMimeTypes.Contains(contentType))
            return BadRequest(new { message = $"Content-Type '{contentType}' is not allowed." });

        // H-3: Sanitize filename — prevent directory traversal by ignoring the original name entirely.
        var hash = _random.GenerateFileHash(fileName + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        string folder = contentType.StartsWith("image/") ? "images" : "models";
        var key = $"{folder}/{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{hash[..8]}{ext.ToLowerInvariant()}";

        var presignedUrl = _storage.GeneratePreSignedUrl(key, contentType, TimeSpan.FromMinutes(15));
        var publicUrl = _storage.GetPublicUrl(key);

        return Ok(new { presignedUrl, publicUrl, key });
    }

    // ── Product CRUD (covers all product types: Doll, PassportCover, etc.) ──────
    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var query = _uow.Products.Query().AsNoTracking().Where(x => !x.IsDeleted);

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(s) || x.Region.ToLower().Contains(s));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.IsHighlight)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new
            {
                p.Id, p.Name, p.NameVi, p.Region, p.Description, p.DescriptionVi,
                p.Material, p.MaterialVi, p.Price, p.ImageUrl,
                p.IsHighlight, p.IsDeleted, p.Sku,
                p.Slug, p.SubtitleEn, p.SubtitleVi, p.StampText,
                p.StoryEn, p.StoryVi, p.CareEn, p.CareVi,
                p.HeightCm, p.WeightGrams, p.ModelId,
                ProductType = p.ProductType.ToString(),
                p.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(new { data = items, total, page, pageSize });
    }

    /// <summary>GET /api/v1/admin/products/{id} — chi tiết một sản phẩm kèm bộ ảnh (P03).</summary>
    [HttpGet("products/{id}")]
    public async Task<IActionResult> GetProduct(Guid id, CancellationToken ct)
    {
        var product = await _uow.Products.Query()
            .AsNoTracking()
            .Include(p => p.Images)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product == null) return NotFound(new { message = "Product not found." });

        return Ok(MapProductDetail(product));
    }

    /// <summary>GET /api/v1/admin/products/doll-options — list Doll products for Character linking dropdown.</summary>
    [HttpGet("products/doll-options")]
    public async Task<IActionResult> GetDollOptions(CancellationToken ct)
    {
        var dolls = await _uow.Products.Query()
            .AsNoTracking()
            .Where(p => p.ProductType == ProductType.Doll && !p.IsDeleted)
            .OrderBy(p => p.Region).ThenBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, p.Sku, p.Region })
            .ToListAsync(ct);

        return Ok(new { dolls });
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest req, CancellationToken ct)
    {
        if (!Enum.TryParse<ProductType>(req.ProductType, true, out var productType))
            return BadRequest(new { message = $"Invalid productType: '{req.ProductType}'. Valid values: {string.Join(", ", Enum.GetNames<ProductType>())}" });

        // Slug uniqueness (chỉ với sản phẩm chưa xoá mềm)
        var slug = string.IsNullOrWhiteSpace(req.Slug) ? null : req.Slug.Trim();
        if (slug != null)
        {
            if (!Product.IsValidSlug(slug))
                return BadRequest(new { message = "Slug must use lowercase letters, digits and single hyphens (max 80)." });

            var exists = await _uow.Products.Query()
                .AnyAsync(p => p.Slug == slug && !p.IsDeleted, ct);
            if (exists)
                return Conflict(new { message = "Slug đã tồn tại" });
        }

        // ModelId uniqueness (P03a): 1 Character chỉ được gán cho tối đa 1 Product.
        var modelError = await ValidateModelAsync(req.ModelId, excludeProductId: null, ct);
        if (modelError != null) return modelError;

        var product = Product.Create(
            req.Name, req.Region, productType,
            sku: req.Sku,
            imageUrl: req.ImageUrl,
            description: req.Description,
            material: req.Material,
            price: req.Price,
            isHighlight: req.IsHighlight);

        try
        {
            product.UpdateDetails(
                slug: slug,
                nameVi: req.NameVi,
                subtitleEn: req.SubtitleEn,
                subtitleVi: req.SubtitleVi,
                descriptionVi: req.DescriptionVi,
                storyEn: req.StoryEn,
                storyVi: req.StoryVi,
                stampText: req.StampText,
                materialVi: req.MaterialVi,
                careEn: req.CareEn,
                careVi: req.CareVi,
                heightCm: req.HeightCm,
                weightGrams: req.WeightGrams,
                outfitEn: req.OutfitEn?.Select(o => new Domain.ValueObjects.OutfitItem(o.Name, o.Note)).ToList(),
                outfitVi: req.OutfitVi?.Select(o => new Domain.ValueObjects.OutfitItem(o.Name, o.Note)).ToList(),
                accessories: req.Accessories?.Select(a => new Domain.ValueObjects.LocalizedText(a.En, a.Vi)).ToList());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        product.SetModel(req.ModelId);

        _uow.Products.Add(product);
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ProductCreated, "product", product.Id.ToString(), product.Name, ct: ct);

        return Ok(new { product.Id, product.Slug, product.Name, product.NameVi, product.Region, ProductType = product.ProductType.ToString(), product.Sku, product.ImageUrl, product.Description, product.DescriptionVi, product.Material, product.MaterialVi, product.Price, product.StampText, product.SubtitleEn, product.SubtitleVi, product.StoryEn, product.StoryVi, product.CareEn, product.CareVi, product.HeightCm, product.WeightGrams, product.ModelId, product.IsHighlight, product.CreatedAt });
    }

    [HttpPut("products/{id}")]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductRequest req, CancellationToken ct)
    {
        var product = await _uow.Products.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product == null) return NotFound();

        // Slug uniqueness (loại trừ chính nó)
        var slug = string.IsNullOrWhiteSpace(req.Slug) ? null : req.Slug.Trim();
        if (slug != null)
        {
            if (!Product.IsValidSlug(slug))
                return BadRequest(new { message = "Slug must use lowercase letters, digits and single hyphens (max 80)." });

            var exists = await _uow.Products.Query()
                .AnyAsync(p => p.Id != id && p.Slug == slug && !p.IsDeleted, ct);
            if (exists)
                return Conflict(new { message = "Slug đã tồn tại" });
        }

        // ModelId uniqueness (P03a): 1 Character chỉ được gán cho tối đa 1 Product.
        var modelError = await ValidateModelAsync(req.ModelId, excludeProductId: id, ct);
        if (modelError != null) return modelError;

        product.Update(
            name: req.Name,
            region: req.Region,
            sku: req.Sku,
            description: req.Description,
            material: req.Material,
            price: req.Price,
            imageUrl: req.ImageUrl,
            isHighlight: req.IsHighlight);

        try
        {
            product.UpdateDetails(
                slug: slug,
                nameVi: req.NameVi,
                subtitleEn: req.SubtitleEn,
                subtitleVi: req.SubtitleVi,
                descriptionVi: req.DescriptionVi,
                storyEn: req.StoryEn,
                storyVi: req.StoryVi,
                stampText: req.StampText,
                materialVi: req.MaterialVi,
                careEn: req.CareEn,
                careVi: req.CareVi,
                heightCm: req.HeightCm,
                weightGrams: req.WeightGrams,
                outfitEn: req.OutfitEn?.Select(o => new Domain.ValueObjects.OutfitItem(o.Name, o.Note)).ToList(),
                outfitVi: req.OutfitVi?.Select(o => new Domain.ValueObjects.OutfitItem(o.Name, o.Note)).ToList(),
                accessories: req.Accessories?.Select(a => new Domain.ValueObjects.LocalizedText(a.En, a.Vi)).ToList());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        product.SetModel(req.ModelId);

        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ProductUpdated, "product", product.Id.ToString(), product.Name, ct: ct);
        return Ok(new { product.Id, product.Slug, product.Name, product.NameVi, product.Region, ProductType = product.ProductType.ToString(), product.Sku, product.ImageUrl, product.Description, product.DescriptionVi, product.Material, product.MaterialVi, product.Price, product.StampText, product.SubtitleEn, product.SubtitleVi, product.StoryEn, product.StoryVi, product.CareEn, product.CareVi, product.HeightCm, product.WeightGrams, product.ModelId, product.IsHighlight });
    }

    [HttpDelete("products/{id}")]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken ct)
    {
        var product = await _uow.Products.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product == null) return NotFound();

        product.MarkAsDeleted();
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ProductDeleted, "product", product.Id.ToString(), product.Name, ct: ct);
        return NoContent();
    }

    // ── Product images (P03) ─────────────────────────────────────────────────

    /// <summary>POST /api/v1/admin/products/{id}/images — thêm ảnh vào cuối bộ ảnh.</summary>
    [HttpPost("products/{id}/images")]
    public async Task<IActionResult> AddProductImage(Guid id, [FromBody] AddProductImageRequest req, CancellationToken ct)
    {
        var product = await _uow.Products.Query()
            .Include(p => p.Images)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product == null) return NotFound(new { message = "Product not found." });

        if (string.IsNullOrWhiteSpace(req.Url))
            return BadRequest(new { message = "url is required." });

        // Url phải là URL từ endpoint upload (/images/...) hoặc đường dẫn nội bộ bắt đầu bằng /images/
        var url = req.Url.Trim();
        var isPresigned = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                          || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        var isInternal = url.StartsWith("/images/", StringComparison.OrdinalIgnoreCase);
        if (!isPresigned && !isInternal)
            return BadRequest(new { message = "url must be an upload endpoint result or start with /images/." });

        try
        {
            var image = product.AddImage(url, req.AltEn, req.AltVi, req.CaptionEn, req.CaptionVi);
            await _uow.SaveChangesAsync(ct);
            await _audit.LogAsync(StaffAuditActions.ProductUpdated, "product", product.Id.ToString(), "images", ct: ct);
            return StatusCode(201, new
            {
                image.Id, image.Url, image.AltEn, image.AltVi, image.CaptionEn, image.CaptionVi,
                image.SortOrder, image.CreatedAt
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>DELETE /api/v1/admin/products/{id}/images/{imageId} — xoá một ảnh khỏi bộ ảnh.</summary>
    [HttpDelete("products/{id}/images/{imageId}")]
    public async Task<IActionResult> DeleteProductImage(Guid id, Guid imageId, CancellationToken ct)
    {
        var product = await _uow.Products.Query()
            .Include(p => p.Images)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product == null) return NotFound(new { message = "Product not found." });

        try
        {
            product.RemoveImage(imageId);
        }
        catch (ArgumentException)
        {
            return NotFound(new { message = "Image does not belong to this product." });
        }

        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ProductUpdated, "product", product.Id.ToString(), "images", ct: ct);
        return NoContent();
    }

    /// <summary>PUT /api/v1/admin/products/{id}/images/order — sắp lại thứ tự ảnh.</summary>
    [HttpPut("products/{id}/images/order")]
    public async Task<IActionResult> ReorderProductImages(Guid id, [FromBody] ReorderImagesRequest req, CancellationToken ct)
    {
        var product = await _uow.Products.Query()
            .Include(p => p.Images)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (product == null) return NotFound(new { message = "Product not found." });

        try
        {
            product.ReorderImages(req.OrderedIds ?? Array.Empty<Guid>());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ProductUpdated, "product", product.Id.ToString(), "images", ct: ct);
        return NoContent();
    }

    /// <summary>
    /// P03a: kiểm tra ModelId hợp lệ trước khi gán. Trả <c>null</c> nếu OK, ngược lại trả
    /// <see cref="IActionResult"/> lỗi (400 nếu Character không tồn tại / đã xoá mềm; 409 nếu
    /// Character đang được Product khác dùng).
    /// </summary>
    private async Task<IActionResult?> ValidateModelAsync(Guid? modelId, Guid? excludeProductId, CancellationToken ct)
    {
        if (modelId is null) return null;
        var characterExists = await _uow.Characters.Query().AnyAsync(c => c.Id == modelId && !c.IsDeleted, ct);
        if (!characterExists)
            return BadRequest(new { message = $"Character '{modelId}' not found." });

        var query = _uow.Products.Query().Where(p => p.ModelId == modelId && !p.IsDeleted);
        if (excludeProductId.HasValue) query = query.Where(p => p.Id != excludeProductId.Value);
        var conflict = await query.AnyAsync(ct);
        if (conflict)
            return Conflict(new { message = "Model (Character) đã được gán cho sản phẩm khác." });
        return null;
    }

    private static object MapProductDetail(Product p) => new
    {
        p.Id, p.Slug, p.Name, p.NameVi,
        p.SubtitleEn, p.SubtitleVi,
        p.Region, p.Description, p.DescriptionVi,
        p.StoryEn, p.StoryVi, p.StampText,
        p.Material, p.MaterialVi,
        p.CareEn, p.CareVi, p.HeightCm, p.WeightGrams,
        p.Price, p.ImageUrl, p.IsHighlight, p.IsDeleted, p.Sku, p.ModelId,
        ProductType = p.ProductType.ToString(),
        p.CreatedAt,
        OutfitEn = p.OutfitEn.Select(o => new { o.Name, o.Note }).ToList(),
        OutfitVi = p.OutfitVi.Select(o => new { o.Name, o.Note }).ToList(),
        Accessories = p.Accessories.Select(a => new { a.En, a.Vi }).ToList(),
        Images = p.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new { i.Id, i.Url, i.AltEn, i.AltVi, i.CaptionEn, i.CaptionVi, i.SortOrder })
            .ToList()
    };
}
