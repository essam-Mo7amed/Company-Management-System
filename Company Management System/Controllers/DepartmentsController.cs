using Company_Management_System.DTOs;
using Company_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Company_Management_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly CompanyContext _context;

    public DepartmentsController(CompanyContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DepartmentDto>>> GetAll()
    {
        var departments = await _context.Departments
            .Select(d => new DepartmentDto
            {
                Id = d.DepartmentId,
                Name = d.DepartmentName,
                Description = d.Location
            })
            .ToListAsync();

        return Ok(departments);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DepartmentDto>> GetById(int id)
    {
        var department = await _context.Departments
            .Where(d => d.DepartmentId == id)
            .Select(d => new DepartmentDto
            {
                Id = d.DepartmentId,
                Name = d.DepartmentName,
                Description = d.Location
            })
            .FirstOrDefaultAsync();

        if (department is null)
            return NotFound(new { message = $"Department with ID {id} was not found." });

        return Ok(department);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<DepartmentDto>> Create([FromBody] CreateUpdateDepartmentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var department = new Department
        {
            DepartmentName = dto.Name.Trim(),
            Location = dto.Description?.Trim() ?? string.Empty
        };

        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        var result = new DepartmentDto
        {
            Id = department.DepartmentId,
            Name = department.DepartmentName,
            Description = department.Location
        };

        return CreatedAtAction(nameof(GetById), new { id = department.DepartmentId }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdateDepartmentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var department = await _context.Departments.FindAsync(id);
        if (department is null)
            return NotFound(new { message = $"Department with ID {id} was not found." });

        department.DepartmentName = dto.Name.Trim();
        department.Location = dto.Description?.Trim() ?? string.Empty;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await _context.Departments.FindAsync(id);
        if (department is null)
            return NotFound(new { message = $"Department with ID {id} was not found." });

        var hasEmployees = await _context.Employees.AnyAsync(e => e.DepartmentId == id);
        if (hasEmployees)
            return BadRequest(new { message = "Cannot delete a department that still has employees." });

        _context.Departments.Remove(department);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}