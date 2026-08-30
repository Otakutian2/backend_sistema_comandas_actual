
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
        public DbSet<CommandDetailsExtras> CommandDetailsExtras { get; set; } = default!;
        public DbSet<Parameter> Parameter { get; set; } = default!;
    }
}
