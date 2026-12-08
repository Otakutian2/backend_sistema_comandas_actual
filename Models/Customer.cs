using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace proyecto_backend.Models
{
    [Table("customer")]
    public class Customer
    {
        public int Id { get; set; }

        [Column("first_name")]
        [Required]
        [MaxLength(50)]
        public string FirstName { get; set; }

        [Column("last_name")]
        [Required]
        [MaxLength(50)]
        public string LastName { get; set; }

        // Legacy: nullable para que los clientes sin documento no choquen en ix_customer_dni (índice filtrado)
        [MaxLength(20)]
        public string? Dni { get; set; }

        public List<Receipt> ReceiptCollection { get; } = new List<Receipt>();

        [Column("full_name")] [Required] [MaxLength(100)]
        public string FullName { get; set; }

        [Column("document")] [MaxLength(20)]
        public string? Document { get; set; }

        [Column("document_type_id")]
        public int? DocumentTypeId { get; set; }

        [Column("phone")] [MaxLength(20)]
        public string? Phone { get; set; }

        [Column("email")] [MaxLength(150)]
        public string? Email { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("is_final_consumer")]
        public bool IsFinalConsumer { get; set; } = false;

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }

        public CustomerDocumentType? DocumentType { get; set; }

        // Navegación inversa 1-a-muchos hacia las direcciones del cliente
        public List<CustomerAddress> CustomerAddressCollection { get; } = new List<CustomerAddress>();
    }
}
