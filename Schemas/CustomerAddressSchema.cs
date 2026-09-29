using System.ComponentModel.DataAnnotations;

namespace proyecto_backend.Schemas
{
    public class CustomerAddressPrincipal
    {
        [Required(ErrorMessage = "El campo 'Dirección' es requerido")]
        [MinLength(5, ErrorMessage = "La dirección debe tener al menos 5 caracteres")]
        [MaxLength(250, ErrorMessage = "La dirección no puede exceder 250 caracteres")]
        public string Address { get; set; }

        // Indica si esta dirección es la principal del cliente.
        // Sólo una dirección activa puede ser principal por cliente (regla validada en el servicio + índice único filtrado en DB).
        public bool IsPrimary { get; set; } = false;
    }

    public class CustomerAddressGet : CustomerAddressPrincipal
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}