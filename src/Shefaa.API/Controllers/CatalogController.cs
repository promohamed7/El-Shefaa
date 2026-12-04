using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shefaa.Services.Catalog;
using Shefaa.Services.Contracts;

namespace Shefaa.API.Controllers;

/// <summary>Read-only medicine catalog: categories, equipment types and medicines (BE2-01).</summary>
[ApiController]
[AllowAnonymous]
[Route("api/catalog")]
public class CatalogController(ICatalogService catalog) : ApiControllerBase
{
    /// <summary>Lists medicine categories and whether each one is prescription-only.</summary>
    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> Categories(CancellationToken ct) =>
        Ok(await catalog.ListCategoriesAsync(ct));

    /// <summary>Lists equipment types such as wheelchair or crutches.</summary>
    [HttpGet("equipment-types")]
    public async Task<ActionResult<IReadOnlyList<EquipmentTypeDto>>> EquipmentTypes(CancellationToken ct) =>
        Ok(await catalog.ListEquipmentTypesAsync(ct));

    /// <summary>
    /// Searches medicines by brand name or active ingredient, optionally within one category.
    /// Results are paged (page starts at 1, page size is capped at 50).
    /// </summary>
    /// <param name="query">Part of a brand name or ingredient name. Empty returns all medicines.</param>
    /// <param name="categoryId">Only medicines in this category.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Items per page (1 to 50).</param>
    /// /// <param name="ct">Cancels the request when the client disconnects.</param>
    [HttpGet("medicines")]
    public async Task<ActionResult<IReadOnlyList<MedicineDto>>> Medicines(
        [FromQuery] string? query,
        [FromQuery] int? categoryId,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        Ok(await catalog.SearchMedicinesAsync(query, categoryId, page, pageSize, ct));

    /// <summary>Gets one medicine with its ingredients and strengths. Returns 404 when it does not exist.</summary>
    [HttpGet("medicines/{id:int}")]
    public async Task<ActionResult<MedicineDto>> Medicine(int id, CancellationToken ct) =>
        Ok(await catalog.GetMedicineAsync(id, ct));

    /// <summary>
    /// Medicines with exactly the same active ingredients and strengths (FR-019),
    /// each with the number of matching listings available now. Returns 404 when the medicine does not exist.
    /// </summary>
    [HttpGet("medicines/{id:int}/alternatives")]
    public async Task<ActionResult<IReadOnlyList<AlternativeMedicineDto>>> Alternatives(int id, CancellationToken ct) =>
        Ok(await catalog.GetAlternativesAsync(id, ct));
}