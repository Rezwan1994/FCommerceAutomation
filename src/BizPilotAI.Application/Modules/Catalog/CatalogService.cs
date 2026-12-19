using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Catalog;

public sealed class CatalogService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly SubscriptionGuard _subscriptionGuard;

    public CatalogService(IApplicationDbContext db, ITenantContext tenantContext, SubscriptionGuard subscriptionGuard)
    {
        _db = db;
        _tenantContext = tenantContext;
        _subscriptionGuard = subscriptionGuard;
    }

    public async Task<List<ProductCategoryDto>> GetCategoriesAsync(CancellationToken ct = default)
    {
        return await _db.ProductCategories
            .OrderBy(c => c.Name)
            .Select(c => new ProductCategoryDto(c.Id, c.Name, c.ParentCategoryId))
            .ToListAsync(ct);
    }

    public async Task<ProductCategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        var cat = new ProductCategory
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name.Trim(),
            ParentCategoryId = request.ParentCategoryId
        };
        _db.ProductCategories.Add(cat);
        await _db.SaveChangesAsync(ct);
        return new ProductCategoryDto(cat.Id, cat.Name, cat.ParentCategoryId);
    }

    public async Task<List<ProductDto>> SearchProductsAsync(string? query = null, string? color = null, string? size = null, bool activeOnly = false, CancellationToken ct = default)
    {
        var q = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Variants).ThenInclude(v => v.Inventory)
            .AsQueryable();

        if (activeOnly)
            q = q.Where(p => p.IsActive);

        var list = await q.OrderByDescending(p => p.CreatedAt).ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var terms = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            list = list.Where(p =>
                terms.Any(term =>
                    p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (p.Category?.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    p.Variants.Any(v =>
                        (v.Color?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (v.Size?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(color))
        {
            list = list.Where(p =>
                p.Name.Contains(color, StringComparison.OrdinalIgnoreCase) ||
                p.Variants.Any(v => v.Color?.Contains(color, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(size))
        {
            list = list.Where(p =>
                p.Variants.Any(v => v.Size?.Equals(size, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        return list.Select(ToDto).ToList();
    }

    public async Task<ProductDto> GetProductByIdAsync(Guid productId, CancellationToken ct = default)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Variants).ThenInclude(v => v.Inventory)
            .FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new NotFoundException(nameof(Product), productId);

        return ToDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(UpsertProductRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        var sub = await _subscriptionGuard.EnsureActiveSubscriptionAsync(ct: ct);
        var currentProducts = await _db.Products.CountAsync(ct);
        if (sub is not null && currentProducts >= sub.SubscriptionPlan.MaxProducts)
            throw new ValidationException($"Your {sub.SubscriptionPlan.Name} plan supports up to {sub.SubscriptionPlan.MaxProducts} products.");

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        if (await _db.Products.AnyAsync(p => p.Sku == normalizedSku, ct))
            throw new ConflictException($"A product with SKU '{normalizedSku}' already exists.");

        var product = new Product
        {
            TenantId = _tenantContext.TenantId,
            CategoryId = request.CategoryId,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Sku = normalizedSku,
            Price = request.Price,
            DiscountPrice = request.DiscountPrice,
            ImageUrl = request.ImageUrl,
            IsActive = request.IsActive
        };
        _db.Products.Add(product);

        var variants = request.Variants is { Count: > 0 }
            ? request.Variants
            : new List<CreateProductVariantRequest>
            {
                new($"{normalizedSku}-DEFAULT", null, null, null, 0, 5)
            };

        foreach (var vReq in variants)
        {
            var vSku = vReq.Sku.Trim().ToUpperInvariant();
            if (await _db.ProductVariants.AnyAsync(v => v.Sku == vSku, ct))
                throw new ConflictException($"Variant SKU '{vSku}' already exists.");

            var variant = new ProductVariant
            {
                TenantId = _tenantContext.TenantId,
                ProductId = product.Id,
                Sku = vSku,
                Size = vReq.Size?.Trim(),
                Color = vReq.Color?.Trim(),
                PriceOverride = vReq.PriceOverride,
                IsActive = true
            };
            _db.ProductVariants.Add(variant);

            _db.Inventories.Add(new Inventory
            {
                TenantId = _tenantContext.TenantId,
                ProductVariantId = variant.Id,
                AvailableQuantity = Math.Max(0, vReq.InitialStock),
                LowStockThreshold = Math.Max(0, vReq.LowStockThreshold)
            });

            if (vReq.InitialStock > 0)
            {
                _db.InventoryTransactions.Add(new InventoryTransaction
                {
                    TenantId = _tenantContext.TenantId,
                    ProductVariantId = variant.Id,
                    TransactionType = InventoryTransactionType.InitialStock,
                    Quantity = vReq.InitialStock,
                    ReferenceType = "ProductCreation",
                    ReferenceId = product.Id.ToString(),
                    CreatedBy = _tenantContext.UserId == Guid.Empty ? null : _tenantContext.UserId
                });
            }
        }

        await _db.SaveChangesAsync(ct);
        return await GetProductByIdAsync(product.Id, ct);
    }

    public async Task<ProductDto> UpdateProductAsync(Guid productId, UpsertProductRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        var product = await _db.Products
            .Include(p => p.Variants).ThenInclude(v => v.Inventory)
            .FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new NotFoundException(nameof(Product), productId);

        product.Name = request.Name.Trim();
        product.Description = request.Description.Trim();
        product.CategoryId = request.CategoryId;
        product.Price = request.Price;
        product.DiscountPrice = request.DiscountPrice;
        product.ImageUrl = request.ImageUrl;
        product.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return await GetProductByIdAsync(product.Id, ct);
    }

    public async Task DeleteProductAsync(Guid productId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new NotFoundException(nameof(Product), productId);

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ProductVariantDto> AdjustInventoryAsync(AdjustInventoryRequest request, bool bypassPermissionCheck = false, string referenceType = "Manual", string? referenceId = null, CancellationToken ct = default)
    {
        if (!bypassPermissionCheck && !_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        var variant = await _db.ProductVariants
            .Include(v => v.Inventory)
            .FirstOrDefaultAsync(v => v.Id == request.ProductVariantId, ct)
            ?? throw new NotFoundException(nameof(ProductVariant), request.ProductVariantId);

        var inv = variant.Inventory ?? new Inventory
        {
            TenantId = _tenantContext.TenantId,
            ProductVariantId = variant.Id
        };
        if (variant.Inventory is null) _db.Inventories.Add(inv);

        var newQty = inv.AvailableQuantity + request.QuantityDelta;
        if (newQty < 0 && !inv.AllowNegativeStock)
            throw new ValidationException($"Insufficient stock for SKU '{variant.Sku}'. Available: {inv.AvailableQuantity}.");

        inv.AvailableQuantity = newQty;
        inv.UpdatedAt = DateTimeOffset.UtcNow;

        var txType = Enum.TryParse<InventoryTransactionType>(request.TransactionType, true, out var parsed)
            ? parsed
            : InventoryTransactionType.Adjustment;

        _db.InventoryTransactions.Add(new InventoryTransaction
        {
            TenantId = _tenantContext.TenantId,
            ProductVariantId = variant.Id,
            TransactionType = txType,
            Quantity = request.QuantityDelta,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Notes = request.Notes,
            CreatedBy = _tenantContext.UserId == Guid.Empty ? null : _tenantContext.UserId
        });

        await _db.SaveChangesAsync(ct);
        return ToVariantDto(variant);
    }

    public async Task<List<InventoryTransactionDto>> GetInventoryTransactionsAsync(Guid? productId = null, CancellationToken ct = default)
    {
        var q = _db.InventoryTransactions
            .Include(t => t.ProductVariant).ThenInclude(v => v.Product)
            .AsQueryable();

        if (productId.HasValue)
            q = q.Where(t => t.ProductVariant.ProductId == productId.Value);

        var items = await q.OrderByDescending(t => t.CreatedAt).Take(100).ToListAsync(ct);
        return items.Select(t => new InventoryTransactionDto(
            t.Id, t.ProductVariantId, t.ProductVariant.Sku, t.ProductVariant.Product.Name,
            t.TransactionType.ToString(), t.Quantity, t.ReferenceType, t.ReferenceId, t.Notes, t.CreatedAt
        )).ToList();
    }

    /// <summary>
    /// Bulk imports products & variants from CSV:
    /// Columns: Name,SKU,Price,DiscountPrice,Size,Color,Stock,Description[,ImageUrl]
    /// </summary>
    public async Task<CsvImportResultDto> ImportCsvAsync(string csvContent, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.CatalogWrite))
            throw new ForbiddenException();

        var errors = new List<string>();
        var importedProducts = 0;
        var importedVariants = 0;

        var lines = csvContent.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length <= 1)
            return new CsvImportResultDto(0, 0, ["CSV must include a header row and at least one data row."]);

        var seenVariantSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 1; i < lines.Length; i++)
        {
            var cols = lines[i].Split(',').Select(c => c.Trim().Trim('"')).ToArray();
            if (cols.Length < 7)
            {
                errors.Add($"Row {i + 1}: Expected at least 7 columns (Name,SKU,Price,DiscountPrice,Size,Color,Stock[,Description,ImageUrl]).");
                continue;
            }

            var name = cols[0];
            var baseSku = cols[1].ToUpperInvariant();
            if (!decimal.TryParse(cols[2], out var price) || price < 0)
            {
                errors.Add($"Row {i + 1}: Invalid price '{cols[2]}'.");
                continue;
            }
            decimal? discountPrice = decimal.TryParse(cols[3], out var dp) && dp > 0 ? dp : null;
            var size = string.IsNullOrWhiteSpace(cols[4]) ? null : cols[4];
            var color = string.IsNullOrWhiteSpace(cols[5]) ? null : cols[5];
            if (!int.TryParse(cols[6], out var stock) || stock < 0)
            {
                errors.Add($"Row {i + 1}: Invalid stock '{cols[6]}'.");
                continue;
            }
            var description = cols.Length > 7 ? cols[7] : "";
            var imageUrl = cols.Length > 8 && !string.IsNullOrWhiteSpace(cols[8]) ? cols[8] : null;

            var variantSku = string.Join("-", new[] { baseSku, color?.ToUpperInvariant(), size?.ToUpperInvariant() }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (!seenVariantSkus.Add(variantSku) || await _db.ProductVariants.AnyAsync(v => v.Sku == variantSku, ct))
            {
                errors.Add($"Row {i + 1}: Duplicate variant SKU '{variantSku}' skipped.");
                continue;
            }

            var product = await _db.Products.FirstOrDefaultAsync(p => p.Sku == baseSku, ct);
            if (product is null)
            {
                product = new Product
                {
                    TenantId = _tenantContext.TenantId,
                    Name = name,
                    Sku = baseSku,
                    Price = price,
                    DiscountPrice = discountPrice,
                    Description = description,
                    ImageUrl = imageUrl,
                    IsActive = true
                };
                _db.Products.Add(product);
                importedProducts++;
            }
            else if (string.IsNullOrWhiteSpace(product.ImageUrl) && !string.IsNullOrWhiteSpace(imageUrl))
            {
                product.ImageUrl = imageUrl;
            }

            var variant = new ProductVariant
            {
                TenantId = _tenantContext.TenantId,
                ProductId = product.Id,
                Sku = variantSku,
                Size = size,
                Color = color,
                IsActive = true
            };
            _db.ProductVariants.Add(variant);
            _db.Inventories.Add(new Inventory
            {
                TenantId = _tenantContext.TenantId,
                ProductVariantId = variant.Id,
                AvailableQuantity = stock,
                LowStockThreshold = 5
            });
            _db.InventoryTransactions.Add(new InventoryTransaction
            {
                TenantId = _tenantContext.TenantId,
                ProductVariantId = variant.Id,
                TransactionType = InventoryTransactionType.CsvImport,
                Quantity = stock,
                ReferenceType = "CsvImport",
                CreatedBy = _tenantContext.UserId == Guid.Empty ? null : _tenantContext.UserId
            });
            importedVariants++;
        }

        await _db.SaveChangesAsync(ct);
        return new CsvImportResultDto(importedProducts, importedVariants, errors);
    }

    private static ProductDto ToDto(Product p)
    {
        var variantDtos = p.Variants.Select(ToVariantDto).ToList();
        return new ProductDto(
            p.Id, p.CategoryId, p.Category?.Name, p.Name, p.Description, p.Sku,
            p.Price, p.DiscountPrice, p.ImageUrl, p.IsActive,
            variantDtos.Sum(v => v.AvailableQuantity),
            variantDtos, p.CreatedAt);
    }

    private static ProductVariantDto ToVariantDto(ProductVariant v)
    {
        var avail = v.Inventory?.AvailableQuantity ?? 0;
        var res = v.Inventory?.ReservedQuantity ?? 0;
        var low = v.Inventory?.LowStockThreshold ?? 5;
        return new ProductVariantDto(v.Id, v.Sku, v.Size, v.Color, v.PriceOverride, avail, res, low, avail <= low, v.IsActive);
    }
}
