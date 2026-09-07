using Application.DTOs.Authentication;
using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Review.Queries
{
    // Definición del Record para la Query paginada de moderación
    public record GetPagedCommentsQuery(CommentFilterRequestDto Filter)
        : IRequest<Result<PagedResultDto<CommentModerationDto>>>;

    // Manejador (Handler) de la Query
    public class GetPagedCommentsQueryHandler
        : IRequestHandler<GetPagedCommentsQuery, Result<PagedResultDto<CommentModerationDto>>>
    {
        private readonly IReviewRepository _reviewRepository;

        public GetPagedCommentsQueryHandler(IReviewRepository reviewRepository)
        {
            _reviewRepository = reviewRepository;
        }

        public async Task<Result<PagedResultDto<CommentModerationDto>>> Handle(
            GetPagedCommentsQuery request,
            CancellationToken cancellationToken)
        {
            try
            {
                // Invocamos al repositorio de reseñas
                var pagedComments = await _reviewRepository.GetPagedCommentsAsync(request.Filter);

                // Retornamos el resultado envuelto en tu wrapper estructurado Result<T>
                return Result<PagedResultDto<CommentModerationDto>>.Success(pagedComments);
            }
            catch (Exception ex)
            {
                return Result<PagedResultDto<CommentModerationDto>>.Failure(
                    $"Error al listar las reseñas para moderación: {ex.Message}");
            }
        }
    }
}