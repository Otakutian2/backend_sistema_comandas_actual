using proyecto_backend.Schemas;
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Dto;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using System.Linq.Expressions;

namespace proyecto_backend.Services
{
    public class ReceiptService : IReceipt
    {
        private readonly CommandContext _context;

        public ReceiptService(CommandContext context)
        {
            _context = context;
        }

        // Listado paginado y filtrado por fecha: solo las columnas de la tabla, ordenado en SQL, sin tracking.
        public async Task<PagedResult<ReceiptListItem>> GetPagedAsync(DateTime? from, DateTime? to, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Receipt.AsNoTracking();
            if (from.HasValue)
                query = query.Where(r => r.CreatedAt >= from.Value.Date);
            if (to.HasValue)
            {
                var endOfDay = to.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(r => r.CreatedAt <= endOfDay);
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new ReceiptListItem
                {
                    Id = r.Id,
                    CommandId = r.CommandId,
                    CreatedAt = r.CreatedAt,
                    TotalPrice = r.TotalPrice,
                    CustomerFullName = r.Customer == null
                        ? string.Empty
                        : (r.Customer.FullName != null && r.Customer.FullName != ""
                            ? r.Customer.FullName
                            : r.Customer.FirstName + " " + r.Customer.LastName),
                    WaiterFullName = r.Command != null && r.Command.Employee != null
                        ? r.Command.Employee.FirstName + " " + r.Command.Employee.LastName
                        : string.Empty,
                    ReceiptTypeName = r.ReceiptType != null ? r.ReceiptType.Name : string.Empty,
                    CashId = r.CashId
                })
                .ToListAsync();

            return new PagedResult<ReceiptListItem> { Items = items, Total = total, Page = page, PageSize = pageSize };
        }

        public async Task<List<Receipt>> GetAll()
        {
            return await _context.Receipt
                .Include(x => x.Employee.User)
                .Include(x => x.Employee.Role)
                .Include(x => x.Cash)
                .ThenInclude(x => x.Establishment)
                .Include(x => x.Customer)
                .Include(x => x.ReceiptType)
                .Include(x => x.ReceiptDetailsCollection)
                .ThenInclude(x => x.PaymentMethod)
                .Include(x => x.Command)
                .Include(x => x.Command.TableRestaurant)
                .Include(x => x.Command.Employee)
                .Include(x => x.Command.Employee.User)
                .Include(x => x.Command.Employee.Role)
                .Include(x => x.Command.CommandState)
                .Include(x => x.Command.CommandDetailsCollection)
                .ThenInclude(x => x.Dish)
                .Include(x => x.Command.CommandDetailsCollection)
                .ThenInclude(x => x.Dish.Category)
                .Include(x => x.Command.CommandDetailsCollection)
                .ThenInclude(x => x.Extras)
                .ThenInclude(x => x.ExtraDish)
                .ToListAsync();
        }

        public async Task<Receipt> GetById(int id)
        {
            return await _context.Receipt
                .Include(x => x.Employee.User)
                .Include(x => x.Employee.Role)
                .Include(x => x.Cash)
                .ThenInclude(x => x.Establishment)
                .Include(x => x.Customer)
                .Include(x => x.ReceiptType)
                .Include(x => x.ReceiptDetailsCollection)
                .ThenInclude(x => x.PaymentMethod)
                .Include(x => x.Command)
                .Include(x => x.Command.TableRestaurant)
                .Include(x => x.Command.Employee)
                .Include(x => x.Command.Employee.User)
                .Include(x => x.Command.Employee.Role)
                .Include(x => x.Command.CommandState)
                .Include(x => x.Command.CommandDetailsCollection)
                .ThenInclude(x => x.Dish)
                .Include(x => x.Command.CommandDetailsCollection)
                .ThenInclude(x => x.Dish.Category)
                .Include(x => x.Command.CommandDetailsCollection)
                .ThenInclude(x => x.Extras)
                .ThenInclude(x => x.ExtraDish)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<bool> CreateReceipt(Receipt receipt)
        {
            using var transaction = _context.Database.BeginTransaction();
            bool result = false;

            try
            {
                _context.Receipt.Add(receipt);
                await _context.SaveChangesAsync();

                transaction.Commit();

                result = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                transaction.Rollback();
            }

            return result;
        }

        public async Task<int> Count(Expression<Func<Receipt, bool>> predicate = null)
        {
            return await (predicate != null ? _context.Receipt.CountAsync(predicate) : _context.Receipt.CountAsync());
        }

        public async Task<int> ReceiptDetailsCount(Expression<Func<ReceiptDetails, bool>> predicate = null)
        {
            return await (predicate != null ? _context.ReceiptDetails.CountAsync(predicate) : _context.ReceiptDetails.CountAsync());
        }

        public async Task<List<SalesDataPerDate>> GetSalesDataPerDate()
        {
            var receiptsAndDishes = await (from r in _context.Receipt
                                           join c in _context.Command on r.CommandId equals c.Id
                                           select new
                                           {
                                               Date = r.CreatedAt.Date,
                                               r.Id,
                                               r.TotalPrice,
                                               Discount = c.Discount,
                                               DiscountType = c.DiscountType,
                                               OriginalOrderPrice = c.CommandDetailsCollection.Sum(x => x.OrderPrice)
                                           }).ToListAsync();

var paymentMethods = await (from r in _context.Receipt
                                         join rd in _context.ReceiptDetails on r.Id equals rd.ReceiptId
                                         join pm in _context.PaymentMethod on rd.PaymentMethodId equals pm.Id
                                         select new
                                         {
                                             Date = r.CreatedAt.Date,
                                             ReceiptId = r.Id,
                                             PaymentMethodId = pm.Id,
                                             PaymentMethodName = pm.Name,
                                             Amount = Math.Round(rd.Amount * 10) / 10
                                         }).ToListAsync();

var dishesInfo = await (from r in _context.Receipt
                                    join c in _context.Command on r.CommandId equals c.Id
                                    join cd in _context.CommandDetails on c.Id equals cd.CommandId
                                    join d in _context.Dish on cd.DishId equals d.Id 
                                    where d.Active == true
                                    select new
                                    {
                                        Date = r.CreatedAt.Date,
                                        ReceiptId = r.Id,
                                        DishId = d.Id,
                                        DishName = d.Name,
                                        DishCategoryId = d.CategoryId,
                                        cd.DishQuantity,
                                        cd.DishPrice,
                                        DishOrderPrice = Math.Round(cd.DishPrice * cd.DishQuantity, 2),
                                        c.TotalOrderPrice,
                                        OriginalOrderPrice = c.CommandDetailsCollection.Sum(x => x.OrderPrice)
                                    }).ToListAsync();

            var extrasInfo = await (from r in _context.Receipt
                                    join c in _context.Command on r.CommandId equals c.Id
                                    join cd in _context.CommandDetails on c.Id equals cd.CommandId
                                    join e in _context.CommandDetailsExtras on cd.Id equals e.CommandDetailsId
                                    join d in _context.Dish on e.ExtraDishId equals d.Id
                                    where d.Active == true
                                    select new 
                                    {
                                        Date = r.CreatedAt.Date,
                                        ReceiptId = r.Id,
                                        ExtraId = d.Id,
                                        ExtraCategoryId = d.CategoryId,
                                        ExtraName = d.Name,
                                        ExtraQuantity = e.Quantity,
                                        ExtraPrice = d.Price,
                                        ExtraOrderPrice = Math.Round(d.Price * e.Quantity, 2),
                                        c.TotalOrderPrice,
                                        OriginalOrderPrice = c.CommandDetailsCollection.Sum(x => x.OrderPrice)
                                    }).ToListAsync();

            var dailySalesAnalytics = receiptsAndDishes
                .GroupBy(x => x.Date)
                .Select(dailyGroup =>
                {
                    var dayPayments = paymentMethods
                        .Where(p => p.Date == dailyGroup.Key)
                        .ToList();

                    var dayPaymentsAgg = dayPayments
                        .GroupBy(p => p.PaymentMethodId)
                        .Select(pg => 
                        {
                            var paymentMethodId = pg.Key;

                            return new AccumulatedPaymentsByDay
                            {
                                PaymentMethodId = paymentMethodId,
                                PaymentMethodName = pg.First(x => x.PaymentMethodId == paymentMethodId)?.PaymentMethodName,
                                TotalAmount = Math.Round(pg.Sum(p => p.Amount) * 10) / 10
                            };
                        })
                        .ToList();

                    var dayDishes = dishesInfo
                        .Where(d => d.Date == dailyGroup.Key)
                        .ToList();

                    var bestSellingDish = dayDishes
                        .GroupBy(d => d.DishName)
                        .OrderByDescending(g => g.Sum(x => x.DishQuantity))
                        .Select(g => g.Key)
                        .FirstOrDefault();

                    var soldDishesGroup = dayDishes
                        .GroupBy(d => d.DishId)
                        .Select(dg =>
                        {
                            var firstDish = dg.First();
                            var dishId = firstDish.DishId;
                            var dishName = firstDish.DishName;
                            var dishPrice = firstDish.DishPrice;
                            var dishCategoryId = firstDish.DishCategoryId;
                            int totalQty = dg.Sum(x => x.DishQuantity);
                            decimal totalAmt = Math.Round(dg.Sum(x => x.DishOrderPrice) * 10) / 10;

                            var paymentBreakdown = new Dictionary<int, DishPaymentMethodTotal>();
                            foreach (var dishOrder in dg)
                            {
                                var receiptPayments = dayPayments.Where(p => p.ReceiptId == dishOrder.ReceiptId).ToList();
                                foreach (var rp in receiptPayments)
                                {
                                    decimal proportion = dishOrder.OriginalOrderPrice > 0 ? Math.Round(dishOrder.DishOrderPrice / dishOrder.OriginalOrderPrice, 4) : 0;
                                    decimal amountForDish = Math.Round(rp.Amount * proportion * 10) / 10;

                                    if (!paymentBreakdown.ContainsKey(rp.PaymentMethodId))
                                    {
                                        paymentBreakdown[rp.PaymentMethodId] = new DishPaymentMethodTotal
                                        {
                                            PaymentMethodId = rp.PaymentMethodId,
                                            PaymentMethodName = rp.PaymentMethodName,
                                            Amount = 0
                                        };
                                    }
                                    paymentBreakdown[rp.PaymentMethodId].Amount = Math.Round((paymentBreakdown[rp.PaymentMethodId].Amount + amountForDish) * 10) / 10;
                                }
                            }

                            return new DishSoldData
                            {
                                DishId = dishId,
                                DishName = dishName,
                                Quantity = totalQty,
                                UnitPrice = Math.Round(dishPrice * 10) / 10,
                                TotalAmount = totalAmt,
                                DishCategoryId = dishCategoryId,
                                PaymentMethodTotals = paymentBreakdown.Values.Select(v => new DishPaymentMethodTotal
                                {
                                    PaymentMethodId = v.PaymentMethodId,
                                    PaymentMethodName = v.PaymentMethodName,
                                    Amount = Math.Round(v.Amount * 10) / 10
                                }).ToList()
                            };
                        }).ToList();

                    var soldExtrasGroup = extrasInfo
                        .Where(e => e.Date == dailyGroup.Key)
                        .GroupBy(e => e.ExtraId)
                        .Select(eg =>
                        {
                            var firstExtra = eg.First();
                            int totalQty = eg.Sum(x => x.ExtraQuantity);
                            decimal totalAmt = Math.Round(eg.Sum(x => x.ExtraOrderPrice) * 10) / 10;

                            var paymentBreakdown = new Dictionary<int, DishPaymentMethodTotal>();
                            foreach (var extraOrder in eg)
                            {
                                var receiptPayments = dayPayments.Where(p => p.ReceiptId == extraOrder.ReceiptId).ToList();
                                foreach (var rp in receiptPayments)
                                {
                                    decimal proportion = extraOrder.OriginalOrderPrice > 0 ? Math.Round(extraOrder.ExtraOrderPrice / extraOrder.OriginalOrderPrice, 4) : 0;
                                    decimal amountForExtra = Math.Round(rp.Amount * proportion * 10) / 10;

                                    if (!paymentBreakdown.ContainsKey(rp.PaymentMethodId))
                                    {
                                        paymentBreakdown[rp.PaymentMethodId] = new DishPaymentMethodTotal
                                        {
                                            PaymentMethodId = rp.PaymentMethodId,
                                            PaymentMethodName = rp.PaymentMethodName,
                                            Amount = 0
                                        };
                                    }
                                    paymentBreakdown[rp.PaymentMethodId].Amount = Math.Round((paymentBreakdown[rp.PaymentMethodId].Amount + amountForExtra) * 10) / 10;
                                }
                            }

                            return new ExtraSoldData
                            {
                                ExtraId = firstExtra.ExtraId,
                                ExtraCategoryId = firstExtra.ExtraCategoryId,
                                ExtraName = firstExtra.ExtraName,
                                Quantity = totalQty,
                                UnitPrice = Math.Round(firstExtra.ExtraPrice * 10) / 10,
                                TotalAmount = totalAmt,
                                PaymentMethodTotals = paymentBreakdown.Values.Select(v => new DishPaymentMethodTotal
                                {
                                    PaymentMethodId = v.PaymentMethodId,
                                    PaymentMethodName = v.PaymentMethodName,
                                    Amount = Math.Round(v.Amount * 10) / 10
                                }).ToList()
                            };
                        }).ToList();

                    int quantityOfDishSales = dayDishes.Sum(d => d.DishQuantity);

                    var totalExtrasAmount = Math.Round(soldExtrasGroup.Sum(x => x.TotalAmount) * 10) / 10;
                    var totalExtrasQuantity = soldExtrasGroup.Sum(x => x.Quantity);

                    var accumulatedDishes = Math.Round(soldDishesGroup.Sum(x => x.TotalAmount) * 10) / 10;
                    var accumulatedExtras = totalExtrasAmount;
                    var dailyDiscount = Math.Round(dailyGroup.Sum(r =>
                    {
                        if (r.DiscountType == "percentage")
                        {
                            return Math.Round(r.OriginalOrderPrice * (r.Discount / 100), 2);
                        }
                        else
                        {
                            return r.Discount;
                        }
                    }) * 10) / 10;
                    
                    var totalAccumulated = Math.Round((accumulatedDishes + accumulatedExtras - dailyDiscount) * 10) / 10;

                    return new SalesDataPerDate
                    {
                        CreatedAt = dailyGroup.Key,
                        AccumulatedSales = totalAccumulated,
                        TotalDiscount = dailyDiscount,
                        NumberOfGeneratedReceipts = dailyGroup.Select(x => x.Id).Distinct().Count(),
                        QuantityOfDishSales = quantityOfDishSales,
                        BestSellingDish = bestSellingDish,
                        QuantityOfExtrasSold = totalExtrasQuantity,
                        accumulatedPaymentsByDays = dayPaymentsAgg,
                        SoldDishes = soldDishesGroup.OrderByDescending(x => x.Quantity).ToList(),
                        SoldExtras = soldExtrasGroup.OrderByDescending(x => x.Quantity).ToList()
                    };
                })
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            return dailySalesAnalytics;
        }
    }
}
