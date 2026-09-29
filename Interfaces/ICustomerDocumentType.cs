using proyecto_backend.Schemas;

namespace proyecto_backend.Interfaces
{
    public interface ICustomerDocumentType
    {
        public Task<List<CustomerDocumentTypeGet>> GetAll();
    }
}