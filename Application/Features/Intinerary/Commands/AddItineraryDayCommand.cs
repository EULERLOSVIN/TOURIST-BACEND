using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record AddItineraryDayCommand(AddItineraryDayRequestDto DayDto)
        : IRequest<Result<ItineraryDayDto>>;

    public class AddItineraryDayCommandHandler : IRequestHandler<AddItineraryDayCommand, Result<ItineraryDayDto>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public AddItineraryDayCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<ItineraryDayDto>> Handle(AddItineraryDayCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.DayDto.IdItinerary <= 0 || request.DayDto.IdAccount <= 0)
                    return Result<ItineraryDayDto>.Failure("Los identificadores del itinerario y de la cuenta son obligatorios.");

                if (request.DayDto.DayNumber <= 0)
                    return Result<ItineraryDayDto>.Failure("El número de día debe ser mayor a cero.");

                var createdDay = await _itineraryRepository.AddDayAsync(request.DayDto, cancellationToken);

                if (createdDay != null)
                    return Result<ItineraryDayDto>.Success(createdDay);

                return Result<ItineraryDayDto>.Failure("No se pudo agregar un nuevo día al itinerario.");
            }
            catch (Exception ex)
            {
                return Result<ItineraryDayDto>.Failure($"Error al agregar el día al itinerario: {ex.Message}");
            }
        }
    }
}