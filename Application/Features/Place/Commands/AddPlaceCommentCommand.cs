using Application.DTOs.Places;
using Application.Interfaces;
using Application.Wrappers;
using MediatR;

namespace Application.Features.Place.Commands
{
    public record AddPlaceCommentCommand(AddCommentRequestDto CommentDto) : IRequest<Result<bool>>;

    public class AddPlaceCommentCommandHandler : IRequestHandler<AddPlaceCommentCommand, Result<bool>>
    {
        private readonly IPlaceRepository _placeRepository;

        public AddPlaceCommentCommandHandler(IPlaceRepository placeRepository)
        {
            _placeRepository = placeRepository;
        }

        public async Task<Result<bool>> Handle(AddPlaceCommentCommand request, CancellationToken cancellationToken)
        {
            try
            {
                var success = await _placeRepository.AddPlaceCommentAsync(request.CommentDto);
                return Result<bool>.Success(success);
            }
            catch (Exception ex)
            {
                return Result<bool>.Failure($"Error al registrar tu opinión: {ex.Message}");
            }
        }
    }
}