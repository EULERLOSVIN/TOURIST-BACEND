using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Commands
{
    // Definición del Record para el Command de Modificación
    public record UpdatePlaceCommand(UpdatePlaceRequestDto PlaceDto) : IRequest<Result<bool>>;

    // Handler encargado de procesar la lógica de negocio del Command
    public class UpdatePlaceCommandHandler : IRequestHandler<UpdatePlaceCommand, Result<bool>>
    {
        private readonly IPlaceRepository _placeRepository;

        public UpdatePlaceCommandHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<bool>> Handle(UpdatePlaceCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Validaciones de negocio preventivas
                if (request.PlaceDto.IdPlace <= 0)
                    return Result<bool>.Failure("El identificador del lugar turístico no es válido.");

                if (string.IsNullOrWhiteSpace(request.PlaceDto.Title))
                    return Result<bool>.Failure("El nombre del atractivo turístico no puede estar vacío.");

                // Ejecutamos la actualización transaccional en el repositorio
                var isSuccess = await _placeRepository.UpdatePlaceAsync(request.PlaceDto);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("El atractivo turístico que intenta editar no existe o no pudo ser modificado.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al actualizar el lugar turístico: {ex.Message}");
            }
        }
    }
}