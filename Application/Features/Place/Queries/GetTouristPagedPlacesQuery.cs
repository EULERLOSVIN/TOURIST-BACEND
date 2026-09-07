using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Queries
{
    // 🏷️ 1. DEFINICIÓN DE LA QUERY (Recibe el DTO de filtros de la landing de TingoGo)
    public record GetTouristPagedPlacesQuery(TouristPlaceFilterRequestDto Filter)
        : IRequest<Result<PagedResultDto<TouristPlaceDetailsDto>>>;

    // ⚙️ 2. MANEJADOR (HANDLER) DE LA QUERY
    public class GetTouristPagedPlacesQueryHandler
        : IRequestHandler<GetTouristPagedPlacesQuery, Result<PagedResultDto<TouristPlaceDetailsDto>>>
    {
        private readonly IPlaceRepository _placeRepository;

        // Inyección de dependencias idéntica a tu estándar arquitectónico
        public GetTouristPagedPlacesQueryHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<PagedResultDto<TouristPlaceDetailsDto>>> Handle(
            GetTouristPagedPlacesQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                // Invocamos al método transaccional público con comentarios que creamos en el repositorio
                var touristPlaces = await _placeRepository.GetTouristPagedPlacesAsync(request.Filter);

                // Retornamos la grilla paginada envuelta en tu Wrapper de éxito corporativo
                return Result<PagedResultDto<TouristPlaceDetailsDto>>.Success(touristPlaces);
            }
            catch (Exception ex)
            {
                // Captura controlada de excepciones respetando tu firma de fallas
                return Result<PagedResultDto<TouristPlaceDetailsDto>>.Failure(
                    $"Error al cargar el catálogo de atractivos turísticos públicos: {ex.Message}");
            }
        }
    }
}