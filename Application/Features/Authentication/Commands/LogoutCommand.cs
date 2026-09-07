using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Commands
{
    // El comando recibe el token actual que se desea invalidar y retorna un Result de tipo bool
    public record LogoutCommand(string Token) : IRequest<Result<bool>>;

    public class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result<bool>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public LogoutCommandHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<bool>> Handle(LogoutCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Token))
                {
                    return Result<bool>.Failure("El token proporcionado no es válido para cerrar la sesión.");
                }

                // Invocamos la lógica del repositorio por si se requiere añadir a una blacklist en el futuro
                bool success = await _authenticationRepository.LogoutAsync(request.Token);

                if (!success)
                {
                    return Result<bool>.Failure("No se pudo completar el cierre de sesión correctamente.");
                }

                return Result<bool>.Success(true);
            }
            catch (Exception)
            {
                return Result<bool>.Failure("Ocurrió un error inesperado durante el cierre de sesión.");
            }
        }
    }
}