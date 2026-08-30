using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using proyecto_backend.Interfaces;
using proyecto_backend.Schemas;

namespace proyecto_backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ParameterController : ControllerBase
    {
        private readonly IParameter _parameterService;

        public ParameterController(IParameter parameterService)
        {
            _parameterService = parameterService;
        }

        // GET api/parameter?establishmentId=1&key=promo_qr_image_path
        [HttpGet("{key}")]
        public async Task<ActionResult<ParameterGet>> GetByKey(string key, [FromQuery] int establishmentId)
        {
            var parameter = await _parameterService.GetByKeyAsync(key, establishmentId);

            if (parameter == null)
            {
                return NotFound("Parámetro no encontrado");
            }

            return Ok(parameter);
        }

        // GET api/parameter?establishmentId=1  -> lista todos los activos
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ParameterGet>>> GetAll([FromQuery] int establishmentId)
        {
            var list = await _parameterService.GetAllActiveAsync(establishmentId);
            return Ok(list);
        }

        // PUT api/parameter  (upsert: crea o actualiza por (EstablishmentId, Key))
        [HttpPut]
        public async Task<ActionResult<ParameterGet>> Upsert([FromBody] ParameterCreate dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var parameter = await _parameterService.UpsertAsync(dto);

            return Ok(parameter);
        }

        // DELETE api/parameter/{key}?establishmentId=1  (soft delete: IsActive = false)
        [HttpDelete("{key}")]
        public async Task<IActionResult> Deactivate(string key, [FromQuery] int establishmentId)
        {
            var ok = await _parameterService.DeactivateAsync(key, establishmentId);

            if (!ok)
            {
                return NotFound("Parámetro no encontrado");
            }

            return NoContent();
        }
    }
}
