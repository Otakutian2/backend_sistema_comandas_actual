using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace proyecto_backend.Models
{
    public class Parameter
    {
        public int Id { get; set; }

        [Column("establishment_id")]
        public int EstablishmentId { get; set; }
        public Establishment Establishment { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("key")]
        public string Key { get; set; }

        [Required]
        [MaxLength(500)]
        [Column("value")]
        public string Value { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
