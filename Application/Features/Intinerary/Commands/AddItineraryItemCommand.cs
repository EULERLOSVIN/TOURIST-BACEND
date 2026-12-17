using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record AddItineraryItemCommand(AddItineraryItemRequestDto ItemDto)
        : IRequest<Result<ItineraryItemDto>>;

    public class AddItineraryItemCommandHandler : IRequestHandler<AddItineraryItemCommand, Result<ItineraryItemDto>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public AddItineraryItemCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<ItineraryItemDto>> Handle(AddItineraryItemCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.ItemDto.IdItineraryDay <= 0 || request.ItemDto.IdAccount <= 0)
                    return Result<ItineraryItemDto>.Failure("Los identificadores del día y de la cuenta son obligatorios.");

                if (request.ItemDto.IdPlace <= 0)
                    return Result<ItineraryItemDto>.Failure("Debe seleccionar un atractivo turístico válido.");

                var createdItem = await _itineraryRepository.AddItemAsync(request.ItemDto, cancellationToken);

                if (createdItem != null)
                    return Result<ItineraryItemDto>.Success(createdItem);

                return Result<ItineraryItemDto>.Failure("No se pudo agregar el atractivo al itinerario.");
            }
            catch (Exception ex)
            {
                return Result<ItineraryItemDto>.Failure($"Error al agregar el atractivo al día: {ex.Message}");
            }
        }
    }
}