using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record DeleteItineraryDayCommand(int IdItineraryDay, int IdAccount)
        : IRequest<Result<bool>>;

    public class DeleteItineraryDayCommandHandler : IRequestHandler<DeleteItineraryDayCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public DeleteItineraryDayCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(DeleteItineraryDayCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.IdItineraryDay <= 0 || request.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del día y de la cuenta son obligatorios.");

                var isSuccess = await _itineraryRepository.DeleteDayAsync(
                    request.IdItineraryDay,
                    request.IdAccount,
                    cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo eliminar el día seleccionado.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al eliminar el día del itinerario: {ex.Message}");
            }
        }
    }
}