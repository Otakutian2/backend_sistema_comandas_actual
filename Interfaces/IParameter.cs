using proyecto_backend.Schemas;

namespace proyecto_backend.Interfaces
{
    public interface IParameter
    {
        // Retorna el parámetro activo por (establishmentId, key) o null si no existe / está inactivo
        public Task<ParameterGet> GetByKeyAsync(string key, int establishmentId);

        // Si existe un Parameter activo con el mismo (EstablishmentId, Key) actualiza su Value;
        // si no existe, crea uno nuevo. Devuelve el parámetro resultante.
        public Task<ParameterGet> UpsertAsync(ParameterCreate dto);

        // Soft delete: marca IsActive = false. Devuelve true si encontró y desactivó el registro.
        public Task<bool> DeactivateAsync(string key, int establishmentId);

        // Lista todos los parámetros activos para un establecimiento
        public Task<List<ParameterGet>> GetAllActiveAsync(int establishmentId);
    }
}
