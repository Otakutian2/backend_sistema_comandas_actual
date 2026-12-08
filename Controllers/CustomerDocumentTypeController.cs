using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using proyecto_backend.Interfaces;
using proyecto_backend.Schemas;

namespace proyecto_backend.Controllers
{
    [ApiController]
    [Route("api/customer-document-type")]
    [Authorize]
    public class CustomerDocumentTypeController : ControllerBase
    {
        private readonly ICustomerDocumentType _service;

        public CustomerDocumentTypeController(ICustomerDocumentType service)
        {
            _service = service;
        }

        // GET /api/customer-document-type
        [HttpGet]
        public async Task<ActionResult<List<CustomerDocumentTypeGet>>> GetAll()
        {
            var types = await _service.GetAll();
            return Ok(types);
        }
    }
}