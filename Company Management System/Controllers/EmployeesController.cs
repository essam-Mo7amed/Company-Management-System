using Company_Management_System.DTOs;
using Company_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Company_Management_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly CompanyContext _context;

    public EmployeesController(CompanyContext context)
    {
        _context = context;
    }

    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var first = parts.Length > 0 ? parts[0] : string.Empty;
        var last = parts.Length > 1 ? parts[1] : "-";
        return (first, last);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetAll()
    {
        var employees = await _context.Employees
            .Include(e => e.Department)
            .Select(e => new EmployeeDto
            {
                Id = e.EmployeeId,
                Name = (e.FirstName + " " + e.LastName).Trim(),
                Email = e.Email,
                Salary = e.Salary,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department != null ? e.Department.DepartmentName : null
            })
            .ToListAsync();

        return Ok(employees);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> GetById(int id)
    {
        var employee = await _context.Employees
            .Include(e => e.Department)
            .Where(e => e.EmployeeId == id)
            .Select(e => new EmployeeDto
            {
                Id = e.EmployeeId,
                Name = (e.FirstName + " " + e.LastName).Trim(),
                Email = e.Email,
                Salary = e.Salary,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department != null ? e.Department.DepartmentName : null
            })
            .FirstOrDefaultAsync();

        if (employee is null)
            return NotFound(new { message = $"Employee with ID {id} was not found." });

        return Ok(employee);
    }

    [HttpGet("department/{departmentId:int}")]
    public async Task<ActionResult<IEnumerable<EmployeeDto>>> GetByDepartment(int departmentId)
    {
        var departmentExists = await _context.Departments.AnyAsync(d => d.DepartmentId == departmentId);
        if (!departmentExists)
            return NotFound(new { message = $"Department with ID {departmentId} was not found." });

        var employees = await _context.Employees
            .Include(e => e.Department)
            .Where(e => e.DepartmentId == departmentId)
            .Select(e => new EmployeeDto
            {
                Id = e.EmployeeId,
                Name = (e.FirstName + " " + e.LastName).Trim(),
                Email = e.Email,
                Salary = e.Salary,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department != null ? e.Department.DepartmentName : null
            })
            .ToListAsync();

        return Ok(employees);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<EmployeeDto>> Create([FromBody] CreateUpdateEmployeeDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var department = await _context.Departments.FindAsync(dto.DepartmentId);
        if (department is null)
            return BadRequest(new { message = $"Department with ID {dto.DepartmentId} does not exist." });

        var emailExists = await _context.Employees.AnyAsync(e => e.Email == dto.Email.Trim());
        if (emailExists)
            return BadRequest(new { message = "An employee with this email already exists." });

        var (firstName, lastName) = SplitName(dto.Name);

        var employee = new Employee
        {
            FirstName = firstName,
            LastName = lastName,
            Gender = "Not Specified",
            Email = dto.Email.Trim(),
            Salary = dto.Salary,
            DepartmentId = dto.DepartmentId
        };

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var result = new EmployeeDto
        {
            Id = employee.EmployeeId,
            Name = (employee.FirstName + " " + employee.LastName).Trim(),
            Email = employee.Email,
            Salary = employee.Salary,
            DepartmentId = employee.DepartmentId,
            DepartmentName = department.DepartmentName
        };

        return CreatedAtAction(nameof(GetById), new { id = employee.EmployeeId }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdateEmployeeDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var employee = await _context.Employees.FindAsync(id);
        if (employee is null)
            return NotFound(new { message = $"Employee with ID {id} was not found." });

        var departmentExists = await _context.Departments.AnyAsync(d => d.DepartmentId == dto.DepartmentId);
        if (!departmentExists)
            return BadRequest(new { message = $"Department with ID {dto.DepartmentId} does not exist." });

        var emailTakenByOther = await _context.Employees
            .AnyAsync(e => e.Email == dto.Email.Trim() && e.EmployeeId != id);
        if (emailTakenByOther)
            return BadRequest(new { message = "Another employee already uses this email." });

        var (firstName, lastName) = SplitName(dto.Name);

        employee.FirstName = firstName;
        employee.LastName = lastName;
        employee.Email = dto.Email.Trim();
        employee.Salary = dto.Salary;
        employee.DepartmentId = dto.DepartmentId;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _context.Employees.FindAsync(id);
        if (employee is null)
            return NotFound(new { message = $"Employee with ID {id} was not found." });

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}