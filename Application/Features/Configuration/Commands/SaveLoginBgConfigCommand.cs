using Application.DTOs.Configuration;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Configuration.Commands
{
    // Record para el Command de la Tarjeta 2 (Fondo del Login Administrativo)
    public record SaveLoginBgConfigCommand(SaveLoginBgConfigDto Request) : IRequest<Result<bool>>;

    // Handler encargado de procesar el guardado o actualización del fondo de login
    public class SaveLoginBgConfigCommandHandler : IRequestHandler<SaveLoginBgConfigCommand, Result<bool>>
    {
        private readonly IConfigurationRepository _configurationRepository;

        public SaveLoginBgConfigCommandHandler(IConfigurationRepository configurationRepository)
        {
            _configurationRepository = configurationRepository;
        }

        public async Task<Result<bool>> Handle(SaveLoginBgConfigCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Validación básica inicial
                if (string.IsNullOrWhiteSpace(request.Request.ImageLoginBase64OrUrl))
                    return Result<bool>.Failure("Debe proporcionar una imagen válida para el fondo de inicio de sesión.");

                var isSuccess = await _configurationRepository.SaveLoginBgConfigAsync(request.Request);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo actualizar el fondo de inicio de sesión.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al guardar el fondo de inicio de sesión: {ex.Message}");
            }
        }
    }
}