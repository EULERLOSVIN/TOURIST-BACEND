using Application.DTOs.Authentication;
using Application.DTOs.Places;

namespace Application.Interfaces
{
    public interface IReviewRepository
    {
        Task<PagedResultDto<CommentModerationDto>> GetPagedCommentsAsync(CommentFilterRequestDto filter);
        Task<bool> ApproveCommentAsync(int idComment);
        Task<bool> RejectCommentAsync(int idComment);
    }
}