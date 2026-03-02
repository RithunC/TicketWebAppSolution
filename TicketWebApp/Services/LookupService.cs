using Microsoft.EntityFrameworkCore;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using TicketWebApp.Models.DTOs;

namespace TicketWebApp.Services
{
    public class LookupService : ILookupService
    {

        private readonly ComplaintContext _ctx;
        public LookupService(ComplaintContext ctx) { _ctx = ctx; }

        public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync() =>
            await _ctx.Departments
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentDto { Id = d.Id, Name = d.Name })
                .ToListAsync();

        public async Task<IReadOnlyList<RoleDto>> GetRolesAsync() =>
            await _ctx.Roles
                .OrderBy(r => r.Name)
                .Select(r => new RoleDto { Id = r.Id, Name = r.Name })
                .ToListAsync();

        public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync() =>
            await _ctx.Categories
                .OrderBy(c => c.Name)
                .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, ParentCategoryId = c.ParentCategoryId, ParentCategoryName = c.ParentCategory != null ? c.ParentCategory.Name : null })
                .ToListAsync();

        public async Task<IReadOnlyList<PriorityDto>> GetPrioritiesAsync() =>
            await _ctx.Priorities
                .OrderBy(p => p.Rank)
                .Select(p => new PriorityDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Rank = p.Rank,
                    ColorHex = p.ColorHex
                })
                .ToListAsync();

        public async Task<IReadOnlyList<StatusDto>> GetStatusesAsync() =>
            await _ctx.Statuses
                .OrderBy(s => s.Name)
                .Select(s => new StatusDto { Id = s.Id, Name = s.Name, IsClosedState = s.IsClosedState })
                .ToListAsync();
    }

}

