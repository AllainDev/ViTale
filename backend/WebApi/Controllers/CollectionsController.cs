using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces.Repositories;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1")]
public class CollectionsController : ControllerBase
{
    private readonly IProductRepository _products;

    public CollectionsController(IProductRepository products)
    {
        _products = products;
    }

    /// <summary>GET /api/v1/collections — danh mục sản phẩm cho khách.</summary>
    [HttpGet("collections")]
    public async Task<ActionResult<IReadOnlyList<CollectionItemDto>>> GetAll(CancellationToken ct)
    {
        var items = await _products.GetCatalogAsync(ct);

        var mapped = items.Select(p => new CollectionItemDto(
            Id:              p.Id.ToString(),
            Title:           p.Name,
            VietnameseTitle: p.Name,
            Price:           p.Price,
            LegacyPrice:     p.Price,
            Region:          p.Region,
            Material:        p.Material,
            Image:           p.ImageUrl,
            Desc:            p.Description,
            Badge:           p.IsHighlight ? "Featured" : "",
            ProductType:     p.ProductType.ToString()
        )).ToList();

        return Ok(mapped);
    }
}
