namespace FlowLens.Infrastructure.Options;

/// <summary>General application settings (section <c>App</c>).</summary>
public sealed class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Base URL of the frontend, used to build the links sent by e-mail.</summary>
    public string FrontendUrl { get; set; } = "http://localhost:5173";
}
