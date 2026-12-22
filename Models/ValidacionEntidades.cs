using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace NorthwindWeb.Models;

[ModelMetadataType(typeof(ProductMetadata))]
public partial class Product
{
}

public class ProductMetadata
{
    [Display(Name = "Producto")]
    [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
    [StringLength(40, ErrorMessage = "El nombre admite como máximo 40 caracteres.")]
    public string ProductName { get; set; } = null!;

    [Display(Name = "Proveedor")]
    public short? SupplierId { get; set; }

    [Display(Name = "Categoría")]
    public short? CategoryId { get; set; }

    [Display(Name = "Presentación")]
    [StringLength(20, ErrorMessage = "La presentación admite como máximo 20 caracteres.")]
    public string? QuantityPerUnit { get; set; }

    [Display(Name = "Precio")]
    [Range(0, 99999999, ErrorMessage = "El precio debe estar entre 0 y 99999999.")]
    public decimal? UnitPrice { get; set; }

    [Display(Name = "Stock")]
    [Range(0, 32767, ErrorMessage = "El stock debe estar entre 0 y 32767.")]
    public short? UnitsInStock { get; set; }

    [Display(Name = "Unidades pedidas")]
    [Range(0, 32767, ErrorMessage = "Las unidades pedidas deben estar entre 0 y 32767.")]
    public short? UnitsOnOrder { get; set; }

    [Display(Name = "Punto de reorden")]
    [Range(0, 32767, ErrorMessage = "El punto de reorden debe estar entre 0 y 32767.")]
    public short? ReorderLevel { get; set; }

    [Display(Name = "Descontinuado")]
    public bool Discontinued { get; set; }
}

[ModelMetadataType(typeof(CustomerMetadata))]
public partial class Customer
{
}

public class CustomerMetadata
{
    [Display(Name = "Código")]
    [Required(ErrorMessage = "El código del cliente es obligatorio.")]
    [StringLength(5, MinimumLength = 5, ErrorMessage = "El código debe tener exactamente 5 caracteres.")]
    public string CustomerId { get; set; } = null!;

    [Display(Name = "Compañía")]
    [Required(ErrorMessage = "El nombre de la compañía es obligatorio.")]
    [StringLength(40, ErrorMessage = "La compañía admite como máximo 40 caracteres.")]
    public string CompanyName { get; set; } = null!;

    [Display(Name = "Contacto")]
    [StringLength(30, ErrorMessage = "El contacto admite como máximo 30 caracteres.")]
    public string? ContactName { get; set; }

    [Display(Name = "Cargo")]
    [StringLength(30, ErrorMessage = "El cargo admite como máximo 30 caracteres.")]
    public string? ContactTitle { get; set; }

    [Display(Name = "Dirección")]
    [StringLength(60)]
    public string? Address { get; set; }

    [Display(Name = "Ciudad")]
    [StringLength(15)]
    public string? City { get; set; }

    [Display(Name = "Región")]
    [StringLength(15)]
    public string? Region { get; set; }

    [Display(Name = "Código postal")]
    [StringLength(10)]
    public string? PostalCode { get; set; }

    [Display(Name = "País")]
    [StringLength(15)]
    public string? Country { get; set; }

    [Display(Name = "Teléfono")]
    [StringLength(24)]
    public string? Phone { get; set; }

    [Display(Name = "Fax")]
    [StringLength(24)]
    public string? Fax { get; set; }
}

[ModelMetadataType(typeof(EmployeeMetadata))]
public partial class Employee
{
}

public class EmployeeMetadata
{
    [Display(Name = "Apellido")]
    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [StringLength(20, ErrorMessage = "El apellido admite como máximo 20 caracteres.")]
    public string LastName { get; set; } = null!;

    [Display(Name = "Nombre")]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(10, ErrorMessage = "El nombre admite como máximo 10 caracteres.")]
    public string FirstName { get; set; } = null!;

    [Display(Name = "Cargo")]
    [StringLength(30)]
    public string? Title { get; set; }

    [Display(Name = "Tratamiento")]
    [StringLength(25)]
    public string? TitleOfCourtesy { get; set; }

    [Display(Name = "Nacimiento")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Contratación")]
    public DateOnly? HireDate { get; set; }

    [Display(Name = "Dirección")]
    [StringLength(60)]
    public string? Address { get; set; }

    [Display(Name = "Ciudad")]
    [StringLength(15)]
    public string? City { get; set; }

    [Display(Name = "Región")]
    [StringLength(15)]
    public string? Region { get; set; }

    [Display(Name = "Código postal")]
    [StringLength(10)]
    public string? PostalCode { get; set; }

    [Display(Name = "País")]
    [StringLength(15)]
    public string? Country { get; set; }

    [Display(Name = "Teléfono")]
    [StringLength(24)]
    public string? HomePhone { get; set; }

    [Display(Name = "Extensión")]
    [StringLength(4)]
    public string? Extension { get; set; }

    [Display(Name = "Notas")]
    public string? Notes { get; set; }

    [Display(Name = "Reporta a")]
    public short? ReportsTo { get; set; }
}

[ModelMetadataType(typeof(OrderMetadata))]
public partial class Order : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OrderDate is not null && RequiredDate is not null && RequiredDate < OrderDate)
        {
            yield return new ValidationResult(
                "La fecha requerida no puede ser anterior a la fecha del pedido.",
                new[] { nameof(RequiredDate) });
        }

        if (OrderDate is not null && ShippedDate is not null && ShippedDate < OrderDate)
        {
            yield return new ValidationResult(
                "La fecha de envío no puede ser anterior a la fecha del pedido.",
                new[] { nameof(ShippedDate) });
        }
    }
}

public class OrderMetadata
{
    [Display(Name = "Cliente")]
    [StringLength(5)]
    public string? CustomerId { get; set; }

    [Display(Name = "Empleado")]
    public short? EmployeeId { get; set; }

    [Display(Name = "Fecha del pedido")]
    public DateOnly? OrderDate { get; set; }

    [Display(Name = "Fecha requerida")]
    public DateOnly? RequiredDate { get; set; }

    [Display(Name = "Fecha de envío")]
    public DateOnly? ShippedDate { get; set; }

    [Display(Name = "Transportista")]
    public short? ShipVia { get; set; }

    [Display(Name = "Flete")]
    [Range(0, 99999999, ErrorMessage = "El flete debe estar entre 0 y 99999999.")]
    public decimal? Freight { get; set; }

    [Display(Name = "Destinatario")]
    [StringLength(40)]
    public string? ShipName { get; set; }

    [Display(Name = "Dirección de envío")]
    [StringLength(60)]
    public string? ShipAddress { get; set; }

    [Display(Name = "Ciudad de envío")]
    [StringLength(15)]
    public string? ShipCity { get; set; }

    [Display(Name = "Región de envío")]
    [StringLength(15)]
    public string? ShipRegion { get; set; }

    [Display(Name = "Código postal de envío")]
    [StringLength(10)]
    public string? ShipPostalCode { get; set; }

    [Display(Name = "País de envío")]
    [StringLength(15)]
    public string? ShipCountry { get; set; }
}
