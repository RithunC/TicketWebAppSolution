using static TicketWebApp.Models.DTOs.CommentDtos;

namespace TicketWebApp.Interfaces
{
    public interface ICommentService
    {
        Task<CommentResponseDto> AddAsync(long postedByUserId, CommentCreateDto dto);
        Task<IReadOnlyList<CommentResponseDto>> GetByTicketAsync(long ticketId);

    }
}
