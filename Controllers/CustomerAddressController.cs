using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using proyecto_backend.Interfaces;
using proyecto_backend.Schemas;

namespace proyecto_backend.Controllers
{
    [ApiController]
    [Route("api/customer/{customerId}/addresses")]
    [Authorize]
    public class CustomerAddressController : ControllerBase
    {
        private readonly ICustomerAddress _addressService;

        public CustomerAddressController(ICustomerAddress addressService)
        {
            _addressService = addressService;
        }

        // GET /api/customer/{customerId}/addresses
        [HttpGet]
        public async Task<ActionResult<List<CustomerAddressGet>>> GetByCustomer(int customerId)
        {
            var addresses = await _addressService.GetByCustomerAsync(customerId);
            return Ok(addresses);
        }

        // POST /api/customer/{customerId}/addresses
        // Abierto a cualquier usuario autenticado: quien toma un pedido para llevar
        // puede registrar una dirección nueva del cliente al momento.
        [HttpPost]
        public async Task<ActionResult<CustomerAddressGet>> Create(int customerId, [FromBody] CustomerAddressPrincipal dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var created = await _addressService.CreateAsync(customerId, dto);
            return CreatedAtAction(nameof(GetByCustomer), new { customerId }, created);
        }

        // PUT /api/customer/{customerId}/addresses/{addressId}/primary
        [HttpPut("{addressId}/primary")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> SetPrimary(int customerId, int addressId)
        {
            var result = await _addressService.SetPrimaryAsync(customerId, addressId);
            if (!result) return NotFound("Dirección no encontrada");
            return NoContent();
        }
    }
}