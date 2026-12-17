using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Commands
{
    public record UpdateBusinessCategoryCommand(UpdateBusinessCategoryRequestDto CategoryDto) : IRequest<Result<bool>>;

    public class UpdateBusinessCategoryCommandHandler : IRequestHandler<UpdateBusinessCategoryCommand, Result<bool>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public UpdateBusinessCategoryCommandHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<bool>> Handle(UpdateBusinessCategoryCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.CategoryDto.IdBusinessCategory <= 0)
                    return Result<bool>.Failure("El identificador de la categoría no es válido.");

                if (string.IsNullOrWhiteSpace(request.CategoryDto.Name))
                    return Result<bool>.Failure("El nombre de la categoría es obligatorio.");

                var isSuccess = await _publicityRepository.UpdateBusinessCategoryAsync(request.CategoryDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se encontró la categoría o ya existe otra con ese mismo nombre.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al actualizar la categoría: {ex.Message}");
            }
        }
    }
}