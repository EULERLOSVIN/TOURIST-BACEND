using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Commands
{
    public record ApplyLodgingAllDaysCommand(ApplyLodgingAllDaysRequestDto LodgingDto)
        : IRequest<Result<bool>>;

    public class ApplyLodgingAllDaysCommandHandler : IRequestHandler<ApplyLodgingAllDaysCommand, Result<bool>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public ApplyLodgingAllDaysCommandHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<bool>> Handle(ApplyLodgingAllDaysCommand request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.LodgingDto.IdItinerary <= 0 || request.LodgingDto.IdAccount <= 0)
                    return Result<bool>.Failure("Los identificadores del itinerario y de la cuenta son obligatorios.");

                var isSuccess = await _itineraryRepository.ApplyLodgingToAllDaysAsync(request.LodgingDto, cancellationToken);

                if (isSuccess)
                    return Result<bool>.Success(true);

                return Result<bool>.Failure("No se pudo aplicar el hospedaje a todos los días.");
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al aplicar el hospedaje a todos los días: {ex.Message}");
            }
        }
    }
}