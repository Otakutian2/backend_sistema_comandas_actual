using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using proyecto_backend.Interfaces;

namespace proyecto_backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UploadController : ControllerBase
    {
        private readonly IUploadService _uploadService;

        public UploadController(IUploadService uploadService)
        {
            _uploadService = uploadService;
        }

        // POST api/upload/qr?establishmentId=5
        // form-data: file=<imagen>. Máx 1MB.
        [HttpPost("qr")]
        [RequestSizeLimit(1_048_576)]
        public async Task<ActionResult<object>> UploadQr(IFormFile file, [FromQuery] int establishmentId)
        {
            try
            {
                var path = await _uploadService.SaveQrImageAsync(file, establishmentId);

                return Ok(new { path });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST api/upload/logo?establishmentId=5
        // form-data: file=<imagen>. Máx 1MB.
        [HttpPost("logo")]
        [RequestSizeLimit(1_048_576)]
        public async Task<ActionResult<object>> UploadLogo(IFormFile file, [FromQuery] int establishmentId)
        {
            try
            {
                var path = await _uploadService.SaveLogoImageAsync(file, establishmentId);

                return Ok(new { path });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
