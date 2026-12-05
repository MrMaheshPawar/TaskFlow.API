using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using TaskFlow.API.Data;
using TaskFlow.API.Services;
using Microsoft.AspNetCore.Identity;
using TaskFlow.API.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Swagger + JWT Authorize Button Setup
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "TaskFlow API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Fakta tuza JWT token ithe paste kar."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// SQL Server + EF Core Connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register JwtService (Dependency Injection)
builder.Services.AddScoped<IJwtService, JwtService>();

// JWT Authentication Setup
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

var app = builder.Build();

// Live server var automatic Tables + Default Admin/Employee tayar karnyasathi
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.Users.Any())
    {
        var hasher = new PasswordHasher<User>();

        var admin = new User
        {
            FullName = "Mahesh Pawar",
            Email = "mahesh@taskflow.com",
            Role = "Admin"
        };
        admin.PasswordHash = hasher.HashPassword(admin, "Password@123");

        var employee = new User
        {
            FullName = "Rahul Sharma",
            Email = "rahul@taskflow.com",
            Role = "Employee"
        };
        employee.PasswordHash = hasher.HashPassword(employee, "Password@123");

        db.Users.AddRange(admin, employee);
        db.SaveChanges();

        db.TaskItems.AddRange(
            new TaskItem
            {
                Title = "Integrate JWT Authentication",
                Description = "Setup Bearer token and role claims",
                Priority = "High",
                Status = "InProgress",
                DueDate = DateTime.UtcNow.AddDays(5),
                AssignedToUserId = admin.Id
            },
            new TaskItem
            {
                Title = "Design Employee Dashboard",
                Description = "Create responsive Bootstrap 5 UI",
                Priority = "Medium",
                Status = "Pending",
                DueDate = DateTime.UtcNow.AddDays(7),
                AssignedToUserId = employee.Id
            }
        );
        db.SaveChanges();
    }
}

// Swagger local + live donhi thikani chalu rahil
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TaskFlow API v1");
    c.RoutePrefix = "swagger";
});

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();