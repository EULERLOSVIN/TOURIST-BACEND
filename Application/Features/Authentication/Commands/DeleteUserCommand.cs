using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Commands
{
    public record DeleteUserCommand(int IdAccount) : IRequest<Result<bool>>;

    public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, Result<bool>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public DeleteUserCommandHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<bool>> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
        {
            try
            {
                bool success = await _authenticationRepository.DeleteAsync(request.IdAccount);
                if (!success) return Result<bool>.Failure("El usuario no existe o no se pudo eliminar.");

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al eliminar usuario: {ex.Message}");
            }
        }
    }
}