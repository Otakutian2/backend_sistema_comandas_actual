using proyecto_backend.Schemas;
using proyecto_backend.Dto;
using proyecto_backend.Models;
using System.Linq.Expressions;

namespace proyecto_backend.Interfaces
{
    public interface IReceipt
    {
        public Task<List<Receipt>> GetAll();
        public Task<PagedResult<ReceiptListItem>> GetPagedAsync(DateTime? from, DateTime? to, int page, int pageSize);
        public Task<Receipt> GetById(int id);
        public Task<bool> CreateReceipt(Receipt receipt);
        public Task<List<SalesDataPerDate>> GetSalesDataPerDate();
        public Task<int> Count(Expression<Func<Receipt, bool>> predicate = null);
        public Task<int> ReceiptDetailsCount(Expression<Func<ReceiptDetails, bool>> predicate = null);
    }
}
