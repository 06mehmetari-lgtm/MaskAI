using Microsoft.AspNetCore.Mvc;

namespace MaskAl_UI.Controllers;

public class GovernanceController : Controller
{
    public IActionResult Index()
    {
        var governanceData = new
        {
            ADRs = new[]
            {
                new { Id = "ADR-001", Title = "Clean Architecture Adoption", Status = "Accepted", Date = "2024-01" },
                new { Id = "ADR-002", Title = "CQRS Pattern for Commands", Status = "Accepted", Date = "2024-02" },
                new { Id = "ADR-003", Title = "Edge Layer for Security", Status = "Accepted", Date = "2024-03" },
                new { Id = "ADR-004", Title = "SignalR for Real-time", Status = "Accepted", Date = "2024-03" }
            },
            Standards = new[]
            {
                new { Category = "Naming", Rule = "PascalCase for classes, methods", Example = "MarketDataProvider" },
                new { Category = "Naming", Rule = "camelCase for parameters, variables", Example = "userName, totalPrice" },
                new { Category = "Naming", Rule = "Interfaces start with I", Example = "IRepository, IService" },
                new { Category = "Architecture", Rule = "Domain-driven design", Example = "Entities, ValueObjects, Aggregates" },
                new { Category = "Architecture", Rule = "Dependency Injection", Example = "Constructor injection preferred" },
                new { Category = "Security", Rule = "Edge layer authentication", Example = "AuthEnforcementMiddleware" }
            },
            FolderStructure = new[]
            {
                new { Layer = "Presentation", Path = "MaskAl_UI/", Purpose = "ASP.NET MVC UI" },
                new { Layer = "Edge/Gateway", Path = "MaskAL.Edge/", Purpose = "Security, Rate Limiting" },
                new { Layer = "Domain", Path = "MaskAL.Domain.*/", Purpose = "Business Logic" },
                new { Layer = "Infrastructure", Path = "*/Infrastructure/", Purpose = "External Dependencies" },
                new { Layer = "Application", Path = "*/Application/", Purpose = "Use Cases, Services" },
                new { Layer = "Governance", Path = "MaskAL.Governance/", Purpose = "Standards, ADRs" }
            }
        };

        return View(governanceData);
    }
}
