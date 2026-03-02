using Microsoft.EntityFrameworkCore;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using TicketWebApp.Models.DTOs;
using TicketWebApp.Models;



namespace TicketWebApp.Services
{
    public class AttachmentService : IAttachmentService
    {

        private readonly ComplaintContext _ctx;
        private readonly IRepository<long, Attachment> _attachRepo;

        public AttachmentService(ComplaintContext ctx, IRepository<long, Attachment> attachRepo)
        {
            _ctx = ctx; _attachRepo = attachRepo;
        }

        public async Task<AttachmentResponseDto> UploadAsync(long ticketId, long uploadedByUserId, IFormFile file)
        {
            // You can change storage strategy later; for now save to local /wwwroot/uploads
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid()}_{file.FileName}";
            var fullPath = Path.Combine(folder, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var relPath = $"/uploads/{fileName}";
            var attachment = new Attachment
            {
                TicketId = ticketId,

                UploadedByUserId = uploadedByUserId,
                FileName = file.FileName,
                ContentType = file.ContentType,
                FileSizeBytes = file.Length,
                StoragePath = relPath,
                UploadedAt = DateTime.UtcNow
            };
            await _attachRepo.Add(attachment);

            var by = await _ctx.Users.FirstOrDefaultAsync(u => u.Id == uploadedByUserId);
            return new AttachmentResponseDto
            {
                Id = attachment.Id,
                TicketId = ticketId,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                FileSizeBytes = attachment.FileSizeBytes,
                StoragePath = attachment.StoragePath,
                UploadedByUserId = uploadedByUserId,
                UploadedByName = by?.DisplayName ?? "",
                UploadedAt = attachment.UploadedAt
            };
        }

        public async Task<IReadOnlyList<AttachmentResponseDto>> GetByTicketAsync(long ticketId)
        {
            var list = await _ctx.Attachments
                .Include(a => a.UploadedBy)
                .Where(a => a.TicketId == ticketId)
                .OrderByDescending(a => a.UploadedAt)
                .ToListAsync();

            return list.Select(a => new AttachmentResponseDto
            {
                Id = a.Id,
                TicketId = a.TicketId,
                FileName = a.FileName,
                ContentType = a.ContentType,
                FileSizeBytes = a.FileSizeBytes,
                StoragePath = a.StoragePath,
                UploadedByUserId = a.UploadedByUserId,
                UploadedByName = a.UploadedBy?.DisplayName ?? "",
                UploadedAt = a.UploadedAt
            }).ToList();
        }

    }
}
