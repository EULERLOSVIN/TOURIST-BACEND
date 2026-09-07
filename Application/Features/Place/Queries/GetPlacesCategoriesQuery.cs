using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Queries
{
    // Definición del Record para la Query de MediatR
    public record GetPlacesCategoriesQuery : IRequest<Result<List<CategoryLookupDto>>>;

    // Manejador (Handler) de la Query
    public class GetPlacesCategoriesQueryHandler : IRequestHandler<GetPlacesCategoriesQuery, Result<List<CategoryLookupDto>>>
    {
        private readonly IPlaceRepository _placeRepository;

        public GetPlacesCategoriesQueryHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<List<CategoryLookupDto>>> Handle(GetPlacesCategoriesQuery request, CancellationToken cancellationToken)
        {
            try
            {
                // Invocamos al método simplificado que creamos en tu repositorio
                var categories = await _placeRepository.GetPlacesCategoriesAsync(cancellationToken);

                // Retornamos el resultado exitoso envuelto en tu wrapper corporativo
                return Result<List<CategoryLookupDto>>.Success(categories);
            }
            catch (Exception ex)
            {
                // Captura de excepciones con el formato exacto de tu arquitectura
                return Result<List<CategoryLookupDto>>.Failure($"Error al cargar las categorías de los lugares: {ex.Message}");
            }
        }
    }
}