using Mapster;
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using proyecto_backend.Schemas;
using proyecto_backend.Utils;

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

        // Coincidencias para crear un cliente, comparando sin mayúsculas/minúsculas, espacios de más ni tildes.
        // - Nombre idéntico: solo aviso (puede haber homónimos).
        // - Documento: bloquea contra cualquier cliente (también dados de baja: el índice único de dni lo exige).
        // - Teléfono / email: bloquean contra clientes activos.
        public async Task<CustomerDuplicateCheckResult> CheckDuplicatesAsync(CustomerDuplicateCheckRequest request)
        {
            var nameKey = CustomerNormalizer.NameKey(request.FullName);
            var documentKey = CustomerNormalizer.DocumentKey(request.Document);
            var phoneKey = CustomerNormalizer.PhoneKey(request.Phone);
            var emailKey = CustomerNormalizer.EmailKey(request.Email);

            var result = new CustomerDuplicateCheckResult();
            if (nameKey.Length == 0 && documentKey.Length == 0 && phoneKey.Length == 0 && emailKey.Length == 0)
                return result;

            // Proyección liviana; la comparación normalizada (tildes, espacios) se hace en memoria.
            var candidates = await _context.Customer
                .AsNoTracking()
                .Select(c => new { c.Id, c.FullName, c.Document, c.Dni, c.Phone, c.Email, c.IsActive, c.IsFinalConsumer })
                .ToListAsync();

            // Nombres idénticos primero, luego parecidos (ver CustomerNormalizer.IsSimilarName).
            var nameIds = nameKey.Length == 0
                ? new List<int>()
                : candidates
                    .Where(c => c.IsActive && !c.IsFinalConsumer)
                    .Select(c => new { c.Id, Key = CustomerNormalizer.NameKey(c.FullName) })
                    .Where(c => CustomerNormalizer.IsSimilarName(nameKey, c.Key))
                    .OrderBy(c => c.Key == nameKey ? 0 : 1)
                    .ThenBy(c => c.Key)
                    .Select(c => c.Id).Take(10).ToList();

            int? documentId = documentKey.Length == 0
                ? null
                : candidates.FirstOrDefault(c =>
                    CustomerNormalizer.DocumentKey(c.Document) == documentKey ||
                    CustomerNormalizer.DocumentKey(c.Dni) == documentKey)?.Id;

            int? phoneId = phoneKey.Length == 0
                ? null
                : candidates.FirstOrDefault(c => c.IsActive && !c.IsFinalConsumer &&
                    CustomerNormalizer.PhoneKey(c.Phone) == phoneKey)?.Id;

            int? emailId = emailKey.Length == 0
                ? null
                : candidates.FirstOrDefault(c => c.IsActive && !c.IsFinalConsumer &&
                    CustomerNormalizer.EmailKey(c.Email) == emailKey)?.Id;

            foreach (var id in nameIds)
            {
                var match = await GetByIdWithDetails(id);
                if (match != null) result.NameMatches.Add(match);
            }
            if (documentId != null) result.DocumentMatch = await GetByIdWithDetails(documentId.Value);
            if (phoneId != null) result.PhoneMatch = await GetByIdWithDetails(phoneId.Value);
            if (emailId != null) result.EmailMatch = await GetByIdWithDetails(emailId.Value);
            return result;
        }

        private static string Describe(CustomerGet c) =>
            c.IsActive ? $"\"{c.FullName}\"" : $"\"{c.FullName}\" (dado de baja)";

        public async Task<CustomerGet> CreateFromDtoAsync(CustomerCreate dto)
        {
            // 1. Limpieza: sin espacios al inicio/fin ni repetidos; vacíos => null.
            dto.FullName = CustomerNormalizer.Clean(dto.FullName) ?? string.Empty;
            dto.Document = CustomerNormalizer.Clean(dto.Document);
            dto.Phone = CustomerNormalizer.Clean(dto.Phone);
            dto.Email = CustomerNormalizer.Clean(dto.Email)?.ToLowerInvariant();

            if (dto.FullName.Length < 3)
                throw new DuplicateCustomerException(
                    new Dictionary<string, string> { ["fullName"] = "El nombre completo debe tener al menos 3 caracteres." }, null);

            // Validar que si DocumentTypeId está seteado, también lo esté Document
            if (dto.DocumentTypeId.HasValue && string.IsNullOrWhiteSpace(dto.Document))
                throw new DuplicateCustomerException(
                    new Dictionary<string, string> { ["document"] = "Si se especifica el tipo de documento, el número es requerido." }, null);

            // 2. Direcciones: limpias, mínimo 5 caracteres, sin repetidas, como máximo una principal.
            var addresses = (dto.Addresses ?? new List<CustomerAddressPrincipal>())
                .Select(a => new { Address = CustomerNormalizer.Clean(a.Address), a.IsPrimary })
                .ToList();
            var addressErrors = new Dictionary<string, string>();
            if (addresses.Any(a => a.Address == null || a.Address.Length < 5))
                addressErrors["addresses"] = "Cada dirección debe tener al menos 5 caracteres (eliminá las filas vacías).";
            else if (addresses.Any(a => a.Address!.Length > 250))
                addressErrors["addresses"] = "Cada dirección puede tener como máximo 250 caracteres.";
            else if (addresses.GroupBy(a => CustomerNormalizer.NameKey(a.Address)).Any(g => g.Count() > 1))
                addressErrors["addresses"] = "Hay direcciones repetidas.";
            else if (addresses.Count(a => a.IsPrimary) > 1)
                addressErrors["addresses"] = "Sólo una dirección puede ser principal.";
            if (addressErrors.Count > 0)
                throw new DuplicateCustomerException(addressErrors, null);

            // 3. Duplicados que bloquean: documento, teléfono, email.
            var check = await CheckDuplicatesAsync(new CustomerDuplicateCheckRequest
            {
                Document = dto.Document,
                Phone = dto.Phone,
                Email = dto.Email
            });
            if (check.HasBlockingDuplicates)
            {
                var errors = new Dictionary<string, string>();
                if (check.DocumentMatch != null)
                    errors["document"] = $"El documento {dto.Document} ya está registrado para {Describe(check.DocumentMatch)}.";
                if (check.PhoneMatch != null)
                    errors["phone"] = $"El teléfono {dto.Phone} ya está registrado para {Describe(check.PhoneMatch)}.";
                if (check.EmailMatch != null)
                    errors["email"] = $"El email {dto.Email} ya está registrado para {Describe(check.EmailMatch)}.";
                var existing = check.DocumentMatch ?? check.PhoneMatch ?? check.EmailMatch;
                throw new DuplicateCustomerException(errors, existing?.Id);
            }

            // 4. Cliente + direcciones en una sola transacción (no quedan clientes a medias).
            await using var transaction = await _context.Database.BeginTransactionAsync();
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
                Dni = string.IsNullOrWhiteSpace(dto.Dni) ? dto.Document : dto.Dni
            };

            try
            {
                await _context.Customer.AddAsync(customer);
                await _context.SaveChangesAsync();

                bool hasPrimary = addresses.Any(a => a.IsPrimary);
                for (int i = 0; i < addresses.Count; i++)
                {
                    await _context.CustomerAddress.AddAsync(new CustomerAddress
                    {
                        CustomerId = customer.Id,
                        Address = addresses[i].Address!,
                        // Si ninguna se marcó como principal, la primera lo es.
                        IsPrimary = hasPrimary ? addresses[i].IsPrimary : i == 0,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    });
                }
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                // Carrera con otra alta simultánea o restricción única de la BD (p. ej. ix_customer_dni).
                throw new InvalidOperationException(
                    "No se pudo guardar el cliente: alguno de sus datos (documento, teléfono o email) acaba de ser registrado. Verificá y volvé a intentar.");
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

            // Dirección principal activa de los clientes de la página (una sola consulta)
            var customerIds = items.Select(c => c.Id).ToList();
            var primaryAddresses = await _context.CustomerAddress
                .AsNoTracking()
                .Where(a => customerIds.Contains(a.CustomerId) && a.IsPrimary && a.IsActive)
                .Select(a => new { a.CustomerId, a.Address })
                .ToListAsync();
            var primaryLookup = primaryAddresses
                .GroupBy(a => a.CustomerId)
                .ToDictionary(g => g.Key, g => g.First().Address);

            return new PagedResult<CustomerGet>
            {
                Items = items.Select(c =>
                {
                    var dto = c.Adapt<CustomerGet>();
                    dto.PrimaryAddress = primaryLookup.TryGetValue(c.Id, out var address) ? address : null;
                    return dto;
                }).ToList(),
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

        // Agregados (en base de datos) + plato favorito sobre un conjunto de comprobantes.
        private async Task<CustomerPurchaseStatsDto> BuildPurchaseStatsAsync(IQueryable<Receipt> receipts)
        {
            var agg = await receipts
                .GroupBy(r => 1)
                .Select(g => new
                {
                    TotalPurchases = g.Count(),
                    TotalSpent = g.Sum(r => r.TotalPrice),
                    TotalDiscount = g.Sum(r => r.Discount),
                    DiscountedPurchases = g.Count(r => r.Discount > 0),
                    FirstPurchaseDate = g.Min(r => (DateTime?)r.CreatedAt),
                    LastPurchaseDate = g.Max(r => (DateTime?)r.CreatedAt)
                })
                .FirstOrDefaultAsync();

            var totalPurchases = agg?.TotalPurchases ?? 0;
            var totalSpent = agg != null ? Math.Round(agg.TotalSpent * 10) / 10 : 0m;

            var favoriteGroup = await (from r in receipts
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

            return new CustomerPurchaseStatsDto
            {
                TotalPurchases = totalPurchases,
                TotalSpent = totalSpent,
                AverageTicket = totalPurchases > 0 ? Math.Round(totalSpent / totalPurchases, 2) : 0m,
                TotalDiscount = agg != null ? Math.Round(agg.TotalDiscount, 2) : 0m,
                DiscountedPurchases = agg?.DiscountedPurchases ?? 0,
                FavoriteDishName = favoriteGroup?.DishName,
                FavoriteDishCount = favoriteGroup?.TotalCount ?? 0,
                FirstPurchaseDate = agg?.FirstPurchaseDate,
                LastPurchaseDate = agg?.LastPurchaseDate
            };
        }

        public async Task<CustomerPurchaseHistoryDto?> GetPurchaseHistoryAsync(
            int customerId,
            DateTime? startDate = null,
            DateTime? endDate = null,
            int? receiptTypeId = null,
            int page = 1,
            int pageSize = 10)
        {
            var customer = await _context.Customer
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == customerId);
            if (customer == null) return null;

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 50) pageSize = 50;

            // 1. Filtros (fecha y tipo de comprobante) compartidos por KPIs y tabla
            var filteredQuery = _context.Receipt
                .AsNoTracking()
                .Where(r => r.CustomerId == customerId);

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

            // 2. KPIs del rango filtrado y del historial completo (sin filtros)
            var stats = await BuildPurchaseStatsAsync(filteredQuery);
            var lifetimeStats = await BuildPurchaseStatsAsync(
                _context.Receipt.AsNoTracking().Where(r => r.CustomerId == customerId));
            var totalPurchases = stats.TotalPurchases;

            // 4. Página de recibos para la tabla (paginación server-side, el total es TotalPurchases)
            var recentReceipts = await filteredQuery
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new
                {
                    r.Id,
                    r.CommandId,
                    ReceiptTypeName = r.ReceiptType != null ? r.ReceiptType.Name : "Comprobante",
                    r.CreatedAt,
                    TotalPrice = Math.Round(r.TotalPrice * 10) / 10,
                    Discount = r.Discount,
                    IsTakeaway = r.Command != null && r.Command.TableRestaurantId == null,
                    DeliveryAddress = r.Command != null ? r.Command.DeliveryAddress : null,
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
                    LifetimeStats = lifetimeStats,
                    Purchases = new List<CustomerPurchaseItemDto>(),
                    TotalCount = totalPurchases,
                    Page = page,
                    PageSize = pageSize
                };
            }

            var commandIds = recentReceipts.Select(r => r.CommandId).Distinct().ToList();

            // 5. Detalle de platos (guiado por ReceiptService.GetSalesDataPerDate)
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

            // 6. Extras de los platos (guiado por ReceiptService.GetSalesDataPerDate)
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
                IsTakeaway = r.IsTakeaway,
                DeliveryAddress = r.DeliveryAddress,
                PaymentMethods = r.PaymentMethods,
                Dishes = dishesLookup.TryGetValue(r.CommandId, out var dishesList) ? dishesList : new List<CustomerPurchaseDishItemDto>()
            }).ToList();

            return new CustomerPurchaseHistoryDto
            {
                CustomerId = customer.Id,
                CustomerFullName = customer.FullName ?? $"{customer.FirstName} {customer.LastName}".Trim(),
                Stats = stats,
                LifetimeStats = lifetimeStats,
                Purchases = purchases,
                TotalCount = totalPurchases,
                Page = page,
                PageSize = pageSize
            };
        }
    }
}