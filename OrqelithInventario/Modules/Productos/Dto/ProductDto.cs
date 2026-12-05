using System;
using System.ComponentModel.DataAnnotations;

namespace OrqelithInventario.Modules.Productos.Dto;

public class ProductCreateDto
{
    [Required, MaxLength(50)]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Barcode
    {
        get; set;
    }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description
    {
        get; set;
    }

    public Guid? CategoryId
    {
        get; set;
    }

    public Guid? BrandId
    {
        get; set;
    }

    public Guid UnitOfMeasureId
    {
        get; set;
    }
}

public sealed class ProductUpdateDto : ProductCreateDto
{
    [Required]
    public bool? IsActive
    {
        get; set;
    }

    [Required, MinLength(8), MaxLength(8)]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public sealed class ProductResponseDto
{
    public Guid Id
    {
        get; set;
    }

    public string Sku { get; set; } = string.Empty;

    public string? Barcode
    {
        get; set;
    }

    public string Name { get; set; } = string.Empty;

    public string? Description
    {
        get; set;
    }

    public Guid? CategoryId
    {
        get; set;
    }

    public Guid? BrandId
    {
        get; set;
    }

    public Guid UnitOfMeasureId
    {
        get; set;
    }

    public bool IsActive
    {
        get; set;
    }

    public DateTimeOffset CreatedAtUtc
    {
        get; set;
    }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public DateTimeOffset? UpdatedAtUtc
    {
        get; set;
    }
}

public sealed class ProductFilterDto
{
    public Guid? Id
    {
        get; set;
    }

    [MaxLength(50)]
    public string? Sku
    {
        get; set;
    }

    [MaxLength(50)]
    public string? Barcode
    {
        get; set;
    }

    [MaxLength(200)]
    public string? Name
    {
        get; set;
    }

    public Guid? CategoryId
    {
        get; set;
    }

    public Guid? BrandId
    {
        get; set;
    }

    public Guid? UnitOfMeasureId
    {
        get; set;
    }

    public bool? IsActive
    {
        get; set;
    }
}
