using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Commands
{
    public record ToggleBusinessStateCommand(int IdBusiness) : IRequest<Result<bool>>;

    public class ToggleBusinessStateCommandHandler : IRequestHandler<ToggleBusinessStateCommand, Result<bool>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public ToggleBusinessStateCommandHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<bool>> Handle(ToggleBusinessStateCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.IdBusiness <= 0)
                    return Result<bool>.Failure("El identificador del negocio no es válido.");

                var isSuccess = await _publicityRepository.ToggleBusinessStateAsync(request.IdBusiness);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se encontró el negocio para cambiar su estado.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al cambiar el estado de la publicidad: {ex.Message}");
            }
        }
    }
}