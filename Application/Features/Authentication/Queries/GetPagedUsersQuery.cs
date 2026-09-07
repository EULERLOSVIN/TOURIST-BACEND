using Application.DTOs.Authentication;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Authentication.Queries
{
    public record GetPagedUsersQuery(UserFilterRequestDto Filter) : IRequest<Result<PagedResultDto<UserDetailsDto>>>;

    public class GetPagedUsersQueryHandler : IRequestHandler<GetPagedUsersQuery, Result<PagedResultDto<UserDetailsDto>>>
    {
        private readonly IAuthenticationRepository _authenticationRepository;

        public GetPagedUsersQueryHandler(IAuthenticationRepository authenticationRepository)
        {
            _authenticationRepository = authenticationRepository;
        }

        public async Task<Result<PagedResultDto<UserDetailsDto>>> Handle(GetPagedUsersQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var pagedUsers = await _authenticationRepository.GetPagedUsersAsync(request.Filter);
                return Result<PagedResultDto<UserDetailsDto>>.Success(pagedUsers);
            }
            catch (Exception ex)
            {
                return Result<PagedResultDto<UserDetailsDto>>.Failure($"Error al listar los trabajadores: {ex.Message}");
            }
        }
    }
}