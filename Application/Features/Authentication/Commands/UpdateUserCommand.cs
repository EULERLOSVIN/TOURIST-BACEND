using Application.DTOs.Authentication;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Commands
{
    public record UpdateUserCommand(UpdateUserRequestDto UpdateUserRequestDto) : IRequest<Result<bool>>;

    public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Result<bool>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public UpdateUserCommandHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<bool>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
        {
            try
            {
                bool success = await _authenticationRepository.UpdateAsync(request.UpdateUserRequestDto);
                if (!success) return Result<bool>.Failure("No se pudo actualizar el usuario o el correo/DNI ya existen.");

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al actualizar usuario: {ex.Message}");
            }
        }
    }
}