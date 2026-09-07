using Application.DTOs.Authentication;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Commands
{
    // El comando recibe las credenciales y espera un Result que envuelve al DTO de respuesta con el Token
    public record LoginCommand(LoginRequestDto LoginRequestDto) : IRequest<Result<LoginResponseDto>>;

    public class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginResponseDto>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public LoginCommandHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<LoginResponseDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Consumimos el repositorio estructurado en la capa de persistencia
                var loginResult = await _authenticationRepository.LoginAsync(request.LoginRequestDto);

                if (!loginResult.IsSuccess)
                {
                    // Si las credenciales fallan o el estado es inválido, retornamos el mensaje de error de tu DTO
                    return Result<LoginResponseDto>.Failure(loginResult.Message);
                }

                // Si todo sale bien, envolvemos el DTO con el Token en tu wrapper estructurado de éxito
                return Result<LoginResponseDto>.Success(loginResult);
            }
            catch (Exception ex)
            {
                // Captura de cualquier excepción inesperada del sistema o de la base de datos
                return Result<LoginResponseDto>.Failure($"Ocurrió un error inesperado al procesar la autenticación: {ex.Message}");
            }
        }
    }
}