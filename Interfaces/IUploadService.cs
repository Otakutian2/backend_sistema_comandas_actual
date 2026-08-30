using Microsoft.AspNetCore.Http;

namespace proyecto_backend.Interfaces
{
    public interface IUploadService
    {
        // Guarda la imagen del QR para el establecimiento y devuelve la ruta relativa
        // (servida estáticamente desde wwwroot), por ejemplo "/uploads/qr/qr-5.png".
        public Task<string> SaveQrImageAsync(IFormFile file, int establishmentId);

        // Guarda el logo del establecimiento y devuelve la ruta relativa
        // (servida estáticamente desde wwwroot), por ejemplo "/uploads/logo/logo-5.png".
        public Task<string> SaveLogoImageAsync(IFormFile file, int establishmentId);

        // Resuelve una ruta relativa guardada en BD (ej "/uploads/qr/qr-5.png")
        // a una ruta absoluta en disco dentro de wwwroot/.
        public string GetAbsolutePath(string relativePath);
    }
}
