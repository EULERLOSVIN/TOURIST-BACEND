using Application.DTOs.Authentication;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Queries
{
    public record GetUserDetailsQuery(int IdAccount) : IRequest<Result<UserDetailsDto>>;

    public class GetUserDetailsQueryHandler : IRequestHandler<GetUserDetailsQuery, Result<UserDetailsDto>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public GetUserDetailsQueryHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<UserDetailsDto>> Handle(GetUserDetailsQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var user = await _authenticationRepository.GetByIdAsync(request.IdAccount);
                if (user == null) return Result<UserDetailsDto>.Failure("Usuario no encontrado.");

                return Result<UserDetailsDto>.Success(user);
            }
            catch (Exception ex)
            {
                return Result<UserDetailsDto>.Failure($"Error al obtener detalles: {ex.Message}");
            }
        }
    }
}