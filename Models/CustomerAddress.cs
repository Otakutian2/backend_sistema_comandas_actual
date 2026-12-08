using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace proyecto_backend.Models
{
    [Table("customer_address")]
    public class CustomerAddress
    {
        public int Id { get; set; }

        [Column("customer_id")] [Required]
        public int CustomerId { get; set; }

        [Column("address")] [Required] [MaxLength(250)]
        public string Address { get; set; }

        [Column("is_primary")]
        public bool IsPrimary { get; set; } = false;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }

        public Customer Customer { get; set; }
    }
}