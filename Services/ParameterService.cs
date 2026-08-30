using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using proyecto_backend.Schemas;

namespace proyecto_backend.Services
{
    public class ParameterService : IParameter
    {
        private readonly CommandContext _context;

        public ParameterService(CommandContext context)
        {
            _context = context;
        }

        public async Task<ParameterGet> GetByKeyAsync(string key, int establishmentId)
        {
            var parameter = await _context.Parameter
                .FirstOrDefaultAsync(p => p.IsActive
                                       && p.Key == key
                                       && p.EstablishmentId == establishmentId);

            if (parameter == null)
            {
                return null;
            }

            return new ParameterGet
            {
                Id = parameter.Id,
                EstablishmentId = parameter.EstablishmentId,
                Key = parameter.Key,
                Value = parameter.Value,
                IsActive = parameter.IsActive,
                CreatedAt = parameter.CreatedAt
            };
        }

        public async Task<List<ParameterGet>> GetAllActiveAsync(int establishmentId)
        {
            var parameters = await _context.Parameter
                .Where(p => p.IsActive && p.EstablishmentId == establishmentId)
                .OrderBy(p => p.Key)
                .ToListAsync();

            return parameters.Select(p => new ParameterGet
            {
                Id = p.Id,
                EstablishmentId = p.EstablishmentId,
                Key = p.Key,
                Value = p.Value,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt
            }).ToList();
        }

        public async Task<ParameterGet> UpsertAsync(ParameterCreate dto)
        {
            var existing = await _context.Parameter
                .FirstOrDefaultAsync(p => p.IsActive
                                       && p.Key == dto.Key
                                       && p.EstablishmentId == dto.EstablishmentId);

            if (existing != null)
            {
                existing.Value = dto.Value;
                _context.Entry(existing).State = EntityState.Modified;
            }
            else
            {
                existing = new Parameter
                {
                    EstablishmentId = dto.EstablishmentId,
                    Key = dto.Key,
                    Value = dto.Value,
                    IsActive = dto.IsActive,
                    CreatedAt = DateTime.Now
                };

                _context.Parameter.Add(existing);
            }

            await _context.SaveChangesAsync();

            return new ParameterGet
            {
                Id = existing.Id,
                EstablishmentId = existing.EstablishmentId,
                Key = existing.Key,
                Value = existing.Value,
                IsActive = existing.IsActive,
                CreatedAt = existing.CreatedAt
            };
        }

        public async Task<bool> DeactivateAsync(string key, int establishmentId)
        {
            // Soft delete: en lugar de eliminar la fila, se marca IsActive = false
            var existing = await _context.Parameter
                .FirstOrDefaultAsync(p => p.IsActive
                                       && p.Key == key
                                       && p.EstablishmentId == establishmentId);

            if (existing == null)
            {
                return false;
            }

            existing.IsActive = false;
            _context.Entry(existing).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return true;
        }
    }
}
