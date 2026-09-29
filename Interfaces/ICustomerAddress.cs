using proyecto_backend.Schemas;

namespace proyecto_backend.Interfaces
{
    public interface ICustomerAddress
    {
        public Task<CustomerAddressGet> CreateAsync(int customerId, CustomerAddressPrincipal dto);
        public Task<bool> SetPrimaryAsync(int customerId, int addressId);
        public Task<List<CustomerAddressGet>> GetByCustomerAsync(int customerId);
    }
}