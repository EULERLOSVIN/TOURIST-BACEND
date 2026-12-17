using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Commands
{
    public record UpdateBusinessCommand(UpdateBusinessRequestDto BusinessDto) : IRequest<Result<bool>>;

    public class UpdateBusinessCommandHandler : IRequestHandler<UpdateBusinessCommand, Result<bool>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public UpdateBusinessCommandHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<bool>> Handle(UpdateBusinessCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.BusinessDto.IdBusiness <= 0)
                    return Result<bool>.Failure("El identificador del negocio no es válido.");

                if (string.IsNullOrWhiteSpace(request.BusinessDto.Name))
                    return Result<bool>.Failure("El nombre del negocio patrocinado es obligatorio.");

                if (request.BusinessDto.IdBusinessCategory <= 0)
                    return Result<bool>.Failure("Debe seleccionar una categoría válida de negocio.");

                var isSuccess = await _publicityRepository.UpdateBusinessAsync(request.BusinessDto);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se encontró el negocio o no pudo actualizarse.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al actualizar el negocio patrocinado: {ex.Message}");
            }
        }
    }
}