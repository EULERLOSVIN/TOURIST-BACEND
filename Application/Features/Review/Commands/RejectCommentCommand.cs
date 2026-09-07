using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Review.Commands
{
    // Record para ejecutar el rechazo (eliminación física)
    public record RejectCommentCommand(int IdComment) : IRequest<Result<bool>>;

    // Handler desacoplado
    public class RejectCommentCommandHandler : IRequestHandler<RejectCommentCommand, Result<bool>>
    {
        private readonly IReviewRepository _reviewRepository;

        public RejectCommentCommandHandler(IReviewRepository reviewRepository)
        {
            _reviewRepository = reviewRepository;
        }

        public async Task<Result<bool>> Handle(RejectCommentCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var success = await _reviewRepository.RejectCommentAsync(request.IdComment);

                if (!success)
                {
                    return Result<bool>.Failure("No se encontró la reseña especificada o ya fue eliminada.");
                }

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al rechazar/eliminar la reseña: {ex.Message}");
            }
        }
    }
}