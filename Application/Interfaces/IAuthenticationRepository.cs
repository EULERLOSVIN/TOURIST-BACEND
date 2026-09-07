using Application.DTOs.Authentication;

namespace Application.Interfaces
{
    public interface IAuthenticationRepository
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
        Task<bool> LogoutAsync(string token);

        // 👇 NUEVO MÉTODO: Registra una nueva cuenta administrativa en el sistema
        Task<bool> RegisterAsync(RegisterRequestDto request);

        // 👇 NUEVOS MÉTODOS
        Task<bool> UpdateAsync(UpdateUserRequestDto request);
        Task<bool> DeleteAsync(int idAccount);
        Task<UserDetailsDto?> GetByIdAsync(int idAccount);
        Task<PagedResultDto<UserDetailsDto>> GetPagedUsersAsync(UserFilterRequestDto filter);
        Task<WorkersPageSummaryDto> GetWorkersPageSummaryAsync(CancellationToken cancellationToken);
    }
}