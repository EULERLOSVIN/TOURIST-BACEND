using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.DTOs.Publicity;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Publicity.Queries
{
    public record GetPagedBusinessesQuery(BusinessFilterRequestDto Filter) : IRequest<Result<PagedResultDto<BusinessDto>>>;

    public class GetPagedBusinessesQueryHandler : IRequestHandler<GetPagedBusinessesQuery, Result<PagedResultDto<BusinessDto>>>
    {
        private readonly IPublicityRepository _publicityRepository;

        public GetPagedBusinessesQueryHandler(IPublicityRepository publicityRepository)
        {
            _publicityRepository = publicityRepository;
        }

        public async Task<Result<PagedResultDto<BusinessDto>>> Handle(GetPagedBusinessesQuery request, CancellationToken cancellationToken)
        {
            try
            {
                var result = await _publicityRepository.GetPagedBusinessesAsync(request.Filter);
                return Result<PagedResultDto<BusinessDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return Result<PagedResultDto<BusinessDto>>.Failure($"Error al listar los negocios patrocinados: {ex.Message}");
            }
        }
    }
}