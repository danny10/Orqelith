using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OrqelithInventario.Modules.Productos.Entities;

[Index(nameof(OrganizationId), nameof(CreatedAtUtc), nameof(Id), Name = "IX_Product_ORG_FECHA_ID")]
[Table("Product")]
[Index(nameof(OrganizationId), nameof(Sku), IsUnique = true, Name = "IX_Product_ORG_SKU")]
public sealed class Product
{
    [Key]
    [Column("PRODUCT_ID")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("ORGANIZACION_ID")]
    public Guid OrganizationId
    {
        get; set;
    }

    [Required, MaxLength(50)]
    [Column("SKU")]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(50)]
    [Column("BARCODE")]
    public string? Barcode
    {
        get; set;
    }

    [Required, MaxLength(200)]
    [Column("NAME")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    [Column("DESCRIPTION")]
    public string? Description
    {
        get; set;
    }

    [Column("CATEGORY_ID")]
    public Guid? CategoryId
    {
        get; set;
    }

    [Column("BRAND_ID")]
    public Guid? BrandId
    {
        get; set;
    }

    [Column("UNIT_OF_MEASURE_ID")]
    public Guid UnitOfMeasureId
    {
        get; set;
    }

    [Column("ACTIVO")]
    public bool IsActive { get; set; } = true;

    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    [Timestamp]
    [Column("ROW_VERSION")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [Column("FECHA_ACTUALIZACION_UTC")]
    public DateTimeOffset? UpdatedAtUtc
    {
        get; set;
    }
}
