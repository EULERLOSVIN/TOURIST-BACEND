using Application.DTOs.Configuration;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Configuration.Queries
{
    // Definición del Record de la Query
    public record GetSystemConfigQuery : IRequest<Result<SystemConfigDto>>;

    // Handler encargado de obtener los datos para la vista de Angular
    public class GetSystemConfigQueryHandler : IRequestHandler<GetSystemConfigQuery, Result<SystemConfigDto>>
    {
        private readonly IConfigurationRepository _configurationRepository;

        public GetSystemConfigQueryHandler(IConfigurationRepository configurationRepository)
        {
            _configurationRepository = configurationRepository;
        }

        public async Task<Result<SystemConfigDto>> Handle(GetSystemConfigQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var config = await _configurationRepository.GetSystemConfigAsync();
                return Result<SystemConfigDto>.Success(config);
            }
            catch (Exception ex)
            {
                return Result<SystemConfigDto>.Failure($"Error al obtener la configuración del sistema: {ex.Message}");
            }
        }
    }
}