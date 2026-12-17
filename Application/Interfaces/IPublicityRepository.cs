using Application.DTOs.Authentication;
using Application.DTOs.Publicity;


namespace Application.Interfaces
{
    public interface IPublicityRepository
    {
        // 1. Metadatos (Categorías de negocios)
        Task<List<BusinessCategoryLookupDto>> GetBusinessCategoriesAsync(CancellationToken cancellationToken);

        // 2. Registrar nuevo negocio patrocinado + vinculación en BussinessPlace
        Task<bool> RegisterBusinessAsync(RegisterBusinessRequestDto request);

        // 3. Listar negocios paginados y filtrados para el panel administrativo
        Task<PagedResultDto<BusinessDto>> GetPagedBusinessesAsync(BusinessFilterRequestDto filter);

        // 4. Actualizar negocio patrocinado y sus lugares vinculados
        Task<bool> UpdateBusinessAsync(UpdateBusinessRequestDto request);

        // 5. Cambiar estado activo/inactivo (State BIT)
        Task<bool> ToggleBusinessStateAsync(int idBusiness);

        // 6. Eliminar negocio patrocinado y sus relaciones
        Task<bool> DeleteBusinessAsync(int idBusiness);

        // 7. Analítica para KPIs y gráfico de ECharts (usa CategoryChartItemDto)
        Task<PublicityAnalyticsDto> GetPublicityAnalyticsAsync();

        // 8. Vista pública: Patrocinadores generales (no atados a un lugar)
        Task<List<BusinessDto>> GetActiveGlobalBusinessesAsync();

        // 9. Vista pública: Patrocinadores vinculados a un lugar turístico específico
        Task<List<BusinessDto>> GetActiveBusinessesByPlaceAsync(int idPlace);

        Task<bool> RegisterBusinessCategoryAsync(RegisterBusinessCategoryRequestDto request, CancellationToken cancellationToken);
        Task<bool> UpdateBusinessCategoryAsync(UpdateBusinessCategoryRequestDto request, CancellationToken cancellationToken);
        Task<PublicityInitialDataDto> GetInitialDataAsync(BusinessFilterRequestDto filter, CancellationToken cancellationToken);
    }
}
