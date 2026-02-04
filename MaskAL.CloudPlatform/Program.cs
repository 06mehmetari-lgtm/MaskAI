using Microsoft.EntityFrameworkCore;
using MaskAL.CloudPlatform.Infrastructure.Persistence;
using MaskAL.CloudPlatform.Domain.Repositories;
using MaskAL.CloudPlatform.Infrastructure.Persistence.Repositories;
using MaskAL.CloudPlatform.Infrastructure.Messaging;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// 1. Add Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSignalR();

// 2. Database (SQL Server as requested)
builder.Services.AddDbContext<CloudDbContext>(options =>
    options.UseSqlServer("Server=.;Database=MaskAL_Cloud;Trusted_Connection=True;TrustServerCertificate=True;"));

// 3. MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

// 4. Repositories
builder.Services.AddScoped<ISimulationRepository, SimulationRepository>();

var app = builder.Build();

// 5. Middleware Pipeline
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapHub<SystemStatusHub>("/systemStatus");

app.MapGet("/", () => "MaskAL Cloud Platform API Running 🚀");

app.Run();