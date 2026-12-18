using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Catalog;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly CatalogService _catalog;
    private readonly ITenantContext _tenantContext;
    private readonly IWebHostEnvironment _env;

    public ProductsController(CatalogService catalog, ITenantContext tenantContext, IWebHostEnvironment env)
    {
        _catalog = catalog;
        _tenantContext = tenantContext;
        _env = env;
    }

    [HttpGet("categories")]
    public async Task<ActionResult<List<ProductCategoryDto>>> GetCategories(CancellationToken ct)
        => Ok(await _catalog.GetCategoriesAsync(ct));

    [HttpPost("categories")]
    public async Task<ActionResult<ProductCategoryDto>> CreateCategory([FromBody] CreateCategoryRequest request, CancellationToken ct)
        => Ok(await _catalog.CreateCategoryAsync(request, ct));

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll([FromQuery] string? search, [FromQuery] string? color, [FromQuery] string? size, CancellationToken ct)
        => Ok(await _catalog.SearchProductsAsync(search, color, size, activeOnly: false, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _catalog.GetProductByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] UpsertProductRequest request, CancellationToken ct)
        => Ok(await _catalog.CreateProductAsync(request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductDto>> Update(Guid id, [FromBody] UpsertProductRequest request, CancellationToken ct)
        => Ok(await _catalog.UpdateProductAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _catalog.DeleteProductAsync(id, ct);
        return NoContent();
    }

    [HttpPost("import")]
    public async Task<ActionResult<CsvImportResultDto>> ImportCsv([FromBody] CsvImportProductsRequest request, CancellationToken ct)
        => Ok(await _catalog.ImportCsvAsync(request.CsvContent, ct));

    [HttpPost("upload-image")]
    [RequestSizeLimit(5_242_880)] // 5 MB
    public async Task<ActionResult<object>> UploadImage(IFormFile file, CancellationToken ct)
    {
        if (!_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        if (file is null || file.Length == 0)
            throw new ValidationException("Please select an image file.");

        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext))
            throw new ValidationException("Only JPG, PNG, WEBP, or GIF images are supported.");

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var folder = Path.Combine(webRoot, "uploads", "products", _tenantContext.TenantId.ToString("N"));
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);
        await using (var stream = System.IO.File.Create(fullPath))
        {
            await file.CopyToAsync(stream, ct);
        }

        var relativeUrl = $"/uploads/products/{_tenantContext.TenantId:N}/{fileName}";
        return Ok(new { imageUrl = relativeUrl });
    }

    [HttpPost("inventory/adjust")]
    public async Task<ActionResult<ProductVariantDto>> AdjustInventory([FromBody] AdjustInventoryRequest request, CancellationToken ct)
        => Ok(await _catalog.AdjustInventoryAsync(request, ct: ct));

    [HttpGet("inventory/transactions")]
    public async Task<ActionResult<List<InventoryTransactionDto>>> GetAllTransactions(CancellationToken ct)
        => Ok(await _catalog.GetInventoryTransactionsAsync(null, ct));

    [HttpGet("{id:guid}/inventory")]
    public async Task<ActionResult<List<InventoryTransactionDto>>> GetProductInventoryTransactions(Guid id, CancellationToken ct)
        => Ok(await _catalog.GetInventoryTransactionsAsync(id, ct));
}
