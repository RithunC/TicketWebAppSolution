using Microsoft.EntityFrameworkCore;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using static TicketWebApp.Models.DTOs.TicketAssignmentDtos;

namespace TicketWebApp.Services
{
    public class AutoAssignmentService : IAutoAssignmentService
    {

        private readonly ComplaintContext _ctx;
        private readonly ITicketService _ticketService;

        public AutoAssignmentService(ComplaintContext ctx, ITicketService ticketService)
        {
            _ctx = ctx; _ticketService = ticketService;
        }

        public async Task<TicketAssignmentResponseDto?> AutoAssignAsync(long ticketId, long assignedByUserId, TicketAutoAssignRequestDto? request = null)
        {
            var ticket = await _ctx.Tickets.Include(t => t.Status).FirstOrDefaultAsync(t => t.Id == ticketId);
            if (ticket == null) return null;

            var depId = request?.DepartmentId ?? ticket.DepartmentId;

            var agents = await _ctx.Users
                .Include(u => u.Role)
                .Where(u => u.IsActive && u.Role!.Name == "Agent" && (!depId.HasValue || u.DepartmentId == depId))
                .ToListAsync();

            if (agents.Count == 0) return null;

            var loads = new List<(long userId, int openCount)>();
            foreach (var a in agents)
            {
                var open = await _ctx.Tickets
                    .Include(t => t.Status)
                    .Where(t => t.CurrentAssigneeUserId == a.Id && !t.Status!.IsClosedState)
                    .CountAsync();

                loads.Add((a.Id, open));
            }

            var chosenId = loads.OrderBy(l => l.openCount).ThenBy(l => l.userId).First().userId;

            return await _ticketService.AssignAsync(ticketId, assignedByUserId, new TicketAssignRequestDto
            {
                AssignedToUserId = chosenId,
                Note = request?.Note ?? "Auto-assigned to least loaded agent"
            });
        }
        }
    }
