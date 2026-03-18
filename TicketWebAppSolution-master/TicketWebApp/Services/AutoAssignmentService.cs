using Microsoft.EntityFrameworkCore;
using TicketWebApp.Interfaces;
using TicketWebApp.Models;
using static TicketWebApp.Models.DTOs.TicketAssignmentDtos;

namespace TicketWebApp.Services
{
    public class AutoAssignmentService : IAutoAssignmentService
    {
        private readonly ITicketService _ticketService;
        private readonly IRepository<long, Ticket> _ticketRepo;
        private readonly IRepository<long, User> _userRepo;

        public AutoAssignmentService(
            ITicketService ticketService,
            IRepository<long, Ticket> ticketRepo,
            IRepository<long, User> userRepo)
        {
            _ticketService = ticketService;
            _ticketRepo = ticketRepo;
            _userRepo = userRepo;
        }

        public async Task<TicketAssignmentResponseDto?> AutoAssignAsync(
            long ticketId,
            long assignedByUserId,
            TicketAutoAssignRequestDto? request = null)
        {
            try
            {
                var ticket = await _ticketRepo.GetQueryable()
                    .Include(t => t.Status)
                    .FirstOrDefaultAsync(t => t.Id == ticketId);
                if (ticket == null) return null;

                var depId = request?.DepartmentId ?? ticket.DepartmentId;

                var agents = await _userRepo.GetQueryable()
                    .Include(u => u.Role)
                    .Where(u => u.IsActive
                                && u.Role != null && u.Role.Name == "Agent"
                                && (!depId.HasValue || u.DepartmentId == depId))
                    .Select(u => new { u.Id })
                    .ToListAsync();

                if (agents.Count == 0) return null;

                var agentIds = agents.Select(a => a.Id).ToList();

                var openCounts = await _ticketRepo.GetQueryable()
                    .Include(t => t.Status)
                    .Where(t => t.CurrentAssigneeUserId != null
                                && agentIds.Contains(t.CurrentAssigneeUserId.Value)
                                && t.Status != null && !t.Status.IsClosedState)
                    .GroupBy(t => t.CurrentAssigneeUserId!.Value)
                    .Select(g => new { UserId = g.Key, OpenCount = g.Count() })
                    .ToListAsync();

                var loadDict = openCounts.ToDictionary(x => x.UserId, x => x.OpenCount);

                var chosenId = agents
                    .Select(a => new { a.Id, Open = loadDict.TryGetValue(a.Id, out var c) ? c : 0 })
                    .OrderBy(x => x.Open).ThenBy(x => x.Id)
                    .First().Id;

                return await _ticketService.AssignAsync(ticketId, assignedByUserId, new TicketAssignRequestDto
                {
                    AssignedToUserId = chosenId,
                    Note = request?.Note ?? "Auto-assigned to least loaded agent"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in AutoAssignmentService.AutoAssignAsync: {ex.Message}");
                throw;
            }
        }
    }
}