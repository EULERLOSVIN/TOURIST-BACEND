using Application.DTOs.Dashboard;

namespace Application.Interfaces
{
    public interface IDashboardRepository
    {
        Task<DashboardMetricsDto> GetDashboardMetricsAsync();
    }
}