using Microsoft.EntityFrameworkCore;
using proyecto_backend.Models;
using proyecto_backend.Utils;

namespace proyecto_backend.Data
{
    public class DbInitializer
    {
        public async static void Initialize(CommandContext context)
        {
            if (!context.Category.Any())
            {
                await context.Category.AddRangeAsync(new List<Category>
                {
                    new Category() { Id = "C-001", Name = "Bebidas" },
                    new Category() { Id = "C-002", Name = "Combos" },
                    new Category() { Id = "C-003", Name = "Extras" },
                    new Category() { Id = "C-004", Name = "Hamburguesas" },
                    new Category() { Id = "C-005", Name = "Papas" }

                });

                context.SaveChanges();
            }

            if (!context.Establishment.Any())
            {
                await context.Establishment.AddRangeAsync(new List<Establishment>
                {
                    new Establishment() {
                        Name = "Sangunchería Wong",
                        Address = "Av.Izaguirre",
                        Phone = "942850902",
                        Ruc = "20509311412"
                    }
                });

                context.SaveChanges();
            }
            if (!context.CommandState.Any())
            {
                await context.CommandState.AddRangeAsync(new List<CommandState>
                {
                    new CommandState() {
                        Name = "Generado"
                    },
                    new CommandState() {
                        Name = "Preparado"
                    },
                     new CommandState() {
                        Name = "Pagado"
                    },
                });

                context.SaveChanges();
            }
            if (!context.PaymentMethod.Any())
            {
                await context.PaymentMethod.AddRangeAsync(new List<PaymentMethod>
                {
                    new PaymentMethod() { Name = "En efectivo" },
                    new PaymentMethod() { Name = "BCP" },
                    new PaymentMethod() { Name = "BBVA" },
                    new PaymentMethod() { Name = "Scotiabank" },
                    new PaymentMethod() { Name = "Interbank" },
                });

                context.SaveChanges();
            }

            // Seed CustomerDocumentType (idempotente)
            if (!context.CustomerDocumentType.Any())
            {
                await context.CustomerDocumentType.AddRangeAsync(
                    new CustomerDocumentType { Id = 1, Code = "DNI",        Name = "DNI" },
                    new CustomerDocumentType { Id = 2, Code = "RUC",        Name = "RUC" },
                    new CustomerDocumentType { Id = 3, Code = "CE",         Name = "Carnet de Extranjería" },
                    new CustomerDocumentType { Id = 4, Code = "PASAPORTE",  Name = "Pasaporte" },
                    new CustomerDocumentType { Id = 5, Code = "OTROS",      Name = "Otros" }
                );
                await context.SaveChangesAsync();
            }

            // Seed Customer (idempotente — sólo agrega si la tabla está vacía;
            // si ya existe la fila legacy, la retroalimenta con los nuevos campos sin sobrescribir)
            if (!context.Customer.Any())
            {
                await context.Customer.AddAsync(new Customer()
                {
                    FirstName = "Cliente",
                    LastName = string.Empty,
                    Dni = "88888888",
                    FullName = "Cliente",
                    Document = "88888888",
                    DocumentTypeId = 1,    // DNI
                    IsActive = true,
                    IsFinalConsumer = true,
                    CreatedAt = DateTime.Now
                });
                await context.SaveChangesAsync();
            }
            else
            {
                // Backfill defensivo de la fila legacy: sólo asigna los campos que están NULL,
                // nunca sobrescribe valores válidos ya ingresados por el usuario.
                var existing = await context.Customer.FirstOrDefaultAsync();
                if (existing != null)
                {
                    if (string.IsNullOrWhiteSpace(existing.FullName))
                        existing.FullName = ($"{existing.FirstName} {existing.LastName}").Trim();
                    if (string.IsNullOrWhiteSpace(existing.Document))
                        existing.Document = existing.Dni;
                    if (!existing.DocumentTypeId.HasValue)
                        existing.DocumentTypeId = 1;
                    if (!existing.IsFinalConsumer)
                        existing.IsFinalConsumer = true;
                    if (!existing.CreatedAt.HasValue || existing.CreatedAt == default)
                        existing.CreatedAt = DateTime.Now;
                    await context.SaveChangesAsync();
                }
            }

            if (!context.Role.Any())
            {
                await context.Role.AddRangeAsync(new List<Role>
                {
                    new Role() {Name = "Administrador"},
                    new Role() {Name = "Mesero"},
                    new Role() {Name = "Cajero"},
                    new Role() {Name = "Cocinero"},
                    new Role() {Name = "Gerente"},
                });

                context.SaveChanges();
            }

            if (!context.ReceiptType.Any())
            {
                await context.ReceiptType.AddRangeAsync(new List<ReceiptType>
                {
                    new ReceiptType() {Name = "Boleta"},
                    new ReceiptType() {Name = "Factura"}
                });

                context.SaveChanges();
            }

            if (!context.Employee.Any())
            {
                await context.Employee.AddRangeAsync(new List<Employee>
                {
                    new Employee()
                    {
                        FirstName = "Admin",
                        LastName = "Admin",
                        Phone = "999999999",
                        Dni = "75123512",
                        RoleId = 1,
                        User = new User()
                        {
                            Email = "admin@admin.com",
                            Password = SecurityUtils.HashPassword("admin")
                        }
                    },
                    new Employee()
                    {
                        FirstName = "Mesero",
                        LastName = "Mesero",
                        Phone = "999999998",
                        Dni = "72341264",
                        RoleId = 2,
                        User = new User()
                        {
                            Email = "mesero@mesero.com",
                            Password = SecurityUtils.HashPassword("mesero")
                        }
                    },
                    new Employee()
                    {
                        FirstName = "Cajero",
                        LastName = "Cajero",
                        Phone = "999999997",
                        Dni = "71235912",
                        RoleId = 3,
                        User = new User()
                        {
                            Email = "cajero@cajero.com",
                            Password = SecurityUtils.HashPassword("cajero")
                        }
                    },
                    new Employee()
                    {
                        FirstName = "Cocinero",
                        LastName = "Cocinero",
                        Phone = "999999996",
                        Dni = "64231231",
                        RoleId = 4,
                        User = new User()
                        {
                            Email = "cocinero@cocinero.com",
                            Password = SecurityUtils.HashPassword("cocinero")
                        }
                    },
                    new Employee()
                    {
                        FirstName = "Gerente",
                        LastName = "Gerente",
                        Phone = "999999995",
                        Dni = "85158921",
                        RoleId = 5,
                        User = new User()
                        {
                            Email = "gerente@gerente.com",
                            Password = SecurityUtils.HashPassword("gerente")
                        }
                    }
                });

                context.SaveChanges();
            }
        }
    }
}
