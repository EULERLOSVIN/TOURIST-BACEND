using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record DeleteItineraryItemCommand(int IdItineraryItem, int IdAccount)
        : IRequest<Result<bool>>;

    public class DeleteItineraryItemCommandHandler : IRequestHandler<DeleteItineraryItemCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public DeleteItineraryItemCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(DeleteItineraryItemCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.IdItineraryItem <= 0 || request.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del ítem y de la cuenta son obligatorios.");

                var isSuccess = await _itineraryRepository.DeleteItemAsync(
                    request.IdItineraryItem,
                    request.IdAccount,
                    cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo quitar el atractivo del itinerario.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al eliminar el atractivo del itinerario: {ex.Message}");
            }
        }
    }
}