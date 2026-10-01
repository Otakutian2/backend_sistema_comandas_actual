using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace proyecto_backend.Models
{
    [Table("customer_document_type")]
    [Index(nameof(Code), IsUnique = true)]
    public class CustomerDocumentType
    {
        public int Id { get; set; }

        [Column("name")] [Required] [MaxLength(50)]
        public string Name { get; set; }

        [Column("code")] [Required] [MaxLength(10)]
        public string Code { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")] [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }
    }
}