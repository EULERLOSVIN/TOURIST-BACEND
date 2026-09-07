using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Commands
{
    // Definición del Record para el Command de MediatR (Escritura en CQRS)
    public record RegisterPlaceCommand(RegisterPlaceRequestDto PlaceDto) : IRequest<Result<bool>>;

    // Manejador (Handler) del Command
    public class RegisterPlaceCommandHandler : IRequestHandler<RegisterPlaceCommand, Result<bool>>
    {
        private readonly IPlaceRepository _placeRepository;

        public RegisterPlaceCommandHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<bool>> Handle(RegisterPlaceCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Validaciones de negocio antes de tocar la persistencia
                if (string.IsNullOrWhiteSpace(request.PlaceDto.Title))
                    return Result<bool>.Failure("El nombre del atractivo turístico es completamente obligatorio.");

                if (request.PlaceDto.IdCategory <= 0)
                    return Result<bool>.Failure("Debe seleccionar una categoría válida para el destino.");

                // Invocamos al método del repositorio
                var isSuccess = await _placeRepository.RegisterPlaceAsync(request.PlaceDto);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo procesar el alta del atractivo turístico.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al registrar el lugar turístico: {ex.Message}");
            }
        }
    }
}