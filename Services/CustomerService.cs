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
    }
}