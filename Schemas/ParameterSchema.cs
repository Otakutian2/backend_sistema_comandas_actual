using System.ComponentModel.DataAnnotations;

namespace proyecto_backend.Schemas
{
    // Los DTOs CRUD van en Schemas/ para mantener consistencia con el resto del proyecto
    // (EstablishmentSchema, ReceiptSchema, DishSchema, etc.).
    public class ParameterCreate
    {
        [Required(ErrorMessage = "El campo 'Id Establecimiento' es requerido")]
        public int EstablishmentId { get; set; }

        [Required(ErrorMessage = "El campo 'Key' es requerido")]
        [MaxLength(50, ErrorMessage = "El campo 'Key' debe tener una longitud máxima de 50 caracteres")]
        public string Key { get; set; }

        [Required(ErrorMessage = "El campo 'Value' es requerido")]
        [MaxLength(500, ErrorMessage = "El campo 'Value' debe tener una longitud máxima de 500 caracteres")]
        public string Value { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class ParameterGet
    {
        public int Id { get; set; }
        public int EstablishmentId { get; set; }
        public string Key { get; set; }
        public string Value { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
