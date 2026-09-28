namespace Application.DTOs;

/// <summary>Body cho PUT /api/v1/admin/products/{id}/images/order.</summary>
public record ReorderImagesRequest(IReadOnlyList<Guid> OrderedIds);