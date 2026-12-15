namespace FlowLens.Application.Projects;

/// <summary>EF-14: a name (unique among the user's projects) and an optional description.</summary>
public sealed record CreateProjectRequest(string Name, string? Description);
