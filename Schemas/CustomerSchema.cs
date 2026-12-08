using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace proyecto_backend.Schemas
{
    public class CustomerPrincipal
    {
        [Required(ErrorMessage = "El campo 'Nombre completo' es requerido")]
        [MinLength(3, ErrorMessage = "El nombre completo debe tener al menos 3 caracteres")]
        [MaxLength(100, ErrorMessage = "El nombre completo no puede exceder 100 caracteres")]
        public string FullName { get; set; }

        [MaxLength(20, ErrorMessage = "El documento no puede exceder 20 caracteres")]
        public string? Document { get; set; }

        public int? DocumentTypeId { get; set; }

        [MaxLength(20, ErrorMessage = "El teléfono no puede exceder 20 caracteres")]
        public string? Phone { get; set; }

        [MaxLength(150, ErrorMessage = "El email no puede exceder 150 caracteres")]
        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        public string? Email { get; set; }

        [ValidateNever]
        public List<CustomerAddressPrincipal> Addresses { get; set; } = new();

        // Legacy: mantenidos para Mapster (no se exponen en validación; ver WU-05 que actualiza ReportService).
        [ValidateNever] public string? FirstName { get; set; }
        [ValidateNever] public string? LastName { get; set; }
        [ValidateNever] public string? Dni { get; set; }
    }

    public class CustomerCreate : CustomerPrincipal { }

    // Datos a verificar antes de crear un cliente (coincidencias y duplicados).
    public class CustomerDuplicateCheckRequest
    {
        public string? FullName { get; set; }
        public string? Document { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
    }

    // Resultado de la verificación. NameMatches solo avisa; Document/Phone/Email bloquean la creación.
    public class CustomerDuplicateCheckResult
    {
        public List<CustomerGet> NameMatches { get; set; } = new();
        public CustomerGet? DocumentMatch { get; set; }
        public CustomerGet? PhoneMatch { get; set; }
        public CustomerGet? EmailMatch { get; set; }
        public bool HasBlockingDuplicates => DocumentMatch != null || PhoneMatch != null || EmailMatch != null;
    }

    // Error de creación bloqueado por duplicado: campo (camelCase) => mensaje.
    public class DuplicateCustomerException : InvalidOperationException
    {
        public Dictionary<string, string> Errors { get; }
        public int? ExistingCustomerId { get; }

        public DuplicateCustomerException(Dictionary<string, string> errors, int? existingCustomerId)
            : base(string.Join(" ", errors.Values))
        {
            Errors = errors;
            ExistingCustomerId = existingCustomerId;
        }
    }

    public class CustomerUpdate : CustomerPrincipal { }

    public class CustomerGet : CustomerPrincipal
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
        public bool IsFinalConsumer { get; set; }
        public CustomerDocumentTypeGet? DocumentType { get; set; }
        public List<CustomerAddressGet> AddressList { get; set; } = new();
        public string? PrimaryAddress { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Legacy: valor por defecto para que Mapster no rompa (dni puede ser NULL en DB).
        [ValidateNever] public string FirstName { get; set; } = string.Empty;
        [ValidateNever] public string LastName { get; set; } = string.Empty;
        [ValidateNever] public string Dni { get; set; } = string.Empty;
    }

    public class CustomerPurchaseStatsDto
    {
        public int TotalPurchases { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal AverageTicket { get; set; }
        public string? FavoriteDishName { get; set; }
        public int FavoriteDishCount { get; set; }
        public decimal TotalDiscount { get; set; }
        public int DiscountedPurchases { get; set; }
        public DateTime? FirstPurchaseDate { get; set; }
        public DateTime? LastPurchaseDate { get; set; }
    }

    public class CustomerPurchaseExtraItemDto
    {
        public string ExtraName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class CustomerPurchaseDishItemDto
    {
        public string DishName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Subtotal { get; set; }
        public List<CustomerPurchaseExtraItemDto> Extras { get; set; } = new();
    }

    public class CustomerPurchaseItemDto
    {
        public int ReceiptId { get; set; }
        public int CommandId { get; set; }
        public string ReceiptTypeName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public decimal TotalPrice { get; set; }
        public decimal Discount { get; set; }
        // Pedido para llevar (comanda sin mesa) y su dirección de entrega guardada (null = recojo en local).
        public bool IsTakeaway { get; set; }
        public string? DeliveryAddress { get; set; }
        public List<string> PaymentMethods { get; set; } = new();
        public List<CustomerPurchaseDishItemDto> Dishes { get; set; } = new();
    }

    public class CustomerPurchaseHistoryDto
    {
        public int CustomerId { get; set; }
        public string CustomerFullName { get; set; } = string.Empty;
        public CustomerPurchaseStatsDto Stats { get; set; } = new();
        // KPIs de todo el historial del cliente, sin filtros de fecha ni comprobante.
        public CustomerPurchaseStatsDto LifetimeStats { get; set; } = new();
        public List<CustomerPurchaseItemDto> Purchases { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}