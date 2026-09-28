using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces.Repositories;
using Domain.Entities;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1")]
public class CollectionsController : ControllerBase
{
    private const string PublicCache = "public, max-age=60";
    private readonly IProductRepository _products;
    private readonly ICharacterRepository _characters;

    public CollectionsController(IProductRepository products, ICharacterRepository characters)
    {
        _products = products;
        _characters = characters;
    }

    /// <summary>GET /api/v1/collections — danh mục sản phẩm cho khách.</summary>
    [HttpGet("collections")]
    public async Task<ActionResult<IReadOnlyList<CollectionItemDto>>> GetAll(CancellationToken ct)
    {
        var items = await _products.GetCatalogAsync(ct);

        var mapped = items.Select(p =>
        {
            var ordered = p.Images.OrderBy(i => i.SortOrder).ToList();
            return new CollectionItemDto(
                Id:              p.Id.ToString(),
                Title:           p.Name,
                VietnameseTitle: p.NameVi ?? p.Name,
                Price:           p.Price,
                LegacyPrice:     p.Price,
                Region:          p.Region,
                Material:        p.Material,
                Image:           p.ImageUrl ?? ordered.FirstOrDefault()?.Url,
                Desc:            p.Description,
                Badge:           p.IsHighlight ? "Featured" : "",
                ProductType:     p.ProductType.ToString(),
                Slug:            p.Slug,
                NameVi:          p.NameVi,
                SubtitleEn:      p.SubtitleEn,
                SubtitleVi:      p.SubtitleVi,
                StampText:       p.StampText,
                SecondaryImage:  ordered.Count > 1 ? ordered[1].Url : null,
                IsHighlight:     p.IsHighlight);
        }).ToList();

        Response.Headers.CacheControl = PublicCache;
        return Ok(mapped);
    }

    /// <summary>GET /api/v1/collections/{slug} — chi tiết một búp bê/sản phẩm (D10).</summary>
    [HttpGet("collections/{slug}")]
    public async Task<ActionResult<ProductDetailDto>> GetBySlug(string slug, CancellationToken ct)
    {
        if (!Product.IsValidSlug(slug))
            return BadRequest(new { message = "Invalid slug" });

        var p = await _products.GetBySlugWithImagesAsync(slug, ct);
        if (p is null)
            return NotFound(new { message = "Doll not found" });

        var images = p.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new ProductImageDto(i.Url, i.AltEn, i.AltVi, i.CaptionEn, i.CaptionVi))
            .ToList();
        if (images.Count == 0 && !string.IsNullOrWhiteSpace(p.ImageUrl))
            images.Add(new ProductImageDto(p.ImageUrl, p.Name, p.NameVi ?? p.Name, null, null));

        // P03a — load Character (model) theo products.model_id (KHÔNG dùng characters.product_id cũ).
        Character? model = null;
        if (p.ModelId.HasValue)
        {
            model = await _characters.GetByIdAsync(p.ModelId.Value, ct);
        }

        var dto = new ProductDetailDto(
            Id:            p.Id.ToString(),
            Slug:          p.Slug!,
            Name:          p.Name,
            NameVi:        p.NameVi,
            SubtitleEn:    p.SubtitleEn,
            SubtitleVi:    p.SubtitleVi,
            DescriptionEn: NullIfEmpty(p.Description),
            DescriptionVi: p.DescriptionVi,
            StoryEn:       p.StoryEn,
            StoryVi:       p.StoryVi,
            StampText:     p.StampText,
            Price:         NullIfEmpty(p.Price),
            Region:        NullIfEmpty(p.Region),
            MaterialEn:    NullIfEmpty(p.Material),
            MaterialVi:    p.MaterialVi,
            CareEn:        p.CareEn,
            CareVi:        p.CareVi,
            HeightCm:      p.HeightCm,
            WeightGrams:   p.WeightGrams,
            ProductType:   p.ProductType.ToString(),
            IsHighlight:   p.IsHighlight,
            ModelId:       p.ModelId,
            ModelUrl:      model?.ModelUrl,
            ModelName:     model?.Name,
            OutfitEn:      p.OutfitEn.Select(o => new OutfitItemDto(o.Name, o.Note)).ToList(),
            OutfitVi:      p.OutfitVi.Select(o => new OutfitItemDto(o.Name, o.Note)).ToList(),
            Accessories:   p.Accessories.Select(a => new LocalizedTextDto(a.En, a.Vi)).ToList(),
            Images:        images);

        Response.Headers.CacheControl = PublicCache;
        return Ok(dto);
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
