using Application.DTOs.Configuration;
using Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories
{
    public class ConfigurationRepository : IConfigurationRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IStorageService _storageService;

        public ConfigurationRepository(ApplicationDbContext context, IStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        // ---- 🔍 1. OBTENER CONFIGURACIÓN ACTUAL DEL SISTEMA ----
        public async Task<SystemConfigDto> GetSystemConfigAsync()
        {
            var config = await _context.Set<Persistence.SystemConfig>().FirstOrDefaultAsync();

            if (config == null)
            {
                // Si la tabla aún no tiene datos, retornamos valores por defecto para los inputs de Angular
                return new SystemConfigDto
                {
                    IdSystemConfig = 0,
                    TitleMain = "Descubre la magia de Tingo María",
                    Subtitle = "Explora cataratas misteriosas, cuevas ancestrales y vive la aventura en la selva peruana.",
                    UrlImageMain = string.Empty,
                    UrlLoginImage = string.Empty
                };
            }

            return new SystemConfigDto
            {
                IdSystemConfig = config.IdSystemConfig,
                TitleMain = config.TitleMain,
                Subtitle = config.Subtitle,
                UrlImageMain = config.UrlImageMain ?? string.Empty,
                UrlLoginImage = config.UrlLoginImage ?? string.Empty
            };
        }

        // ---- 🖼️ 2. GUARDAR / ACTUALIZAR TARJETA 1 (PORTADA PRINCIPAL) ----
        public async Task<bool> SaveHeroConfigAsync(SaveHeroConfigDto request)
        {
            var config = await _context.Set<Persistence.SystemConfig>().FirstOrDefaultAsync();

            string imageUrl = config?.UrlImageMain ?? string.Empty;

            // 🚀 Manejo de la Imagen de Portada con ImgBB
            if (!string.IsNullOrWhiteSpace(request.ImageMainBase64OrUrl))
            {
                if (!request.ImageMainBase64OrUrl.StartsWith("http"))
                {
                    // Si viene en formato Base64 desde el FrontEnd, se sube a ImgBB
                    imageUrl = await _storageService.UploadFileAsync(request.ImageMainBase64OrUrl, "tingogo_hero_banner");
                }
                else
                {
                    // Si ya es un enlace HTTPS (no se cambió la imagen), conserva la URL original
                    imageUrl = request.ImageMainBase64OrUrl;
                }
            }

            if (config == null)
            {
                // ➕ INSERT inicial si la tabla está totalmente vacía
                var newConfig = new Persistence.SystemConfig
                {
                    TitleMain = request.TitleMain,
                    Subtitle = request.Subtitle,
                    UrlImageMain = imageUrl,
                    UrlLoginImage = string.Empty
                };
                await _context.Set<Persistence.SystemConfig>().AddAsync(newConfig);
            }
            else
            {
                // 🔄 UPDATE del registro único existente
                config.TitleMain = request.TitleMain;
                config.Subtitle = request.Subtitle;
                config.UrlImageMain = imageUrl;
                _context.Set<Persistence.SystemConfig>().Update(config);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        // ---- 🔐 3. GUARDAR / ACTUALIZAR TARJETA 2 (FONDO DE LOGIN) ----
        public async Task<bool> SaveLoginBgConfigAsync(SaveLoginBgConfigDto request)
        {
            var config = await _context.Set<Persistence.SystemConfig>().FirstOrDefaultAsync();

            string imageUrl = config?.UrlLoginImage ?? string.Empty;

            // 🚀 Manejo de la Imagen de Login con ImgBB
            if (!string.IsNullOrWhiteSpace(request.ImageLoginBase64OrUrl))
            {
                if (!request.ImageLoginBase64OrUrl.StartsWith("http"))
                {
                    // Si viene en formato Base64 desde el FrontEnd, se sube a ImgBB
                    imageUrl = await _storageService.UploadFileAsync(request.ImageLoginBase64OrUrl, "tingogo_login_bg");
                }
                else
                {
                    // Si ya es un enlace HTTPS (no se cambió la imagen), conserva la URL original
                    imageUrl = request.ImageLoginBase64OrUrl;
                }
            }

            if (config == null)
            {
                // ➕ INSERT inicial si la tabla está totalmente vacía
                var newConfig = new Persistence.SystemConfig
                {
                    TitleMain = "Descubre la magia de Tingo María",
                    Subtitle = "Explora cataratas misteriosas, cuevas ancestrales y vive la aventura en la selva peruana.",
                    UrlImageMain = string.Empty,
                    UrlLoginImage = imageUrl
                };
                await _context.Set<Persistence.SystemConfig>().AddAsync(newConfig);
            }
            else
            {
                // 🔄 UPDATE del registro único existente
                config.UrlLoginImage = imageUrl;
                _context.Set<Persistence.SystemConfig>().Update(config);
            }

            await _context.SaveChangesAsync();
            return true;
        }
    }
}