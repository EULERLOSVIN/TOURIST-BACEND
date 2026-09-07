using Application.DTOs.Authentication;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Workers.Queries.GetWorkersPageSummary
{
    // 1. Definición del Query para MediatR
    public record GetWorkersPageSummaryQuery : IRequest<Result<WorkersPageSummaryDto>>;

    // 2. El Handler que interactúa directamente con la abstracción del repositorio
    public class GetWorkersPageSummaryQueryHandler : IRequestHandler<GetWorkersPageSummaryQuery, Result<WorkersPageSummaryDto>>
    {
        private readonly IAuthenticationRepository _authRepository;

        public GetWorkersPageSummaryQueryHandler(IAuthenticationRepository authRepository)
        {
            _authRepository = authRepository;
        }

        public async Task<Result<WorkersPageSummaryDto>> Handle(GetWorkersPageSummaryQuery request, CancellationToken cancellationToken)
        {
            try
            {
                // Invocamos de forma segura el método del repositorio
                var summary = await _authRepository.GetWorkersPageSummaryAsync(cancellationToken);

                // Envolvemos el DTO en tu estructura unificada Result de éxito
                return Result<WorkersPageSummaryDto>.Success(summary);
            }
            catch (Exception ex)
            {
                // Manejo de excepciones encapsulado en el Result estructurado
                return Result<WorkersPageSummaryDto>.Failure($"Error al compilar los metadatos de trabajadores: {ex.Message}");
            }
        }
    }
}