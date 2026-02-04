using System.Reflection;
using System.Xml.Linq;

namespace MaskAL.Governance.Services;

public class GovernanceService
{
    private readonly string _solutionPath;

    public GovernanceService(string solutionPath)
    {
        _solutionPath = solutionPath;
    }

    public List<ProjectReference> GetProjectReferences()
    {
        var references = new List<ProjectReference>();
        var projectFiles = Directory.GetFiles(_solutionPath, "*.csproj", SearchOption.AllDirectories);

        foreach (var projectFile in projectFiles)
        {
            try
            {
                var doc = XDocument.Load(projectFile);
                var projectName = Path.GetFileNameWithoutExtension(projectFile);
                var projectRefs = doc.Descendants("ProjectReference")
                    .Select(pr => Path.GetFileNameWithoutExtension(pr.Attribute("Include")?.Value ?? ""))
                    .Where(name => !string.IsNullOrEmpty(name))
                    .ToList();

                if (projectRefs.Any())
                {
                    references.Add(new ProjectReference
                    {
                        ProjectName = projectName,
                        Dependencies = projectRefs
                    });
                }
            }
            catch { }
        }

        return references;
    }

    public List<ADRInfo> GetADRs()
    {
        var adrs = new List<ADRInfo>();
        var adrPath = Path.Combine(_solutionPath, "MaskAL.Governance", "ArchitectureDecisionRecords");

        if (Directory.Exists(adrPath))
        {
            var adrFiles = Directory.GetFiles(adrPath, "*.cs", SearchOption.AllDirectories);
            foreach (var file in adrFiles)
            {
                var fileName = Path.GetFileNameWithoutExtension(file);
                adrs.Add(new ADRInfo
                {
                    Id = $"ADR-{adrs.Count + 1:D3}",
                    Title = fileName.Replace("_", " "),
                    Status = "Active",
                    FilePath = file,
                    Date = File.GetCreationTime(file).ToString("yyyy-MM")
                });
            }
        }

        return adrs;
    }

    public List<FolderInfo> GetFolderStructure()
    {
        var folders = new List<FolderInfo>();
        var directories = Directory.GetDirectories(_solutionPath, "MaskAL.*", SearchOption.TopDirectoryOnly)
            .Concat(Directory.GetDirectories(_solutionPath, "MaskAl_*", SearchOption.TopDirectoryOnly));

        foreach (var dir in directories)
        {
            var dirName = Path.GetFileName(dir);
            var layer = DetermineLayer(dirName);
            var purpose = DeterminePurpose(dirName);

            folders.Add(new FolderInfo
            {
                Layer = layer,
                Path = dirName + "/",
                Purpose = purpose
            });
        }

        return folders.OrderBy(f => GetLayerOrder(f.Layer)).ToList();
    }

    private string DetermineLayer(string dirName)
    {
        if (dirName.Contains("UI")) return "Presentation";
        if (dirName.Contains("Edge")) return "Edge/Gateway";
        if (dirName.Contains("Domain")) return "Domain";
        if (dirName.Contains("Infrastructure")) return "Infrastructure";
        if (dirName.Contains("Application")) return "Application";
        if (dirName.Contains("Governance")) return "Governance";
        if (dirName.Contains("Cloud")) return "Cloud Platform";
        if (dirName.Contains("AI")) return "AI Platform";
        if (dirName.Contains("Data")) return "Data Platform";
        return "Other";
    }

    private string DeterminePurpose(string dirName)
    {
        return dirName switch
        {
            var n when n.Contains("UI") => "ASP.NET MVC Presentation Layer",
            var n when n.Contains("Edge") => "API Gateway, Security, Rate Limiting",
            var n when n.Contains("Trading") => "Trading Domain Logic",
            var n when n.Contains("Market") => "Market Data Domain",
            var n when n.Contains("News") => "News Aggregation Domain",
            var n when n.Contains("Cloud") => "Cloud Simulation Management",
            var n when n.Contains("AI") => "AI & Sentiment Analysis",
            var n when n.Contains("Data") => "Data Platform & Analytics",
            var n when n.Contains("Governance") => "Standards, ADRs, Compliance",
            _ => "Supporting Module"
        };
    }

    private int GetLayerOrder(string layer)
    {
        return layer switch
        {
            "Governance" => 0,
            "Presentation" => 1,
            "Edge/Gateway" => 2,
            "Application" => 3,
            "Domain" => 4,
            "Infrastructure" => 5,
            _ => 99
        };
    }
}

public class ProjectReference
{
    public string ProjectName { get; set; } = "";
    public List<string> Dependencies { get; set; } = new();
}

public class ADRInfo
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string Date { get; set; } = "";
}

public class FolderInfo
{
    public string Layer { get; set; } = "";
    public string Path { get; set; } = "";
    public string Purpose { get; set; } = "";
}
