using Application.DTOs.Configuration;

namespace Application.Interfaces
{
    public interface IConfigurationRepository
    {
        // 🔍 1. Obtener los datos actuales guardados en la tabla SystemConfig
        Task<SystemConfigDto> GetSystemConfigAsync();

        // 🖼️ 2. Guardar o actualizar la Tarjeta 1 (Portada Principal)
        Task<bool> SaveHeroConfigAsync(SaveHeroConfigDto request);

        // 🔐 3. Guardar o actualizar la Tarjeta 2 (Fondo del Login)
        Task<bool> SaveLoginBgConfigAsync(SaveLoginBgConfigDto request);
    }
}