using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using TicketWebApp.Models.DTOs;
using static TicketWebApp.Models.DTOs.CommentDtos;

namespace TicketWebApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CommentsController : ControllerBase
    {
        private readonly ICommentService _comments;
        private readonly ComplaintContext _ctx;

        public CommentsController(ICommentService comments, ComplaintContext ctx)
        {
            _comments = comments;
            _ctx = ctx;
        }

        private long CurrentUserIdOr(long fallback = 1)
        {
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return long.TryParse(id, out var uid) ? uid : fallback;
        }

        private static bool IsStaff(string roleName)
            => string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase)
               || string.Equals(roleName, "Agent", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Add a comment to a ticket. isInternal is allowed only for Agent/Admin.
        /// The caller is identified by X-User-Id (dev-only) or claims (later).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Add(
            [FromBody] CommentCreateDto dto,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // Who is posting? (dev: header; prod: claims)
            var postedByUserId = xUserId ?? CurrentUserIdOr();

            // Validate user exists and get their role from DB (authoritative)
            var user = await _ctx.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == postedByUserId && u.IsActive);
            if (user == null)
                return Unauthorized("User not found or inactive.");

            var roleName = user.Role?.Name ?? "User";
            var isStaff = IsStaff(roleName);

            // Optional: Ensure ticket exists and the poster is allowed to comment (creator, assignee, or staff)
            var ticket = await _ctx.Tickets.FirstOrDefaultAsync(t => t.Id == dto.TicketId);
            if (ticket == null) return NotFound("Ticket not found.");

            var isCreator = ticket.CreatedByUserId == postedByUserId;
            var isAssignee = ticket.CurrentAssigneeUserId == postedByUserId;

            if (!(isCreator || isAssignee || isStaff))
                return Forbid("You are not allowed to comment on this ticket.");

            // Enforce internal-note rule: only staff can create internal comments
            if (dto.IsInternal && !isStaff)
            {
                // Either reject:
                ModelState.AddModelError(nameof(dto.IsInternal),
                    "Only Agents/Admins can add internal comments.");
                return ValidationProblem(ModelState);

                // Or force public:
                // dto.IsInternal = false;
            }

            var res = await _comments.AddAsync(postedByUserId, dto);
            return Ok(res);
        }

        /// <summary>
        /// Get comments for a ticket. Internal comments are hidden for non-staff.
        /// </summary>
        [HttpGet("ticket/{ticketId:long}")]
        public async Task<IActionResult> GetByTicket(
            long ticketId,
            [FromHeader(Name = "X-User-Id")] long? xUserId = null)
        {
            // Identify caller
            var requesterId = xUserId ?? CurrentUserIdOr();

            // Get user & role (authoritative)
            var user = await _ctx.Users.Include(u => u.Role)
                                       .FirstOrDefaultAsync(u => u.Id == requesterId && u.IsActive);
            var roleName = user?.Role?.Name ?? "User";
            var isStaff = user != null && IsStaff(roleName);

            // Optional: also allow ticket creator and current assignee to see all public comments
            var ticket = await _ctx.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
            if (ticket == null) return NotFound("Ticket not found.");

            var isCreator = ticket.CreatedByUserId == requesterId;
            var isAssignee = ticket.CurrentAssigneeUserId == requesterId;

            var list = await _comments.GetByTicketAsync(ticketId);

            // Hide internal comments for non-staff
            if (!isStaff)
            {
                list = list.Where(c => !c.IsInternal).ToList();
            }

            // (Optional) If you also want to restrict even public comments to only participants, uncomment:
            // if (!(isCreator || isAssignee || isStaff))
            //     return Forbid("You are not allowed to view comments for this ticket.");

            return Ok(list);
        }
    }
}