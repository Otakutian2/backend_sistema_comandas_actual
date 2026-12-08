using Mapster;
using Microsoft.EntityFrameworkCore;
using proyecto_backend.Data;
using proyecto_backend.Enums;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using proyecto_backend.Schemas;
using proyecto_backend.Utils;
using System.Linq.Expressions;

namespace proyecto_backend.Services
{
    public class CommandService : ICommand
    {
        private readonly CommandContext _context;

        public CommandService(CommandContext context)
        {
            _context = context;
        }

        public async Task<List<Command>> GetAll()
        {
            List<Command> command = await _context.Command
                .Include(c => c.TableRestaurant)
                .Include(c => c.Employee.User)
                .Include(c => c.Employee.Role)
                .Include(c => c.CommandState)
                .Include(c => c.Customer).ThenInclude(cu => cu.DocumentType)
                .Include(c => c.CommandDetailsCollection).ThenInclude(d => d.Dish).ThenInclude(ca => ca.Category)
                .Include(c => c.CommandDetailsCollection).ThenInclude(d => d.Extras).ThenInclude(e => e.ExtraDish)
                .ToListAsync();

            return command;
        }

        public async Task<Command> GetById(int id)
        {
            var command = await _context.Command
                .Include(c => c.TableRestaurant)
                .Include(c => c.Employee.User)
                .Include(c => c.Employee.Role)
                .Include(c => c.CommandState)
                .Include(c => c.Customer).ThenInclude(cu => cu.DocumentType)
                .Include(c => c.CommandDetailsCollection).ThenInclude(d => d.Dish).ThenInclude(ca => ca.Category)
                .Include(c => c.CommandDetailsCollection).ThenInclude(d => d.Extras).ThenInclude(e => e.ExtraDish)
                .FirstOrDefaultAsync(c => c.Id == id);

            return command;
        }

        //public async Task<Command> CreateCommand(Command command)
        //{


        //    //using var transaction = _context.Database.BeginTransaction();
        //    //bool result = false;

        //    //try
        //    //{
        //    //    command.CommandStateId = (int)CommandStateEnum.Prepared;

        //    //    decimal totalOrderPrice = 0;

        //    //    var dishIds = command.CommandDetailsCollection.Select(c => c.DishId).ToList();
        //    //    var dishPrices = await _context.Dish.Where(d => dishIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Price);

        //    //    foreach (var c in command.CommandDetailsCollection)
        //    //    {
        //    //        c.DishPrice = dishPrices[c.DishId];
        //    //        c.OrderPrice = c.DishPrice * c.DishQuantity;
        //    //        totalOrderPrice += c.OrderPrice;
        //    //    }

        //    //    command.TotalOrderPrice = totalOrderPrice;

        //    //    _context.Command.Add(command);
        //    //    await _context.SaveChangesAsync();

        //    //    transaction.Commit();

        //    //    result = true;
        //    //}
        //    //catch (Exception ex)
        //    //{
        //    //    Console.WriteLine(ex);
        //    //    transaction.Rollback();
        //    //}

        //    //return result;
        //}


        public async Task<Command> CreateCommand(Command command, int? tableId, int? seatCount)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                if (tableId.HasValue)
                {
                    var table = await _context.TableRestaurant
                        .FirstOrDefaultAsync(t => t.Id == tableId.Value);

                    if (table == null)
                        throw new KeyNotFoundException("Mesa no encontrada");

                    if (table.State == TableStateEnum.Occupied.GetEnumMemberValue())
                        throw new InvalidOperationException("La mesa ya está ocupada.");

                    if (table.SeatCount < seatCount)
                        throw new InvalidOperationException("La cantidad de asientos excede el límite de la mesa.");

                    table.State = TableStateEnum.Occupied.GetEnumMemberValue();
                    _context.TableRestaurant.Update(table);
                }

                await EnsureCustomerExists(command.CustomerId);
                if (command.CustomerId != null)
                    command.CustomerAnonymous = null;

                var requestedAddressId = command.CustomerAddressId;
                command.CustomerAddressId = null;
                await ApplyDeliveryAddress(command, tableId, command.CustomerId, requestedAddressId, command.DeliveryAddress);

                command.CommandStateId = (int)CommandStateEnum.Prepared;
                command.TableRestaurantId = tableId; 
                command.SeatCount = seatCount;

                var dishIds = command.CommandDetailsCollection.Select(c => c.DishId).ToList();

                var extraDishIds = command.CommandDetailsCollection
                    .Where(c => c.Extras != null)
                    .SelectMany(c => c.Extras)
                    .Select(e => e.ExtraDishId)
                    .ToList();

                var allProductIds = dishIds.Union(extraDishIds).Distinct().ToList();

                var priceDictionary = await _context.Dish
                    .Where(d => allProductIds.Contains(d.Id))
                    .AsNoTracking() 
                    .ToDictionaryAsync(d => d.Id, d => d.Price);

                decimal grandTotal = 0;

                foreach (var detail in command.CommandDetailsCollection)
                {
                    if (!priceDictionary.TryGetValue(detail.DishId, out decimal dishPrice))
                        throw new Exception($"El plato con ID {detail.DishId} no existe o no tiene precio.");

                    detail.DishPrice = dishPrice;

                    decimal detailSubtotal = Math.Round(detail.DishPrice * detail.DishQuantity, 2);

                    if (detail.Extras != null && detail.Extras.Any())
                    {
                        foreach (var extra in detail.Extras)
                        {
                            if (priceDictionary.TryGetValue(extra.ExtraDishId, out decimal extraPrice))
                            {
                                detailSubtotal = Math.Round(detailSubtotal + (extraPrice * extra.Quantity), 2);
                                extra.ExtraDish = null;
                            }
                        }
                    }

                    detail.OrderPrice = Math.Round(detailSubtotal, 2);

                    grandTotal += detailSubtotal;
                }

                if (command.Discount > 0)
                {
                    var discountAmount = GlobalUtils.CalculateDiscountedPrice(Math.Round(grandTotal, 2), command.Discount, command.DiscountType);
                    grandTotal = Math.Round(discountAmount, 2);
                }
                else
                {
                    grandTotal = Math.Round(grandTotal, 2);
                }

                command.TotalOrderPrice = Math.Round(grandTotal * 10) / 10;
                command.CreatedAt = GlobalUtils.GetPeruTime();
                // 6. Guardar
                _context.Command.Add(command);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return command;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw; // Re-lanzamos la excepción para que el Controller la maneje o el Middleware de errores
            }
        }

        // Resuelve la dirección de entrega de un pedido para llevar:
        // - con mesa: no lleva dirección;
        // - con dirección registrada: debe ser del cliente y estar activa; se guarda una copia del texto;
        // - cliente anónimo: texto libre opcional; cliente registrado sin dirección = recojo en local.
        private async Task ApplyDeliveryAddress(
            Command target,
            int? tableId,
            int? customerId,
            int? customerAddressId,
            string deliveryAddressText)
        {
            if (tableId != null)
            {
                target.CustomerAddressId = null;
                target.DeliveryAddress = null;
                return;
            }

            if (customerAddressId != null)
            {
                if (customerId == null)
                    throw new InvalidOperationException("La dirección de entrega requiere un cliente registrado.");

                var address = await _context.CustomerAddress
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Id == customerAddressId.Value
                                              && a.CustomerId == customerId.Value);

                // Misma dirección ya guardada en la comanda: se conserva la copia original aunque
                // el cliente la haya editado o dado de baja después (no bloquea editar la comanda).
                bool unchanged = address != null
                                 && target.CustomerAddressId == address.Id
                                 && !string.IsNullOrWhiteSpace(target.DeliveryAddress);

                if (address == null || (!address.IsActive && !unchanged))
                    throw new InvalidOperationException("La dirección seleccionada no pertenece al cliente o no está activa.");
                target.CustomerAddressId = address.Id;
                if (!unchanged)
                    target.DeliveryAddress = address.Address;
                return;
            }

            target.CustomerAddressId = null;
            var freeText = deliveryAddressText?.Trim();
            target.DeliveryAddress = customerId == null && !string.IsNullOrEmpty(freeText) ? freeText : null;
        }

        private async Task EnsureCustomerExists(int? customerId)
        {
            if (customerId == null) return;

            bool exists = await _context.Customer.AnyAsync(c => c.Id == customerId.Value);
            if (!exists)
                throw new InvalidOperationException("El cliente seleccionado no existe.");
        }

        public async Task<Command> UpdateCommand(int id, CommandUpdate commandDto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var existingCommand = await _context.Command
                    .Include(c => c.CommandDetailsCollection)
                        .ThenInclude(cd => cd.Extras)
                    .Include(c => c.TableRestaurant) 
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (existingCommand == null)
                    throw new KeyNotFoundException("Comanda no encontrada");

                if (existingCommand.CommandStateId == (int)CommandStateEnum.Paid)
                    throw new InvalidOperationException("No se puede actualizar una comanda que ya ha sido pagada.");

                if (existingCommand.TableRestaurant != null && commandDto.SeatCount.HasValue)
                {
                    if (existingCommand.TableRestaurant.SeatCount < commandDto.SeatCount.Value)
                        throw new InvalidOperationException("La cantidad de asientos excede la capacidad de la mesa.");
                }
                 
                if (existingCommand.CommandDetailsCollection.Any())
                {
                    _context.CommandDetailsExtras.RemoveRange(
                        existingCommand.CommandDetailsCollection.SelectMany(cd => cd.Extras));

                    _context.CommandDetails.RemoveRange(existingCommand.CommandDetailsCollection);
                }

                var dishIds = commandDto.CommandDetailsCollection.Select(c => c.DishId);
                var extraIds = commandDto.CommandDetailsCollection
                    .Where(c => c.Extras != null)
                    .SelectMany(c => c.Extras.Select(e => e.ExtraDishId));

                var allProductIds = dishIds.Union(extraIds).Distinct().ToList();

                var prices = await _context.Dish
                    .Where(d => allProductIds.Contains(d.Id))
                    .AsNoTracking() 
                    .ToDictionaryAsync(d => d.Id, d => d.Price);

                decimal grandTotal = 0;

                foreach (var itemDto in commandDto.CommandDetailsCollection)
                {
                    if (!prices.TryGetValue(itemDto.DishId, out decimal dishPrice))
                        throw new KeyNotFoundException($"El plato {itemDto.DishId} no existe.");

                    Guid uniqueId;

                    if (!Guid.TryParse(itemDto.UniqueId, out uniqueId))
                    {
                        uniqueId = Guid.NewGuid();
                    }

                    // Crear nuevo detalle
                    var newDetail = new CommandDetails
                    {
                        DishId = itemDto.DishId,
                        DishQuantity = itemDto.DishQuantity,
                        DishPrice = dishPrice, 
                        UniqueId = uniqueId,
                        Extras = new List<CommandDetailsExtras>(),
                        Observation = itemDto.Observation,
                    };

                    decimal detailSubtotal = Math.Round(dishPrice * itemDto.DishQuantity, 2);

                    if (itemDto.Extras != null)
                    {
                        foreach (var extraDto in itemDto.Extras)
                        {
                            if (prices.TryGetValue(extraDto.ExtraDishId, out decimal extraPrice))
                            {
                                var newExtra = new CommandDetailsExtras
                                {
                                    ExtraDishId = extraDto.ExtraDishId,
                                    Quantity = extraDto.Quantity,
                                };
                                newDetail.Extras.Add(newExtra);

                                detailSubtotal = Math.Round(detailSubtotal + (extraPrice * extraDto.Quantity), 2);
                            }
                        }
                    }

                    newDetail.OrderPrice = Math.Round(detailSubtotal, 2);

                    grandTotal += detailSubtotal;

                    existingCommand.CommandDetailsCollection.Add(newDetail);
                }
                decimal newTotal = 0;
                if (commandDto.Discount > 0)
                {
                    var discountVal = GlobalUtils.CalculateDiscountedPrice(Math.Round(grandTotal, 2), commandDto.Discount, commandDto.DiscountType);
                    newTotal = Math.Round(discountVal, 2);
                }
                else
                {
                    newTotal = Math.Round(grandTotal, 2);
                }

                    existingCommand.Discount = commandDto.Discount;
                existingCommand.DiscountType = commandDto.DiscountType;
                existingCommand.TotalOrderPrice = Math.Round(newTotal * 10) / 10;
                // Cliente registrado XOR anónimo: un customerId borra el nombre libre;
                // customerId null (modo anónimo) desvincula al cliente registrado.
                await EnsureCustomerExists(commandDto.CustomerId);
                existingCommand.CustomerId = commandDto.CustomerId;
                existingCommand.CustomerAnonymous = commandDto.CustomerId != null
                    ? null
                    : commandDto.CustomerAnonymous;
                await ApplyDeliveryAddress(
                    existingCommand,
                    existingCommand.TableRestaurantId,
                    commandDto.CustomerId,
                    commandDto.CustomerAddressId,
                    commandDto.DeliveryAddress);

                if (existingCommand.TableRestaurantId == null)
                    existingCommand.SeatCount = null;
                else if (commandDto.SeatCount.HasValue)
                    existingCommand.SeatCount = commandDto.SeatCount;


                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return existingCommand;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }

            //using var transaction = _context.Database.BeginTransaction();
            //bool result = false;

            //try
            //{
            //    decimal totalOrderPrice = 0;

            //    var dishIds = command.CommandDetailsCollection.Select(c => c.DishId).ToList();
            //    var dishPrices = await _context.Dish.Where(d => dishIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Price);

            //    foreach (var c in command.CommandDetailsCollection)
            //    {
            //        c.DishPrice = dishPrices[c.DishId];
            //        c.OrderPrice = c.DishPrice * c.DishQuantity;
            //        totalOrderPrice += c.OrderPrice;
            //    }

            //    command.TotalOrderPrice = totalOrderPrice;

            //    _context.Entry(command).State = EntityState.Modified;
            //    await _context.SaveChangesAsync();

            //    transaction.Commit();

            //    result = true;
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine(ex);
            //    transaction.Rollback();
            //}

            //return result;
        }

        public async Task<bool> DeleteCommand(Command command)
        {
            bool result = false;

            try
            {
                _context.Command.Remove(command);
                await _context.SaveChangesAsync();

                result = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }

            return result;
        }

        public async Task<bool> PrepareCommand(Command command)
        {
            bool result = false;

            try
            {
                command.CommandStateId = (int)CommandStateEnum.Prepared;
                _context.Entry(command).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                result = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }

            return result;
        }

        public async Task<bool> PayCommand(Command command)
        {
            bool result = false;

            try
            {
                command.CommandStateId = (int)CommandStateEnum.Paid;
                _context.Entry(command).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                result = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }

            return result;
        }
        public async Task<int> Count(Expression<Func<Command, bool>> predicate = null)
        {
            return await (predicate != null ? _context.Command.CountAsync(predicate) : _context.Command.CountAsync());
        }

        public async Task<int> CommandDetailsCount(Expression<Func<CommandDetails, bool>> predicate = null)
        {
            return await (predicate != null ? _context.CommandDetails.CountAsync(predicate) : _context.CommandDetails.CountAsync());
        }

        public async Task<List<TableRestaurantWithCommand>> GetCommandCollectionWithoutTable(string role)
        {
            List<TableRestaurantWithCommand> collection = new();
            var commands = await _context.Command.Where(c => c.TableRestaurantId == null && c.CommandStateId != (int)CommandStateEnum.Paid)
                .Include(c => c.Employee.User)
                .Include(c => c.Employee.Role)
                .Include(c => c.CommandState)
                .Include(c => c.CommandDetailsCollection).ToListAsync();
            string[] roles = { "Cajero", "Cocinero" };

            foreach (var command in commands)
            {
                TableRestaurantWithCommand tableWithCommand = new();
                tableWithCommand.Table = null;

                if (command != null)
                {
                    if (role == "Cajero" && command.CommandStateId != (int)CommandStateEnum.Prepared)
                    {
                        continue;
                    }

                    tableWithCommand.Command = command.Adapt<CommandForTable>();
                    tableWithCommand.Command.QuantityOfDish = command.CommandDetailsCollection.Sum(cd => cd.DishQuantity);
                }
                else
                {
                    if (roles.Contains(role))
                    {
                        continue;
                    }
                }

                collection.Add(tableWithCommand);
            }

            return collection;
        }
    }
}
