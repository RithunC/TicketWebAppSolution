using Microsoft.EntityFrameworkCore;
using TicketWebApp.Interfaces;
using TicketWebApp.Models;
using TicketWebApp.Models.DTOs;

namespace TicketWebApp.Services
{
    public class LookupService : ILookupService
    {
        private readonly IRepository<int, Department> _depRepo;
        private readonly IRepository<int, Role> _roleRepo;
        private readonly IRepository<int, Category> _categoryRepo;
        private readonly IRepository<int, Priority> _priorityRepo;
        private readonly IRepository<int, Status> _statusRepo;

        public LookupService(
            IRepository<int, Department> depRepo,
            IRepository<int, Role> roleRepo,
            IRepository<int, Category> categoryRepo,
            IRepository<int, Priority> priorityRepo,
            IRepository<int, Status> statusRepo)
        {
            _depRepo = depRepo;
            _roleRepo = roleRepo;
            _categoryRepo = categoryRepo;
            _priorityRepo = priorityRepo;
            _statusRepo = statusRepo;
        }

        public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync()
        {
            try
            {
                return await _depRepo.GetQueryable()
                    .OrderBy(d => d.Name)
                    .Select(d => new DepartmentDto { Id = d.Id, Name = d.Name })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in LookupService.GetDepartmentsAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IReadOnlyList<RoleDto>> GetRolesAsync()
        {
            try
            {
                return await _roleRepo.GetQueryable()
                    .OrderBy(r => r.Name)
                    .Select(r => new RoleDto { Id = r.Id, Name = r.Name })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in LookupService.GetRolesAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync()
        {
            try
            {
                return await _categoryRepo.GetQueryable()
                    .OrderBy(c => c.Name)
                    .Select(c => new CategoryDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        ParentCategoryId = c.ParentCategoryId,
                        ParentCategoryName = c.ParentCategory != null ? c.ParentCategory.Name : null
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in LookupService.GetCategoriesAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IReadOnlyList<PriorityDto>> GetPrioritiesAsync()
        {
            try
            {
                return await _priorityRepo.GetQueryable()
                    .OrderBy(p => p.Rank)
                    .Select(p => new PriorityDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Rank = p.Rank,
                        ColorHex = p.ColorHex
                    })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in LookupService.GetPrioritiesAsync: {ex.Message}");
                throw;
            }
        }

        public async Task<IReadOnlyList<StatusDto>> GetStatusesAsync()
        {
            try
            {
                return await _statusRepo.GetQueryable()
                    .OrderBy(s => s.Name)
                    .Select(s => new StatusDto { Id = s.Id, Name = s.Name, IsClosedState = s.IsClosedState })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in LookupService.GetStatusesAsync: {ex.Message}");
                throw;
            }
        }
    }
}