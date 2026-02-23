using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenskyHRM.Data;
using OpenskyHRM.Models;
using OpenskyHRM.Models.Tenant;
using OpenskyHRM.Models.ViewModels;

namespace OpenskyHRM.Controllers
{
    public class EmployeeManagementController : Controller
    {
        private readonly TenantDbContextFactory _tenantDbContextFactory;
        private readonly MasterDbContext _masterContext;

        public EmployeeManagementController(TenantDbContextFactory tenantDbContextFactory, MasterDbContext masterContext)
        {
            _tenantDbContextFactory = tenantDbContextFactory;
            _masterContext = masterContext;
        }

        public IActionResult Index()
        {
            // Check if user is logged in
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("CompanyId")))
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        public IActionResult AddEmployee()
        {
            // Check if user is logged in
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("CompanyId")))
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetEmployees(int page = 1, int pageSize = 10)
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                if (string.IsNullOrEmpty(companyDbName))
                {
                    return Json(new { success = false, message = "Session expired" });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);
                
                // Get total count
                var totalCount = await context.Employees.CountAsync();
                
                if (totalCount == 0)
                {
                    return Json(new { success = true, data = new List<object>(), totalCount = 0, page, pageSize, totalPages = 0 });
                }
                
                // Get employees with pagination
                var employees = await context.Employees
                    .OrderBy(e => e.EmployeeId)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(e => new
                    {
                        Id = e.EmployeeId,
                        e.FirstName,
                        e.LastName,
                        FullName = e.FirstName + " " + e.LastName,
                        e.Email,
                        e.Phone,
                        e.Department,
                        e.Position,
                        e.HireDate,
                        e.IsActive
                    })
                    .ToListAsync();

                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return Json(new { success = true, data = employees, totalCount, page, pageSize, totalPages });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateEmployee([FromBody] EmployeeDto dto)
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                if (string.IsNullOrEmpty(companyDbName))
                {
                    return Json(new { success = false, message = "Session expired" });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);

                var employee = new Employee
                {
                    FirstName = dto.FirstName,
                    LastName = dto.LastName,
                    Email = dto.Email,
                    Phone = dto.Phone,
                    Department = dto.Department,
                    Position = dto.Position,
                    HireDate = dto.HireDate,
                    IsActive = dto.IsActive,
                    CreatedDate = DateTime.UtcNow
                };

                context.Employees.Add(employee);
                await context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateEmployee([FromBody] EmployeeDto dto)
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                if (string.IsNullOrEmpty(companyDbName))
                {
                    return Json(new { success = false, message = "Session expired" });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);

                var employee = await context.Employees.FindAsync(dto.Id);
                if (employee == null)
                {
                    return Json(new { success = false, message = "Employee not found" });
                }

                employee.FirstName = dto.FirstName;
                employee.LastName = dto.LastName;
                employee.Email = dto.Email;
                employee.Phone = dto.Phone;
                employee.Department = dto.Department;
                employee.Position = dto.Position;
                employee.HireDate = dto.HireDate;
                employee.IsActive = dto.IsActive;
                employee.UpdatedDate = DateTime.UtcNow;

                await context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteEmployee([FromBody] DeleteRequest request)
        {
            try
            {
                var companyDbName = HttpContext.Session.GetString("CompanyDatabase");
                if (string.IsNullOrEmpty(companyDbName))
                {
                    return Json(new { success = false, message = "Session expired" });
                }

                using var context = _tenantDbContextFactory.CreateContext(companyDbName);

                var employee = await context.Employees.FindAsync(request.Id);
                if (employee == null)
                {
                    return Json(new { success = false, message = "Employee not found" });
                }

                context.Employees.Remove(employee);
                await context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class EmployeeDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Department { get; set; }
        public string? Position { get; set; }
        public DateTime? HireDate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class DeleteRequest
    {
        public int Id { get; set; }
    }
}
