using Application.DTOs.Configuration;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Configuration.Commands
{
    // Record para el Command de la Tarjeta 1 (Portada Principal)
    public record SaveHeroConfigCommand(SaveHeroConfigDto Request) : IRequest<Result<bool>>;

    // Handler encargado de procesar el guardado o actualización de la portada
    public class SaveHeroConfigCommandHandler : IRequestHandler<SaveHeroConfigCommand, Result<bool>>
    {
        private readonly IConfigurationRepository _configurationRepository;

        public SaveHeroConfigCommandHandler(IConfigurationRepository configurationRepository)
        {
            _configurationRepository = configurationRepository;
        }

        public async Task<Result<bool>> Handle(SaveHeroConfigCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Validación básica de campos obligatorios
                if (string.IsNullOrWhiteSpace(request.Request.TitleMain))
                    return Result<bool>.Failure("El título principal no puede estar vacío.");

                if (string.IsNullOrWhiteSpace(request.Request.Subtitle))
                    return Result<bool>.Failure("El subtítulo o descripción corta no puede estar vacío.");

                var isSuccess = await _configurationRepository.SaveHeroConfigAsync(request.Request);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo guardar la configuración de la portada principal.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al guardar los cambios de la portada principal: {ex.Message}");
            }
        }
    }
}