using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using proyecto_backend.Interfaces;
using proyecto_backend.Models;
using proyecto_backend.Schemas;

namespace proyecto_backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomer _customerService;

        public CustomerController(ICustomer customerService)
        {
            _customerService = customerService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CustomerGet>>> GetCustomer()
        {
            return Ok((await _customerService.GetAll()).Adapt<List<CustomerGet>>());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CustomerGet>> GetCustomer(int id)
        {
            var customer = await _customerService.GetById(id);

            if (customer == null)
            {
                return NotFound("Cliente no encontrado");
            }

            var customerGet = customer.Adapt<CustomerGet>();

            return Ok(customerGet);
        }

        [HttpGet("first")]
        public async Task<ActionResult<CustomerGet>> GetFirstCustomer()
        {
            var customer = (await _customerService.GetFirstOrDefault()).Adapt<CustomerGet>();
            return Ok(customer);
        }

        [HttpGet("dni/{id}")]
        public async Task<ActionResult<CustomerGet>> GetCustomerFindByDni(string id)
        {
            var customer = (await _customerService.FindCustomerByDni(id)).Adapt<CustomerGet>();
            return Ok(customer);
        }

        [HttpPost]
        public async Task<ActionResult<CustomerGet>> CreateCustomer([FromBody] CustomerPrincipal customer)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var isNotDniUnique = !await _customerService.IsDniUnique(customer.Dni);

            if (isNotDniUnique)
            {
                return Conflict("El DNI ya está en uso");
            }

            var newCustomer = customer.Adapt<Customer>();
            await _customerService.CreateCustomer(newCustomer);

            var getCustomer = (await _customerService.GetById(newCustomer.Id)).Adapt<CustomerGet>();

            return CreatedAtAction(nameof(GetCustomer), new { id = getCustomer.Id }, getCustomer);
        }

        // GET /api/customer/search?fullName=&document=&phone=&documentTypeId=&page=1&pageSize=20
        [HttpGet("search")]
        public async Task<ActionResult<PagedResult<CustomerGet>>> Search(
            [FromQuery] string? fullName,
            [FromQuery] string? document,
            [FromQuery] string? phone,
            [FromQuery] int? documentTypeId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var filters = new CustomerSearchFilters
            {
                FullName = fullName,
                Document = document,
                Phone = phone,
                DocumentTypeId = documentTypeId,
                IncludeInactive = false
            };
            var result = await _customerService.SearchAsync(filters, page, pageSize);
            return Ok(result);
        }

        // GET /api/customer/final-consumer
        [HttpGet("final-consumer")]
        public async Task<ActionResult<CustomerGet>> GetFinalConsumer()
        {
            var id = await _customerService.GetFinalConsumerIdAsync();
            if (id == 0) return NotFound("No hay consumidor final configurado.");
            var customer = await _customerService.GetByIdWithDetails(id);
            if (customer == null) return NotFound("Consumidor final no encontrado.");
            return Ok(customer);
        }

        // GET /api/customer/{id}/details — devuelve con navegación completa
        [HttpGet("{id}/details")]
        public async Task<ActionResult<CustomerGet>> GetDetails(int id)
        {
            var customer = await _customerService.GetByIdWithDetails(id);
            if (customer == null) return NotFound("Cliente no encontrado");
            return Ok(customer);
        }

        // PUT /api/customer/{id} — actualizar (sólo Administrador)
        [HttpPut("{id}")]
        [Authorize(Roles = "Administrador")]
        public async Task<ActionResult<CustomerGet>> Update(int id, [FromBody] CustomerUpdate dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var updated = await _customerService.Update(id, dto);
                if (updated == null) return NotFound("Cliente no encontrado");
                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE /api/customer/{id} — soft delete (sólo Administrador). 409 si IsFinalConsumer.
        [HttpDelete("{id}")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deleted = await _customerService.Delete(id);
                if (!deleted) return NotFound("Cliente no encontrado");
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                // El consumidor final no se puede eliminar.
                return Conflict(new { message = ex.Message });
            }
        }

        // POST /api/customer/from-dto — creación tipada (alternativa al POST legacy)
        [HttpPost("from-dto")]
        public async Task<ActionResult<CustomerGet>> CreateFromDto([FromBody] CustomerCreate dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var created = await _customerService.CreateFromDtoAsync(dto);
                return CreatedAtAction(nameof(GetDetails), new { id = created.Id }, created);
            }
            catch (DuplicateCustomerException ex)
            {
                // Errores por campo (camelCase) para mostrarlos junto a cada input.
                bool isDuplicate = ex.ExistingCustomerId != null;
                var body = new { message = ex.Message, errors = ex.Errors, existingCustomerId = ex.ExistingCustomerId };
                return isDuplicate ? Conflict(body) : BadRequest(body);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST /api/customer/check-duplicates — coincidencias antes de crear (nombre avisa; documento, teléfono y email bloquean).
        [HttpPost("check-duplicates")]
        public async Task<ActionResult<CustomerDuplicateCheckResult>> CheckDuplicates([FromBody] CustomerDuplicateCheckRequest request)
        {
            return Ok(await _customerService.CheckDuplicatesAsync(request));
        }

        // GET /api/customer/{id}/purchase-history?startDate=&endDate=&receiptTypeId=&page=&pageSize=
        [HttpGet("{id}/purchase-history")]
        public async Task<ActionResult<CustomerPurchaseHistoryDto>> GetPurchaseHistory(
            int id,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int? receiptTypeId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var history = await _customerService.GetPurchaseHistoryAsync(id, startDate, endDate, receiptTypeId, page, pageSize);
            if (history == null)
            {
                return NotFound("Cliente no encontrado");
            }
            return Ok(history);
        }
    }
}
