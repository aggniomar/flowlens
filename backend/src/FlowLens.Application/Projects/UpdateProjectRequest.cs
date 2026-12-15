namespace FlowLens.Application.Projects;

/// <summary>EF-15: partial update. A null field is left unchanged; an empty description clears it.</summary>
public sealed record UpdateProjectRequest(string? Name, string? Description);
