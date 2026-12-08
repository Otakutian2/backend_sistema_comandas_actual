using proyecto_backend.Models;
using proyecto_backend.Schemas;

namespace proyecto_backend.Interfaces
{
    public interface ICustomer
    {
        // Métodos existentes (mantener sin cambios)
        public Task<List<Customer>> GetAll();
        public Task<Customer> GetById(int id);
        public Task<Customer> GetFirstOrDefault();
        public Task<bool> CreateCustomer(Customer customer);
        public Task<Customer> FindCustomerByDni(string id);
        public Task<bool> IsDniUnique(string dni);

        // Nuevos métodos (WU-05)
        public Task<CustomerGet> CreateFromDtoAsync(CustomerCreate dto);
        public Task<CustomerDuplicateCheckResult> CheckDuplicatesAsync(CustomerDuplicateCheckRequest request);
        public Task<CustomerGet?> Update(int id, CustomerUpdate dto);
        public Task<bool> Delete(int id);
        public Task<int> GetFinalConsumerIdAsync();
        public Task<CustomerGet?> GetByIdWithDetails(int id);
        public Task<PagedResult<CustomerGet>> SearchAsync(CustomerSearchFilters filters, int page = 1, int pageSize = 20);
        public Task<CustomerPurchaseHistoryDto?> GetPurchaseHistoryAsync(int customerId, DateTime? startDate = null, DateTime? endDate = null, int? receiptTypeId = null, int page = 1, int pageSize = 10);
    }

    public class CustomerSearchFilters
    {
        public string? FullName { get; set; }
        public string? Document { get; set; }
        public string? Phone { get; set; }
        public int? DocumentTypeId { get; set; }
        public bool IncludeInactive { get; set; } = false;
    }
}