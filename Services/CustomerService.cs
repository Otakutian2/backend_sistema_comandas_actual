using Mapster;
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using proyecto_backend.Schemas;

namespace proyecto_backend.Services
{
    public class CustomerService : ICustomer
    {
        private readonly CommandContext _context;

        public CustomerService(CommandContext context)
        {
            _context = context;
        }

        // === Métodos existentes (sin cambios) ===

        public async Task<bool> CreateCustomer(Customer customer)
        {
            bool result = false;

            try
            {
                _context.Customer.Add(customer);
                await _context.SaveChangesAsync();

                result = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }

            return result;
        }

        public async Task<Customer> GetById(int id)
        {
            var customer = await _context.Customer.FirstOrDefaultAsync(c => c.Id == id);

            return customer;
        }

        public async Task<Customer> FindCustomerByDni(string id)
        {
            var customer = await _context.Customer.FirstOrDefaultAsync(c => c.Dni == id);

            return customer;
        }

        public async Task<Customer> GetFirstOrDefault()
        {
            var customer = await _context.Customer.FirstOrDefaultAsync();

            return customer;
        }

        public async Task<List<Customer>> GetAll()
        {
            List<Customer> listCustomer = await _context.Customer.ToListAsync();

            return listCustomer;
        }

        public async Task<bool> IsDniUnique(string dni)
        {
            return await _context.Customer.AllAsync(e => e.Dni != dni);
        }

        // === Nuevos métodos (WU-05) ===

        public async Task<CustomerGet> CreateFromDtoAsync(CustomerCreate dto)
        {
            // Validar que si DocumentTypeId está seteado, también lo esté Document
            if (dto.DocumentTypeId.HasValue && string.IsNullOrWhiteSpace(dto.Document))
                throw new InvalidOperationException("Si se especifica el tipo de documento, el documento es requerido.");

            // Validar unicidad (Document, DocumentTypeId) si ambos están presentes
            if (!string.IsNullOrWhiteSpace(dto.Document) && dto.DocumentTypeId.HasValue)
            {
                var exists = await _context.Customer
                    .AnyAsync(c => c.Document == dto.Document && c.DocumentTypeId == dto.DocumentTypeId && c.IsActive);
                if (exists)
                    throw new InvalidOperationException($"Ya existe un cliente con el documento {dto.Document}.");
            }

            var customer = new Customer
            {
                FullName = dto.FullName,
                Document = dto.Document,
                DocumentTypeId = dto.DocumentTypeId,
                Phone = dto.Phone,
                Email = dto.Email,
                IsActive = true,
                IsFinalConsumer = false,  // explícito: nunca se crea otro consumidor final por API
                CreatedAt = DateTime.Now,
                // Legacy: derivados de FullName si están vacíos
                FirstName = dto.FirstName ?? dto.FullName.Split(' ').FirstOrDefault() ?? string.Empty,
                LastName = dto.LastName ?? string.Join(" ", dto.FullName.Split(' ').Skip(1)).Trim(),
                Dni = dto.Dni ?? dto.Document ?? string.Empty
            };

            await _context.Customer.AddAsync(customer);
            await _context.SaveChangesAsync();

            // Si hay direcciones, crearlas (respetando regla 1 primaria)
            if (dto.Addresses != null && dto.Addresses.Any())
            {
                var primaryCount = dto.Addresses.Count(a => a.IsPrimary);
                if (primaryCount > 1)
                    throw new InvalidOperationException("Sólo una dirección puede ser principal.");

                foreach (var dtoAddr in dto.Addresses)
                {
                    await _context.CustomerAddress.AddAsync(new CustomerAddress
                    {
                        CustomerId = customer.Id,
                        Address = dtoAddr.Address,
                        IsPrimary = dtoAddr.IsPrimary,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    });
                }
                await _context.SaveChangesAsync();
            }

            return (await GetByIdWithDetails(customer.Id))!;
        }

        public async Task<CustomerGet?> Update(int id, CustomerUpdate dto)
        {
            var customer = await _context.Customer
                .Include(c => c.DocumentType)
                .Include(c => c.CustomerAddressCollection)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null) return null;

            // Si es el consumidor final, no se permite modificar FullName/Document/IsActive
            // (protección del flag histórico). Sí se permite modificar Phone/Email.
            if (customer.IsFinalConsumer)
            {
                // Mantener: FullName, Document, DocumentTypeId, IsFinalConsumer, IsActive
                // Permitir modificar: Phone, Email, UpdatedAt
                customer.Phone = dto.Phone;
                customer.Email = dto.Email;
            }
            else
            {
                customer.FullName = dto.FullName;
                customer.Document = dto.Document;
                customer.DocumentTypeId = dto.DocumentTypeId;
                customer.Phone = dto.Phone;
                customer.Email = dto.Email;
            }
            customer.UpdatedAt = DateTime.Now;

            // Si hay direcciones en el DTO, sincronizarlas (regla 1 primaria activa por cliente)
            await SyncAddressesAsync(customer, dto.Addresses);

            await _context.SaveChangesAsync();
            return await GetByIdWithDetails(customer.Id);
        }

        public async Task<bool> Delete(int id)
        {
            var customer = await _context.Customer.FindAsync(id);
            if (customer == null) return false;
            if (customer.IsFinalConsumer)
            {
                throw new InvalidOperationException("El consumidor final no puede ser eliminado.");
            }
            customer.IsActive = false;
            customer.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> GetFinalConsumerIdAsync()
        {
            return await _context.Customer
                .Where(c => c.IsFinalConsumer && c.IsActive)
                .Select(c => c.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<CustomerGet?> GetByIdWithDetails(int id)
        {
            var customer = await _context.Customer
                .Include(c => c.DocumentType)
                .Include(c => c.CustomerAddressCollection.Where(a => a.IsActive))
                .FirstOrDefaultAsync(c => c.Id == id);
            return customer == null ? null : customer.Adapt<CustomerGet>();
        }

        public async Task<PagedResult<CustomerGet>> SearchAsync(CustomerSearchFilters filters, int page = 1, int pageSize = 20)
        {
            var query = _context.Customer
                .Include(c => c.DocumentType)
                .AsQueryable();

            if (!filters.IncludeInactive)
                query = query.Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(filters.FullName))
                query = query.Where(c => c.FullName.Contains(filters.FullName));

            if (!string.IsNullOrWhiteSpace(filters.Document))
                query = query.Where(c => c.Document != null && c.Document.Contains(filters.Document));

            if (!string.IsNullOrWhiteSpace(filters.Phone))
                query = query.Where(c => c.Phone != null && c.Phone.Contains(filters.Phone));

            if (filters.DocumentTypeId.HasValue)
                query = query.Where(c => c.DocumentTypeId == filters.DocumentTypeId);

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<CustomerGet>
            {
                Items = items.Select(c => c.Adapt<CustomerGet>()).ToList(),
                Total = total,
                Page = page,
                PageSize = pageSize
            };
        }

        // === Helpers privados ===

        // Política: el listado del DTO reemplaza las direcciones activas del cliente.
        // - Las direcciones activas existentes se soft-eliminan.
        // - Las del DTO se insertan como nuevas.
        // Sólo una dirección puede ser principal por cliente.
        private async Task SyncAddressesAsync(Customer customer, List<CustomerAddressPrincipal> dtoAddresses)
        {
            if (dtoAddresses == null) return;

            var existing = customer.CustomerAddressCollection.Where(a => a.IsActive).ToList();

            // 1. Soft delete de las direcciones activas existentes
            foreach (var addr in existing)
            {
                addr.IsActive = false;
                addr.UpdatedAt = DateTime.Now;
            }

            // 2. Validar regla de 1 primaria
            var primaryCount = dtoAddresses.Count(a => a.IsPrimary);
            if (primaryCount > 1)
                throw new InvalidOperationException("Sólo una dirección puede ser principal.");

            // 3. Insertar las nuevas
            foreach (var dtoAddr in dtoAddresses)
            {
                await _context.CustomerAddress.AddAsync(new CustomerAddress
                {
                    CustomerId = customer.Id,
                    Address = dtoAddr.Address,
                    IsPrimary = dtoAddr.IsPrimary,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                });
            }
        }

        public async Task<CustomerPurchaseHistoryDto?> GetPurchaseHistoryAsync(
            int customerId,
            DateTime? startDate = null,
            DateTime? endDate = null,
            int? receiptTypeId = null)
        {
            var customer = await _context.Customer
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == customerId);
            if (customer == null) return null;

            var baseReceiptsQuery = _context.Receipt
                .AsNoTracking()
                .Where(r => r.CustomerId == customerId);

            // 1. Estadísticas agregadas globales ejecutadas DIRECTO en base de datos (0 carga de entidades en memoria)
            var statsAgg = await baseReceiptsQuery
                .GroupBy(r => 1)
                .Select(g => new
                {
                    TotalPurchases = g.Count(),
                    TotalSpent = g.Sum(r => r.TotalPrice),
                    LastPurchaseDate = g.Max(r => (DateTime?)r.CreatedAt)
                })
                .FirstOrDefaultAsync();

            var totalPurchases = statsAgg?.TotalPurchases ?? 0;
            var totalSpent = statsAgg != null ? Math.Round(statsAgg.TotalSpent * 10) / 10 : 0m;
            var averageTicket = totalPurchases > 0 ? Math.Round(totalSpent / totalPurchases, 2) : 0m;
            var lastPurchaseDate = statsAgg?.LastPurchaseDate;

            // 2. Plato favorito ejecutado DIRECTO en base de datos (GROUP BY + TOP 1)
            var favoriteGroup = await (from r in _context.Receipt
                                       where r.CustomerId == customerId
                                       join cd in _context.CommandDetails on r.CommandId equals cd.CommandId
                                       join d in _context.Dish on cd.DishId equals d.Id
                                       group cd by d.Name into g
                                       orderby g.Sum(x => x.DishQuantity) descending
                                       select new
                                       {
                                           DishName = g.Key,
                                           TotalCount = g.Sum(x => x.DishQuantity)
                                       })
                                       .FirstOrDefaultAsync();

            var stats = new CustomerPurchaseStatsDto
            {
                TotalPurchases = totalPurchases,
                TotalSpent = totalSpent,
                AverageTicket = averageTicket,
                FavoriteDishName = favoriteGroup?.DishName,
                FavoriteDishCount = favoriteGroup?.TotalCount ?? 0,
                LastPurchaseDate = lastPurchaseDate
            };

            // 3. Consulta de recibos para la tabla (con filtros y limitada a 100 registros recientes para máxima velocidad)
            var filteredQuery = baseReceiptsQuery;

            if (startDate.HasValue)
            {
                filteredQuery = filteredQuery.Where(r => r.CreatedAt >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                var endOfDay = endDate.Value.Date.AddDays(1).AddTicks(-1);
                filteredQuery = filteredQuery.Where(r => r.CreatedAt <= endOfDay);
            }

            if (receiptTypeId.HasValue && receiptTypeId.Value > 0)
            {
                filteredQuery = filteredQuery.Where(r => r.ReceiptTypeId == receiptTypeId.Value);
            }

            var recentReceipts = await filteredQuery
                .OrderByDescending(r => r.CreatedAt)
                .Take(100)
                .Select(r => new
                {
                    r.Id,
                    r.CommandId,
                    ReceiptTypeName = r.ReceiptType != null ? r.ReceiptType.Name : "Comprobante",
                    r.CreatedAt,
                    TotalPrice = Math.Round(r.TotalPrice * 10) / 10,
                    Discount = r.Discount,
                    PaymentMethods = r.ReceiptDetailsCollection
                        .Where(rd => rd.PaymentMethod != null)
                        .Select(rd => rd.PaymentMethod.Name)
                        .Distinct()
                        .ToList()
                })
                .ToListAsync();

            if (!recentReceipts.Any())
            {
                return new CustomerPurchaseHistoryDto
                {
                    CustomerId = customer.Id,
                    CustomerFullName = customer.FullName ?? $"{customer.FirstName} {customer.LastName}".Trim(),
                    Stats = stats,
                    Purchases = new List<CustomerPurchaseItemDto>()
                };
            }

            var commandIds = recentReceipts.Select(r => r.CommandId).Distinct().ToList();

            // 4. Detalle de platos (guiado por ReceiptService.GetSalesDataPerDate)
            var dishesInfo = await (from cd in _context.CommandDetails
                                    join d in _context.Dish on cd.DishId equals d.Id
                                    where commandIds.Contains(cd.CommandId)
                                    select new
                                    {
                                        cd.Id,
                                        cd.CommandId,
                                        DishName = d.Name,
                                        cd.DishQuantity,
                                        cd.DishPrice,
                                        DishOrderPrice = Math.Round(cd.DishPrice * cd.DishQuantity, 2)
                                    })
                                    .ToListAsync();

            var commandDetailIds = dishesInfo.Select(d => d.Id).ToList();

            // 5. Extras de los platos (guiado por ReceiptService.GetSalesDataPerDate)
            var extrasInfo = await (from e in _context.CommandDetailsExtras
                                    join d in _context.Dish on e.ExtraDishId equals d.Id
                                    where commandDetailIds.Contains(e.CommandDetailsId)
                                    select new
                                    {
                                        e.CommandDetailsId,
                                        ExtraName = d.Name,
                                        ExtraQuantity = e.Quantity,
                                        ExtraPrice = d.Price,
                                        ExtraOrderPrice = Math.Round(d.Price * e.Quantity, 2)
                                    })
                                    .ToListAsync();

            var extrasLookup = extrasInfo
                .GroupBy(e => e.CommandDetailsId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => new CustomerPurchaseExtraItemDto
                    {
                        ExtraName = x.ExtraName,
                        Quantity = x.ExtraQuantity,
                        Price = Math.Round(x.ExtraPrice * 10) / 10,
                        Subtotal = x.ExtraOrderPrice
                    }).ToList()
                );

            var dishesLookup = dishesInfo
                .GroupBy(d => d.CommandId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(cd => new CustomerPurchaseDishItemDto
                    {
                        DishName = cd.DishName,
                        Quantity = cd.DishQuantity,
                        Price = Math.Round(cd.DishPrice * 10) / 10,
                        Subtotal = cd.DishOrderPrice,
                        Extras = extrasLookup.TryGetValue(cd.Id, out var extrasList) ? extrasList : new List<CustomerPurchaseExtraItemDto>()
                    }).ToList()
                );

            var purchases = recentReceipts.Select(r => new CustomerPurchaseItemDto
            {
                ReceiptId = r.Id,
                CommandId = r.CommandId,
                ReceiptTypeName = r.ReceiptTypeName,
                CreatedAt = r.CreatedAt,
                TotalPrice = r.TotalPrice,
                Discount = r.Discount,
                PaymentMethods = r.PaymentMethods,
                Dishes = dishesLookup.TryGetValue(r.CommandId, out var dishesList) ? dishesList : new List<CustomerPurchaseDishItemDto>()
            }).ToList();

            return new CustomerPurchaseHistoryDto
            {
                CustomerId = customer.Id,
                CustomerFullName = customer.FullName ?? $"{customer.FirstName} {customer.LastName}".Trim(),
                Stats = stats,
                Purchases = purchases
            };
        }
    }
}