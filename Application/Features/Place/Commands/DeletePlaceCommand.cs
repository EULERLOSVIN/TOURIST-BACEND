using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Commands
{
    // Definición del Record para el Command de Eliminación
    public record DeletePlaceCommand(int IdPlace) : IRequest<Result<bool>>;

    // Handler encargado de procesar la lógica de negocio para la baja
    public class DeletePlaceCommandHandler : IRequestHandler<DeletePlaceCommand, Result<bool>>
    {
        private readonly IPlaceRepository _placeRepository;

        public DeletePlaceCommandHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<bool>> Handle(DeletePlaceCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Validación básica inicial
                if (request.IdPlace <= 0)
                    return Result<bool>.Failure("El identificador del atractivo turístico proporcionado no es válido.");

                // Invocamos el borrado en cascada controlado desde el repositorio
                var isSuccess = await _placeRepository.DeletePlaceAsync(request.IdPlace);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("El atractivo turístico que intenta eliminar no existe en el sistema.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al procesar la eliminación del lugar turístico: {ex.Message}");
            }
        }
    }
}