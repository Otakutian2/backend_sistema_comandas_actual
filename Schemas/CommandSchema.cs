using System.ComponentModel.DataAnnotations;

namespace proyecto_backend.Schemas
{
    public class CommandPrincipal
    {
        [Range(1, 9, ErrorMessage = "El campo 'Cantidad de Asientos' debe ser un número entero positivo no mayor a 9")]
        public int? SeatCount { get; set; }
        public string CustomerAnonymous { get; set; }
        public decimal Discount { get; set; }
        public string DiscountType { get; set; } = string.Empty;

        // ID del cliente asociado a la comanda (opcional: anónimo o consumidor final sin registro).
        public int? CustomerId { get; set; }

        // Pedido para llevar: dirección registrada del cliente (opcional; sin ella = recojo en local).
        public int? CustomerAddressId { get; set; }

        // Texto de la dirección de entrega. En la respuesta es la copia guardada;
        // en la petición solo se usa como texto libre para clientes anónimos.
        [MaxLength(250, ErrorMessage = "La dirección de entrega no puede superar los 250 caracteres")]
        public string DeliveryAddress { get; set; }
    }

    public class CommandCreate : CommandPrincipal
    {
        public int? TableRestaurantId { get; set; }

        [Required(ErrorMessage = "Los platos de la comanda son requeridas")]
        [MinLength(1, ErrorMessage = "La comanda debe tener al menos un plato")]
        public List<CommandDetailsCreate> CommandDetailsCollection { get; set; }
    }

    public class CommandUpdate : CommandPrincipal
    {
        [Required(ErrorMessage = "Los platos de la comanda son requeridas")]
        [MinLength(1, ErrorMessage = "La comanda debe tener al menos un plato")]
        public List<CommandDetailsCreate> CommandDetailsCollection { get; set; }
    }

    public class CommandGet : CommandPrincipal
    {
        public int Id { get; set; }
        public decimal TotalOrderPrice { get; set; }
        public DateTime CreatedAt { get; set; }
        public TableRestaurantGet TableRestaurant { get; set; }
        public CommandStateGet CommandState { get; set; }
        public EmployeeGet Employee { get; set; }
        public int? CustomerId { get; set; }
        public CustomerGet? Customer { get; set; }
        public List<CommandDetailsGet> CommandDetailsCollection { get; set; } = new List<CommandDetailsGet>();
    }

    public class CommandForTable : CommandPrincipal
    {
        public int Id { get; set; }
        public decimal TotalOrderPrice { get; set; }
        public DateTime CreatedAt { get; set; }
        public CommandStateGet CommandState { get; set; }
        public EmployeeGet Employee { get; set; }
        public decimal QuantityOfDish { get; set; }
    }
}
