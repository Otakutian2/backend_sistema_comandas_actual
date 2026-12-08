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

            // Normalización y preparación para impresión térmica:
            // 1. Convertir a imagen cuadrada con fondo blanco puro (elimina transparencias que en térmicas salen negras).
            // 2. Garantizar una "Quiet Zone" (margen blanco) de al menos 8% para evitar colisiones con texto o márgenes.
            using (var memoryStream = new MemoryStream())
            {
                await file.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                using (var originalImage = System.Drawing.Image.FromStream(memoryStream))
                {
                    int canvasSize = Math.Max(500, Math.Max(originalImage.Width, originalImage.Height));
                    int padding = (int)(canvasSize * 0.08); // Margen blanco (quiet zone) garantizado
                    int contentSize = canvasSize - (padding * 2);

                    float ratioX = (float)contentSize / originalImage.Width;
                    float ratioY = (float)contentSize / originalImage.Height;
                    float ratio = Math.Min(ratioX, ratioY);

                    int destWidth = (int)(originalImage.Width * ratio);
                    int destHeight = (int)(originalImage.Height * ratio);
                    int destX = padding + (contentSize - destWidth) / 2;
                    int destY = padding + (contentSize - destHeight) / 2;

                    using (var bmp = new System.Drawing.Bitmap(canvasSize, canvasSize, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                        using (var g = System.Drawing.Graphics.FromImage(bmp))
                        {
                            g.Clear(System.Drawing.Color.White);
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                            g.DrawImage(originalImage, new System.Drawing.Rectangle(destX, destY, destWidth, destHeight));
                        }

                        bmp.Save(absolutePath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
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

            // Normalización para impresión térmica: aplanar fondo a blanco para evitar que transparencias se impriman negras
            using (var memoryStream = new MemoryStream())
            {
                await file.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                using (var originalImage = System.Drawing.Image.FromStream(memoryStream))
                {
                    using (var bmp = new System.Drawing.Bitmap(originalImage.Width, originalImage.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                        using (var g = System.Drawing.Graphics.FromImage(bmp))
                        {
                            g.Clear(System.Drawing.Color.White);
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                            g.DrawImage(originalImage, new System.Drawing.Rectangle(0, 0, originalImage.Width, originalImage.Height));
                        }

                        bmp.Save(absolutePath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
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
