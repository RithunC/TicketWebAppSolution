using Microsoft.EntityFrameworkCore;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using TicketWebApp.Models;
using static TicketWebApp.Models.DTOs.CommentDtos;

namespace TicketWebApp.Services
{
    public class CommentService : ICommentService
    {
        private readonly ComplaintContext _ctx;
        private readonly IRepository<long, Comment> _commentRepo;

        public CommentService(ComplaintContext ctx, IRepository<long, Comment> commentRepo)
        {
            _ctx = ctx; _commentRepo = commentRepo;
        }

        public async Task<CommentResponseDto> AddAsync(long postedByUserId, CommentCreateDto dto)
        {
            var comment = new Comment
            {
                TicketId = dto.TicketId,
                PostedByUserId = postedByUserId,
                Body = dto.Body,
                IsInternal = dto.IsInternal,
                CreatedAt = DateTime.UtcNow
            };
            await _commentRepo.Add(comment);

            var by = await _ctx.Users.FirstOrDefaultAsync(u => u.Id == postedByUserId);
            return new CommentResponseDto

            {
                Id = comment.Id,
                TicketId = comment.TicketId,
                Body = comment.Body,
                IsInternal = comment.IsInternal,
                PostedByUserId = postedByUserId,
                PostedByName = by?.DisplayName ?? "",
                CreatedAt = comment.CreatedAt
            };
        }

        public async Task<IReadOnlyList<CommentResponseDto>> GetByTicketAsync(long ticketId)
        {
            var list = await _ctx.Comments
                .Include(c => c.PostedBy)
                .Where(c => c.TicketId == ticketId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return list.Select(c => new CommentResponseDto
            {
                Id = c.Id,
                TicketId = c.TicketId,
                Body = c.Body,
                IsInternal = c.IsInternal,
                PostedByUserId = c.PostedByUserId,

                PostedByName = c.PostedBy?.DisplayName ?? "",
                CreatedAt = c.CreatedAt
            }).ToList();
        }

    }
}
