using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Review.Commands
{
    // Record para ejecutar la aprobación (cambio a estado 2)
    public record ApproveCommentCommand(int IdComment) : IRequest<Result<bool>>;

    // Handler desacoplado
    public class ApproveCommentCommandHandler : IRequestHandler<ApproveCommentCommand, Result<bool>>
    {
        private readonly IReviewRepository _reviewRepository;

        public ApproveCommentCommandHandler(IReviewRepository reviewRepository)
        {
            _reviewRepository = reviewRepository;
        }

        public async Task<Result<bool>> Handle(ApproveCommentCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var success = await _reviewRepository.ApproveCommentAsync(request.IdComment);

                if (!success)
                {
                    return Result<bool>.Failure("No se encontró la reseña especificada o no se pudo actualizar.");
                }

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al aprobar la reseña: {ex.Message}");
            }
        }
    }
}