using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Queries
{
    public record GetBusinessCategoriesQuery() : IRequest<Result<List<BusinessCategoryLookupDto>>>;

    public class GetBusinessCategoriesQueryHandler : IRequestHandler<GetBusinessCategoriesQuery, Result<List<BusinessCategoryLookupDto>>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public GetBusinessCategoriesQueryHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<List<BusinessCategoryLookupDto>>> Handle(GetBusinessCategoriesQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var categories = await _publicityRepository.GetBusinessCategoriesAsync(cancellationToken);
                return Result<List<BusinessCategoryLookupDto>>.Success(categories);
            }
            catch (Exception ex)
            {
                return Result<List<BusinessCategoryLookupDto>>.Failure($"Error al obtener las categorías de negocios: {ex.Message}");
            }
        }
    }
}