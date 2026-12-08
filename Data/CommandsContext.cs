
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Models;

namespace proyecto_backend.Data
{
    public class CommandContext : DbContext
    {
        public CommandContext(DbContextOptions<CommandContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Receipt>(entity =>
            {
                entity.HasOne(e => e.Employee)
                .WithMany(e => e.ReceiptCollection)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.NoAction);

                entity.HasIndex(r => new { r.CustomerId, r.CreatedAt });
                // Listado de comprobantes ordenado/filtrado por fecha.
                entity.HasIndex(r => r.CreatedAt);
            });

            // La FK de Parameter hacia Establishment también usa NoAction para no
            // eliminar parámetros en cascada al borrar un establecimiento.
            modelBuilder.Entity<Parameter>(entity =>
            {
                entity.HasOne(e => e.Establishment)
                .WithMany()
                .HasForeignKey(e => e.EstablishmentId)
                .OnDelete(DeleteBehavior.NoAction);

                // Índice único sobre (EstablishmentId, Key) sólo cuando IsActive = 1
                // para evitar duplicados activos por combinación establecimiento/clave
                entity.HasIndex(p => new { p.EstablishmentId, p.Key })
                      .HasFilter("[is_active] = 1")
                      .IsUnique();
            });

            // CustomerAddress → Customer (muchos-a-uno, NoAction)
            // No se elimina en cascada para no perder direcciones al borrar un cliente.
            modelBuilder.Entity<CustomerAddress>()
                .HasOne(ca => ca.Customer)
                .WithMany(c => c.CustomerAddressCollection)
                .HasForeignKey(ca => ca.CustomerId)
                .OnDelete(DeleteBehavior.NoAction);

            // DNI único solo cuando está informado: los clientes sin documento guardan NULL
            modelBuilder.Entity<Customer>()
                .HasIndex(c => c.Dni)
                .IsUnique()
                .HasFilter("[dni] IS NOT NULL");

            // Customer → CustomerDocumentType (muchos-a-uno, NoAction)
            // El tipo de documento no debe arrastrar clientes al ser eliminado.
            modelBuilder.Entity<Customer>()
                .HasOne(c => c.DocumentType)
                .WithMany()
                .HasForeignKey(c => c.DocumentTypeId)
                .OnDelete(DeleteBehavior.NoAction);

            // Command → Customer (FK opcional, NoAction)
            // El cliente no debe arrastrar comandas al ser eliminado.
            modelBuilder.Entity<Command>()
                .HasOne(c => c.Customer)
                .WithMany()
                .HasForeignKey(c => c.CustomerId)
                .OnDelete(DeleteBehavior.NoAction);

            // Command → CustomerAddress (FK opcional, NoAction): la dirección de entrega
            // no debe arrastrar comandas; el texto queda además copiado en delivery_address.
            modelBuilder.Entity<Command>()
                .HasOne(c => c.CustomerAddress)
                .WithMany()
                .HasForeignKey(c => c.CustomerAddressId)
                .OnDelete(DeleteBehavior.NoAction);
        }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseLowerCaseNamingConvention();
        }

        public DbSet<Employee> Employee { get; set; } = default!;
        public DbSet<User> User { get; set; } = default!;
        public DbSet<Role> Role { get; set; } = default!;
        public DbSet<Receipt> Receipt { get; set; }
        public DbSet<Dish> Dish { get; set; }
        public DbSet<Category> Category { get; set; } = default!;
        public DbSet<TableRestaurant> TableRestaurant { get; set; } = default!;
        public DbSet<CommandState> CommandState { get; set; } = default!;
        public DbSet<Command> Command { get; set; } = default!;
        public DbSet<CommandDetails> CommandDetails { get; set; } = default!;
        public DbSet<Establishment> Establishment { get; set; } = default!;
        public DbSet<Cash> Cash { get; set; } = default!;
        public DbSet<PaymentMethod> PaymentMethod { get; set; } = default!;
        public DbSet<ReceiptType> ReceiptType { get; set; } = default!;
        public DbSet<ReceiptDetails> ReceiptDetails { get; set; } = default!;
        public DbSet<Customer> Customer { get; set; } = default!;
        public DbSet<CustomerDocumentType> CustomerDocumentType { get; set; } = default!;
        public DbSet<CustomerAddress> CustomerAddress { get; set; } = default!;
        public DbSet<CommandDetailsExtras> CommandDetailsExtras { get; set; } = default!;
        public DbSet<Parameter> Parameter { get; set; } = default!;
    }
}
