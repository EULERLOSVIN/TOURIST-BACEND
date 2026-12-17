using Application.DTOs.Itineraries;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Itinerary.Queries
{
    public record GetItineraryByAccountQuery(int IdAccount, string? DefaultTitle = null)
        : IRequest<Result<ItineraryDetailsDto>>;

    public class GetItineraryByAccountQueryHandler : IRequestHandler<GetItineraryByAccountQuery, Result<ItineraryDetailsDto>>
    {
        private readonly IItineraryRepository _itineraryRepository;

        public GetItineraryByAccountQueryHandler(IItineraryRepository itineraryRepository)
        {
            _itineraryRepository = itineraryRepository;
        }

        public async Task<Result<ItineraryDetailsDto>> Handle(GetItineraryByAccountQuery request, CancellationToken cancellationToken)
        {
            try
            {
                if (request.IdAccount <= 0)
                    return Result<ItineraryDetailsDto>.Failure("Debe indicar una cuenta de usuario válida.");

                var itinerary = await _itineraryRepository.GetOrCreateItineraryByAccountAsync(
                    request.IdAccount,
                    request.DefaultTitle,
                    cancellationToken);

                return Result<ItineraryDetailsDto>.Success(itinerary);
            }
            catch (Exception ex)
            {
                return Result<ItineraryDetailsDto>.Failure($"Error al obtener el itinerario del usuario: {ex.Message}");
            }
        }
    }
}