using Microsoft.EntityFrameworkCore;
using TicketWebApp.Contexts;
using TicketWebApp.Interfaces;
using TicketWebApp.Models.DTOs;

namespace TicketWebApp.Services
{
    public class UserService : IUserService
    {

        private readonly ComplaintContext _ctx;
        public UserService(ComplaintContext ctx) { _ctx = ctx; }

        public async Task<UserLiteDto?> GetAsync(long id)
        {
            var u = await _ctx.Users.Include(x => x.Role).Include(x => x.Department).FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return null;
            return new UserLiteDto
            {
                Id = u.Id,
                DisplayName = u.DisplayName,
                UserName = u.UserName,
                RoleName = u.Role?.Name ?? "",
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department?.Name,
                IsActive = u.IsActive
            };
        }

        public async Task<IReadOnlyList<UserLiteDto>> GetAgentsAsync(int? departmentId = null)

        {
            var query = _ctx.Users.Include(u => u.Role).Include(u => u.Department)
                .Where(u => u.IsActive && u.Role!.Name == "Agent");
            if (departmentId.HasValue) query = query.Where(u => u.DepartmentId == departmentId);

            return await query
                .OrderBy(u => u.DisplayName)
                .Select(u => new UserLiteDto
                {
                    Id = u.Id,
                    DisplayName = u.DisplayName,
                    UserName = u.UserName,
                    RoleName = u.Role!.Name,
                    DepartmentId = u.DepartmentId,
                    DepartmentName = u.Department != null ? u.Department.Name : null,
                    IsActive = u.IsActive
                }).ToListAsync();
        }
    }
}
