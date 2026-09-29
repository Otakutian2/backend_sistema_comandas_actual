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

    public class CustomerUpdate : CustomerPrincipal { }

    public class CustomerGet : CustomerPrincipal
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
        public bool IsFinalConsumer { get; set; }
        public CustomerDocumentTypeGet? DocumentType { get; set; }
        public List<CustomerAddressGet> AddressList { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Legacy: deben tener valor por defecto (no nullables en DB) para que Mapster no rompa.
        [ValidateNever] public string FirstName { get; set; } = string.Empty;
        [ValidateNever] public string LastName { get; set; } = string.Empty;
        [ValidateNever] public string Dni { get; set; } = string.Empty;
    }
}