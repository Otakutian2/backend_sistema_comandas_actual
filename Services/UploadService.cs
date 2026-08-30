using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using proyecto_backend.Interfaces;

namespace proyecto_backend.Services
{
    public class UploadService : IUploadService
    {
        private readonly IWebHostEnvironment _env;

        public UploadService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string> SaveQrImageAsync(IFormFile file, int establishmentId)
        {
            // Validación: el archivo debe ser una imagen de máximo 1MB (alineado con ImageDropzone del frontend)
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("El archivo debe ser una imagen de máximo 1MB");
            }

            if (file.Length > 1_048_576)
            {
                throw new ArgumentException("El archivo debe ser una imagen de máximo 1MB");
            }

            if (string.IsNullOrEmpty(file.ContentType) || !file.ContentType.StartsWith("image/"))
            {
                throw new ArgumentException("El archivo debe ser una imagen de máximo 1MB");
            }

            // Siempre sobreescribe el QR del establecimiento: qr-{id}.png dentro de wwwroot/uploads/qr
            var relativePath = $"/uploads/qr/qr-{establishmentId}.png";
            var absolutePath = GetAbsolutePath(relativePath);

            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (var fs = new FileStream(absolutePath, FileMode.Create))
            {
                await file.CopyToAsync(fs);
            }

            return relativePath;
        }

        public async Task<string> SaveLogoImageAsync(IFormFile file, int establishmentId)
        {
            // Misma validación que el QR: el archivo debe ser una imagen de máximo 1MB
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("El archivo debe ser una imagen de máximo 1MB");
            }

            if (file.Length > 1_048_576)
            {
                throw new ArgumentException("El archivo debe ser una imagen de máximo 1MB");
            }

            if (string.IsNullOrEmpty(file.ContentType) || !file.ContentType.StartsWith("image/"))
            {
                throw new ArgumentException("El archivo debe ser una imagen de máximo 1MB");
            }

            // Siempre sobreescribe el logo del establecimiento: logo-{id}.png dentro de wwwroot/uploads/logo
            var relativePath = $"/uploads/logo/logo-{establishmentId}.png";
            var absolutePath = GetAbsolutePath(relativePath);

            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (var fs = new FileStream(absolutePath, FileMode.Create))
            {
                await file.CopyToAsync(fs);
            }

            return relativePath;
        }

        public string GetAbsolutePath(string relativePath)
        {
            // Normaliza: "/uploads/qr/qr-5.png" -> "uploads/qr/qr-5.png"
            var trimmed = relativePath.TrimStart('/');
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            return Path.Combine(webRoot, trimmed);
        }
    }
}
