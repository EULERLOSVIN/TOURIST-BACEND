using Application.DTOs.Authentication;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Commands
{
    public record RegisterCommand(RegisterRequestDto RegisterRequestDto) : IRequest<Result<bool>>;

    public class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<bool>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public RegisterCommandHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<bool>> Handle(RegisterCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Consumimos el método de registro del repositorio
                bool success = await _authenticationRepository.RegisterAsync(request.RegisterRequestDto);

                if (!success)
                {
                    return Result<bool>.Failure("No se pudo completar el registro. Es posible que el correo electrónico o el DNI ya se encuentren registrados.");
                }

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Ocurrió un error inesperado al procesar el registro: {ex.Message}");
            }
        }
    }
}