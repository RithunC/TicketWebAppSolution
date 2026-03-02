using Microsoft.EntityFrameworkCore;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using TicketWebApp.Models;
using TicketWebApp.Models.DTOs;
using TicketWebApp.Models.Common;
using static TicketWebApp.Models.DTOs.TicketAssignmentDtos;
using static TicketWebApp.Models.DTOs.TicketDtos;

namespace TicketWebApp.Services
{
    public class TicketService : ITicketService
    {

        private readonly ComplaintContext _ctx;
        private readonly IRepository<long, Ticket> _ticketRepo;
        private readonly IRepository<long, TicketAssignment> _assignmentRepo;
        private readonly IRepository<long, TicketStatusHistory> _statusHistoryRepo;

        public TicketService(
            ComplaintContext ctx,
            IRepository<long, Ticket> ticketRepo,
            IRepository<long, TicketAssignment> assignmentRepo,
            IRepository<long, TicketStatusHistory> statusHistoryRepo)
        {
            _ctx = ctx;
            _ticketRepo = ticketRepo;
            _assignmentRepo = assignmentRepo;
            _statusHistoryRepo = statusHistoryRepo;
        }

        public async Task<TicketResponseDto> CreateAsync(long createdByUserId, TicketCreateDto dto)
        {

            var statusNewId = await _ctx.Statuses
                            .Where(s => s.Name == "New")
                            .Select(s => s.Id)
                            .FirstAsync();

            var ticket = new Ticket
            {
                DepartmentId = dto.DepartmentId,
                CategoryId = dto.CategoryId,
                PriorityId = dto.PriorityId,
                StatusId = statusNewId,
                Title = dto.Title,
                Description = dto.Description,
                DueAt = dto.DueAt,
                CreatedByUserId = createdByUserId,
                CreatedAt = DateTime.UtcNow
            };

            await _ticketRepo.Add(ticket);

         

            var created = await _ctx.Tickets
                .Include(t => t.Priority).Include(t => t.Status)
                .Include(t => t.Department).Include(t => t.Category)
                .Include(t => t.CreatedBy).Include(t => t.CurrentAssignee)
                .FirstAsync(t => t.Id == ticket.Id);

            return ToResponse(created);
        }

        public async Task<TicketResponseDto?> GetAsync(long id)
        {
            var t = await _ctx.Tickets
                .Include(x => x.Priority).Include(x => x.Status)
                .Include(x => x.Department).Include(x => x.Category)
                .Include(x => x.CreatedBy).Include(x => x.CurrentAssignee)
                .FirstOrDefaultAsync(x => x.Id == id);

            return t == null ? null : ToResponse(t);
        }

        public async Task<PagedResult<TicketListItemDto>> QueryAsync(TicketQueryDto q)
        {
            var query = _ctx.Tickets
                .Include(t => t.Priority)
                .Include(t => t.Status)
                .Include(t => t.Department)
                .Include(t => t.Category)
                .Include(t => t.CurrentAssignee)
                .Include(t => t.CreatedBy)
                .AsQueryable();

            if (q.DepartmentId.HasValue) query = query.Where(t => t.DepartmentId == q.DepartmentId);

            if (q.CategoryId.HasValue) query = query.Where(t => t.CategoryId == q.CategoryId);
            if (q.PriorityId.HasValue) query = query.Where(t => t.PriorityId == q.PriorityId);
            if (q.StatusId.HasValue) query = query.Where(t => t.StatusId == q.StatusId);
            if (q.CreatedByUserId.HasValue) query = query.Where(t => t.CreatedByUserId == q.CreatedByUserId);
            if (q.AssigneeUserId.HasValue) query = query.Where(t => t.CurrentAssigneeUserId == q.AssigneeUserId);
            if (q.CreatedFrom.HasValue) query = query.Where(t => t.CreatedAt >= q.CreatedFrom);
            if (q.CreatedTo.HasValue) query = query.Where(t => t.CreatedAt <= q.CreatedTo);

            query = (q.SortBy?.ToLower()) switch
            {
                "priority" => q.Desc ? query.OrderBy(t => t.Priority!.Rank).ThenByDescending(t => t.CreatedAt)
                                     : query.OrderByDescending(t => t.Priority!.Rank).ThenBy(t => t.CreatedAt),
                "dueat" => q.Desc ? query.OrderByDescending(t => t.DueAt) : query.OrderBy(t => t.DueAt),
                _ => q.Desc ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt)
            };

            var total = await query.CountAsync();
            var items = await query.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
                .Select(t => new TicketListItemDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Priority = t.Priority!.Name,
                    PriorityRank = t.Priority!.Rank,
                    Status = t.Status!.Name,
                    Department = t.Department != null ? t.Department.Name : null,
                    Category = t.Category != null ? t.Category.Name : null,
                    CreatedBy = t.CreatedBy!.DisplayName,

                    Assignee = t.CurrentAssignee != null ? t.CurrentAssignee.DisplayName : null,
                    CreatedAt = t.CreatedAt,
                    DueAt = t.DueAt
                }).ToListAsync();

            return new PagedResult<TicketListItemDto>
            {
                Items = items,
                TotalCount = total,
                Page = q.Page,
                PageSize = q.PageSize
            };
        }

        public async Task<TicketResponseDto?> UpdateAsync(long id, TicketUpdateDto dto)
        {
            var t = await _ctx.Tickets.FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return null;

            if (dto.DepartmentId.HasValue) t.DepartmentId = dto.DepartmentId;
            if (dto.CategoryId.HasValue) t.CategoryId = dto.CategoryId;
            if (dto.PriorityId.HasValue) t.PriorityId = dto.PriorityId.Value;

            if (!string.IsNullOrWhiteSpace(dto.Title)) t.Title = dto.Title!;
            if (dto.Description != null) t.Description = dto.Description;
            if (dto.DueAt.HasValue) t.DueAt = dto.DueAt;

            t.UpdatedAt = DateTime.UtcNow;
            await _ticketRepo.Update(t.Id, t);

            return await GetAsync(id);
        }

        public async Task<bool> UpdateStatusAsync(long id, long changedByUserId, TicketStatusUpdateDto dto)
        {
            var t = await _ctx.Tickets.FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return false;

            var old = t.StatusId;
            t.StatusId = dto.NewStatusId;
            t.UpdatedAt = DateTime.UtcNow;

            await _ticketRepo.Update(t.Id, t);
            await _statusHistoryRepo.Add(new TicketStatusHistory
            {
                TicketId = id,
                OldStatusId = old,
                NewStatusId = dto.NewStatusId,

                ChangedByUserId = changedByUserId,
                ChangedAt = DateTime.UtcNow,
                Note = dto.Note
            });

            return true;
        }

        public async Task<TicketAssignmentResponseDto?> AssignAsync(long id, long assignedByUserId, TicketAssignRequestDto dto)
        {
            var t = await _ctx.Tickets.Include(x => x.Status).FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return null;

            // Close current assignment if any
            var current = await _ctx.TicketAssignments
                .Where(a => a.TicketId == id && a.UnassignedAt == null)
                .OrderByDescending(a => a.AssignedAt)
                .FirstOrDefaultAsync();

            if (current != null)
            {
                current.UnassignedAt = DateTime.UtcNow;
                await _assignmentRepo.Update(current.Id, current);
            }

            var assignment = new TicketAssignment
            {
                TicketId = id,
                AssignedToUserId = dto.AssignedToUserId,
                AssignedByUserId = assignedByUserId,
                AssignedAt = DateTime.UtcNow,
                Note = dto.Note
            };
            await _assignmentRepo.Add(assignment);

            t.CurrentAssigneeUserId = dto.AssignedToUserId;
            await _ticketRepo.Update(t.Id, t); // NOTE: lowercase update? Ensure your Repository has Update(key,item)

            // If you want to ensure status moves to In Progress on manual assign:
            var inProgress = await _ctx.Statuses.FirstOrDefaultAsync(s => s.Name == "In Progress");

            if (inProgress != null && t.StatusId != inProgress.Id)
            {
                var oldStatusId = t.StatusId;
                t.StatusId = inProgress.Id;
                await _ticketRepo.Update(t.Id, t);

                await _statusHistoryRepo.Add(new TicketStatusHistory
                {
                    TicketId = t.Id,
                    OldStatusId = oldStatusId,
                    NewStatusId = inProgress.Id,
                    ChangedByUserId = assignedByUserId,
                    ChangedAt = DateTime.UtcNow,
                    Note = "Status moved to In Progress on assignment"
                });
            }

            var assignee = await _ctx.Users.FirstOrDefaultAsync(u => u.Id == dto.AssignedToUserId);

            return new TicketAssignmentResponseDto

            {
                Id = assignment.Id,
                TicketId = id,
                AssignedToUserId = dto.AssignedToUserId,
                AssignedToName = assignee?.DisplayName ?? "",
                AssignedByUserId = assignedByUserId,
                AssignedByName = "", // fill from JWT later
                AssignedAt = assignment.AssignedAt,
                UnassignedAt = assignment.UnassignedAt,
                Note = assignment.Note
            };
        }

        private static TicketResponseDto ToResponse(Ticket t) => new TicketResponseDto
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            DepartmentId = t.DepartmentId,
            DepartmentName = t.Department?.Name,
            CategoryId = t.CategoryId,
            CategoryName = t.Category?.Name,
            PriorityId = t.PriorityId,
            PriorityName = t.Priority?.Name ?? "",
            PriorityRank = t.Priority?.Rank ?? 0,
            StatusId = t.StatusId,

            StatusName = t.Status?.Name ?? "",
            CreatedByUserId = t.CreatedByUserId,
            CreatedByUserName = t.CreatedBy?.UserName ?? "",
            CurrentAssigneeUserId = t.CurrentAssigneeUserId,
            CurrentAssigneeUserName = t.CurrentAssignee?.UserName,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            DueAt = t.DueAt
        };

    }
}
