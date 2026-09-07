namespace Application.DTOs.Configuration
{
    // 🔍 1. DTO para devolver los datos guardados de la tabla 'SystemConfig' a Angular
    public class SystemConfigDto
    {
        public int IdSystemConfig { get; set; }
        public string TitleMain { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string UrlImageMain { get; set; } = string.Empty;
        public string UrlLoginImage { get; set; } = string.Empty;
    }

    // 🖼️ 2. DTO para guardar / actualizar la TARJETA 1 (Portada Principal)
    public class SaveHeroConfigDto
    {
        public string TitleMain { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;

        // Puede recibir la cadena Base64 nueva o la URL HTTPS existente
        public string? ImageMainBase64OrUrl { get; set; }
    }

    // 🔐 3. DTO para guardar / actualizar la TARJETA 2 (Fondo de Login Administrativo)
    public class SaveLoginBgConfigDto
    {
        // Puede recibir la cadena Base64 nueva o la URL HTTPS existente
        public string ImageLoginBase64OrUrl { get; set; } = string.Empty;
    }
}