using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Queries
{
    // Definición del Record de lectura paginada
    public record GetPagedPlacesQuery(PlaceFilterRequestDto Filter) : IRequest<Result<PagedResultDto<PlaceDetailsDto>>>;

    // Manejador del query que sigue tu estándar riguroso de control de excepciones
    public class GetPagedPlacesQueryHandler : IRequestHandler<GetPagedPlacesQuery, Result<PagedResultDto<PlaceDetailsDto>>>
    {
        private readonly IPlaceRepository _placeRepository;

        public GetPagedPlacesQueryHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<PagedResultDto<PlaceDetailsDto>>> Handle(GetPagedPlacesQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var pagedPlaces = await _placeRepository.GetPagedPlacesAsync(request.Filter);
                return Result<PagedResultDto<PlaceDetailsDto>>.Success(pagedPlaces);
            }
            catch (Exception ex)
            {
                return Result<PagedResultDto<PlaceDetailsDto>>.Failure($"Error al listar los atractivos turísticos: {ex.Message}");
            }
        }
    }
}