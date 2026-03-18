using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TicketWebApp.Interfaces;

namespace TicketWebApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AttachmentsController : ControllerBase
    {
        private readonly IAttachmentService _attachments;

        public AttachmentsController(IAttachmentService attachments)
        {
            _attachments = attachments;
        }

        private long CurrentUserIdOr(long fallback = 1)
        {
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return long.TryParse(id, out var uid) ? uid : fallback;
        }

        // POST api/attachments/{ticketId}
        // Use multipart/form-data (form-data, key=file, type=File)
        [HttpPost("{ticketId:long}")]
        public async Task<IActionResult> Upload(
            long ticketId,
            IFormFile file,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null)
        {
            if (file == null || file.Length == 0)
                return BadRequest("File is required.");

#if DEBUG
            // In dev, require caller identity so we don't silently default to 1
            if (xUserId is null && !User.Identity?.IsAuthenticated == true)
                return BadRequest("X-User-Id header is required in development.");
#endif

            var currentUserId = xUserId ?? CurrentUserIdOr(1);

            var res = await _attachments.UploadAsync(ticketId, currentUserId, file);
            return Ok(res);
        }

        // GET api/attachments/{ticketId}
        [HttpGet("{ticketId:long}")]
        public async Task<IActionResult> GetByTicket(long ticketId)
        {
            var list = await _attachments.GetByTicketAsync(ticketId);
            return Ok(list);
        }
    }
}
