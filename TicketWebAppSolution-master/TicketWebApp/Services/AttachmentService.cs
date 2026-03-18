using Microsoft.EntityFrameworkCore;
using TicketWebApp.Interfaces;
using TicketWebApp.Models;
using TicketWebApp.Models.DTOs;

namespace TicketWebApp.Services
{
    public class AttachmentService : IAttachmentService
    {
        private readonly IRepository<long, Attachment> _attachRepo;
        private readonly IRepository<long, User> _userRepo;

        public AttachmentService(
            IRepository<long, Attachment> attachRepo,
            IRepository<long, User> userRepo)
        {
            _attachRepo = attachRepo;
            _userRepo = userRepo;
        }

        public async Task<AttachmentResponseDto> UploadAsync(long ticketId, long uploadedByUserId, IFormFile file)
        {
            try
            {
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

                var by = await _userRepo.Get(uploadedByUserId);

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
            catch (Exception ex)
            {
                Console.WriteLine($"Error in AttachmentService.UploadAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IReadOnlyList<AttachmentResponseDto>> GetByTicketAsync(long ticketId)
        {
            try
            {
                var list = await _attachRepo.GetQueryable()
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
            catch (Exception ex)
            {
                Console.WriteLine($"Error in AttachmentService.GetByTicketAsync: {ex.Message}");
                throw;
            }
        }
    }
}