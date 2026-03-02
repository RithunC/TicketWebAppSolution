using TicketWebApp.Models.DTOs;


namespace TicketWebApp.Interfaces
{
    public interface IAttachmentService
    {
        Task<AttachmentResponseDto> UploadAsync(long ticketId, long uploadedByUserId, IFormFile file);
        Task<IReadOnlyList<AttachmentResponseDto>> GetByTicketAsync(long ticketId);

    }
}
