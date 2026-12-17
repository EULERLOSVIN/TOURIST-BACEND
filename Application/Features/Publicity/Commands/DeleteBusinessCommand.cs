using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Commands
{
    public record DeleteBusinessCommand(int IdBusiness) : IRequest<Result<bool>>;

    public class DeleteBusinessCommandHandler : IRequestHandler<DeleteBusinessCommand, Result<bool>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public DeleteBusinessCommandHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<bool>> Handle(DeleteBusinessCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.IdBusiness <= 0)
                    return Result<bool>.Failure("El identificador del negocio no es válido.");

                var isSuccess = await _publicityRepository.DeleteBusinessAsync(request.IdBusiness);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se encontró el negocio para eliminar.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al eliminar el negocio patrocinado: {ex.Message}");
            }
        }
    }
}