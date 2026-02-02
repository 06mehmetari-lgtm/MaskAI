namespace MaskAL.Edge.ApiGateway.Routing;
public class RouteDefinition { public string RouteId { get; set; } = string.Empty; public string Pattern { get; set; } = string.Empty; public string TargetService { get; set; } = string.Empty; public bool IsPublic { get; set; } }
