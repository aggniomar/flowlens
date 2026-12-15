using FlowLens.Infrastructure.Email;
using FluentAssertions;

namespace FlowLens.UnitTests.Email;

public class EmailTemplateRendererTests
{
    [Theory]
    [InlineData("confirm-email")]
    [InlineData("reset-password")]
    public void Render_ReplacesPlaceholders(string template)
    {
        var html = new EmailTemplateRenderer().Render(template, new Dictionary<string, string>
        {
            ["FirstName"] = "Omar",
            ["Link"] = "http://localhost:5173/x?userId=1&token=abc",
        });

        html.Should().Contain("Omar").And.Contain("userId=1&amp;token=abc").And.NotContain("{{");
    }

    [Fact]
    public void Render_HtmlEncodesValues()
    {
        var html = new EmailTemplateRenderer().Render("confirm-email", new Dictionary<string, string>
        {
            ["FirstName"] = "<script>",
            ["Link"] = "http://localhost",
        });

        html.Should().Contain("&lt;script&gt;").And.NotContain("<script>");
    }
}
