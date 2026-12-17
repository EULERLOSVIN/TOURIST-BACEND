using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record ReorderItineraryItemsCommand(ReorderItineraryItemsRequestDto ReorderDto)
        : IRequest<Result<bool>>;

    public class ReorderItineraryItemsCommandHandler : IRequestHandler<ReorderItineraryItemsCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public ReorderItineraryItemsCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(ReorderItineraryItemsCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.ReorderDto.IdItineraryDay <= 0 || request.ReorderDto.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del día y de la cuenta son obligatorios.");

                if (request.ReorderDto.OrderedItemIds == null || !request.ReorderDto.OrderedItemIds.Any())
                    return Result<bool>.Failure("Debe enviar la lista ordenada de ítems.");

                var isSuccess = await _itineraryRepository.ReorderItemsAsync(request.ReorderDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo reordenar los atractivos del día.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al reordenar los ítems: {ex.Message}");
            }
        }
    }
}