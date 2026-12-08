using Mapster;
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Interfaces;
using proyecto_backend.Schemas;

namespace proyecto_backend.Services
{
    public class CustomerDocumentTypeService : ICustomerDocumentType
    {
        private readonly CommandContext _context;

        public CustomerDocumentTypeService(CommandContext context)
        {
            _context = context;
        }

        public async Task<List<CustomerDocumentTypeGet>> GetAll()
        {
            return await _context.CustomerDocumentType
                .Where(t => t.IsActive)
                .OrderBy(t => t.Id)
                .Select(t => t.Adapt<CustomerDocumentTypeGet>())
                .ToListAsync();
        }
    }
}