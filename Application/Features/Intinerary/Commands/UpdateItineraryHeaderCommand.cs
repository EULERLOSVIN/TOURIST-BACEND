using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record UpdateItineraryHeaderCommand(UpdateItineraryHeaderRequestDto HeaderDto)
        : IRequest<Result<bool>>;

    public class UpdateItineraryHeaderCommandHandler : IRequestHandler<UpdateItineraryHeaderCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public UpdateItineraryHeaderCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(UpdateItineraryHeaderCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.HeaderDto.IdItinerary <= 0 || request.HeaderDto.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del itinerario y de la cuenta son obligatorios.");

                if (string.IsNullOrWhiteSpace(request.HeaderDto.Title))
                    return Result<bool>.Failure("El nombre del viaje no puede estar vacío.");

                if (request.HeaderDto.EndDate < request.HeaderDto.StartDate)
                    return Result<bool>.Failure("La fecha de fin no puede ser anterior a la fecha de inicio.");

                var isSuccess = await _itineraryRepository.UpdateItineraryHeaderAsync(request.HeaderDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo actualizar la información general del itinerario.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al actualizar el itinerario: {ex.Message}");
            }
        }
    }
}