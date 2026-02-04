using Microsoft.AspNetCore.Mvc;
using MaskAL.Governance.Services;

namespace MaskAl_UI.Controllers;

public class GovernanceController : Controller
{
    private readonly GovernanceService _governanceService;

    public GovernanceController(IWebHostEnvironment env)
    {
        // Solution path is parent of UI project
        var solutionPath = Path.GetFullPath(Path.Combine(env.ContentRootPath, ".."));
        _governanceService = new GovernanceService(solutionPath);
    }

    public IActionResult Index()
    {
        var governanceData = new
        {
            ADRs = _governanceService.GetADRs(),
            ProjectReferences = _governanceService.GetProjectReferences(),
            FolderStructure = _governanceService.GetFolderStructure(),
            Standards = GetStandards() // Keep standards as they are conventions
        };

        return View(governanceData);
    }

    private static object[] GetStandards()
    {
        return new object[]
        {
            new { Category = "Naming", Rule = "PascalCase for classes, methods", Example = "MarketDataProvider" },
            new { Category = "Naming", Rule = "camelCase for parameters, variables", Example = "userName, totalPrice" },
            new { Category = "Naming", Rule = "Interfaces start with I", Example = "IRepository, IService" },
            new { Category = "Architecture", Rule = "Domain-driven design", Example = "Entities, ValueObjects, Aggregates" },
            new { Category = "Architecture", Rule = "Dependency Injection", Example = "Constructor injection preferred" },
            new { Category = "Security", Rule = "Edge layer authentication", Example = "AuthEnforcementMiddleware" }
        };
    }
}
