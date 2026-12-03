using Company_Management_System.Models;
using Company_Management_System.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// 1. Register CompanyContext (Database First)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<CompanyContext>(options =>
    options.UseSqlServer(connectionString));

// 2. Register JWT Token Service & Password Hasher
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<JwtTokenService>();

// 3. Configure JWT Authentication
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"]
    ?? throw new InvalidOperationException("JWT Key is not configured.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Seed valid password hashes for sample users if needed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CompanyContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

    var adminUser = await db.Users.FirstOrDefaultAsync(u => u.Username == "admin");
    if (adminUser is null)
    {
        adminUser = new User { Username = "admin", Role = "Admin" };
        adminUser.PasswordHash = hasher.HashPassword(adminUser, "Admin@123");
        db.Users.Add(adminUser);
    }
    else if (adminUser.PasswordHash.StartsWith("TEMP_HASH"))
    {
        adminUser.PasswordHash = hasher.HashPassword(adminUser, "Admin@123");
    }

    var normalUser = await db.Users.FirstOrDefaultAsync(u => u.Username == "user1");
    if (normalUser is null)
    {
        normalUser = new User { Username = "user1", Role = "User" };
        normalUser.PasswordHash = hasher.HashPassword(normalUser, "User@123");
        db.Users.Add(normalUser);
    }
    else if (normalUser.PasswordHash.StartsWith("TEMP_HASH"))
    {
        normalUser.PasswordHash = hasher.HashPassword(normalUser, "User@123");
    }

    await db.SaveChangesAsync();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
