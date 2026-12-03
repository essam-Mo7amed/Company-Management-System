using System;
using System.Collections.Generic;

namespace Company_Management_System.Models;

public partial class Employee
{
    public int EmployeeId { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string Gender { get; set; } = null!;

    public DateOnly? BirthDate { get; set; }

    public decimal Salary { get; set; }

    public int DepartmentId { get; set; }

    public string Email { get; set; } = null!;

    public virtual Department Department { get; set; } = null!;
}
