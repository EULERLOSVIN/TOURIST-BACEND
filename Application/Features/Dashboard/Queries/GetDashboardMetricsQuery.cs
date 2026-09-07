using Application.DTOs.Dashboard;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Dashboard.Queries
{
    public record GetDashboardMetricsQuery : IRequest<Result<DashboardMetricsDto>>;

    public class GetDashboardMetricsQueryHandler : IRequestHandler<GetDashboardMetricsQuery, Result<DashboardMetricsDto>>
    {
        private readonly IDashboardRepository _repository;

        public GetDashboardMetricsQueryHandler(IDashboardRepository repository)
        {
            _repository = repository;
        }

        public async Task<Result<DashboardMetricsDto>> Handle(GetDashboardMetricsQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var metrics = await _repository.GetDashboardMetricsAsync();
                return Result<DashboardMetricsDto>.Success(metrics);
            }
            catch (Exception ex)
            {
                return Result<DashboardMetricsDto>.Failure($"Error al cargar los datos del Dashboard: {ex.Message}");
            }
        }
    }
}