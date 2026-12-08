using Mapster;
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using proyecto_backend.Schemas;

namespace proyecto_backend.Services
{
    public class CustomerAddressService : ICustomerAddress
    {
        private readonly CommandContext _context;

        public CustomerAddressService(CommandContext context)
        {
            _context = context;
        }

        public async Task<CustomerAddressGet> CreateAsync(int customerId, CustomerAddressPrincipal dto)
        {
            // Si la nueva dirección es principal, desmarcar las demás existentes primero (transaccional)
            if (dto.IsPrimary)
            {
                var existingPrimaries = await _context.CustomerAddress
                    .Where(a => a.CustomerId == customerId && a.IsPrimary && a.IsActive)
                    .ToListAsync();
                foreach (var addr in existingPrimaries)
                {
                    addr.IsPrimary = false;
                    addr.UpdatedAt = DateTime.Now;
                }
            }

            var address = new CustomerAddress
            {
                CustomerId = customerId,
                Address = dto.Address,
                IsPrimary = dto.IsPrimary,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            await _context.CustomerAddress.AddAsync(address);
            await _context.SaveChangesAsync();
            return address.Adapt<CustomerAddressGet>();
        }

        public async Task<bool> SetPrimaryAsync(int customerId, int addressId)
        {
            var address = await _context.CustomerAddress
                .FirstOrDefaultAsync(a => a.Id == addressId && a.CustomerId == customerId && a.IsActive);
            if (address == null) return false;

            // Desmarcar todas las demás direcciones activas del cliente
            var otherAddresses = await _context.CustomerAddress
                .Where(a => a.CustomerId == customerId && a.IsActive && a.Id != addressId)
                .ToListAsync();
            foreach (var addr in otherAddresses)
            {
                addr.IsPrimary = false;
                addr.UpdatedAt = DateTime.Now;
            }
            address.IsPrimary = true;
            address.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<CustomerAddressGet>> GetByCustomerAsync(int customerId)
        {
            return await _context.CustomerAddress
                .Where(a => a.CustomerId == customerId && a.IsActive)
                .OrderByDescending(a => a.IsPrimary)
                .ThenBy(a => a.Id)
                .Select(a => a.Adapt<CustomerAddressGet>())
                .ToListAsync();
        }
    }
}