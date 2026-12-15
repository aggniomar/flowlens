using FlowLens.Application.Projects;
using FlowLens.Application.Validation;
using FluentAssertions;

namespace FlowLens.UnitTests.Validation;

public sealed class ProjectRequestValidatorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_IsInvalid(string name)
    {
        var result = new CreateProjectRequestValidator().Validate(new CreateProjectRequest(name, null));

        result.Errors.Should().Contain(e => e.PropertyName == "Name");
    }

    [Fact]
    public void Create_WithTooLongDescription_IsInvalid()
    {
        var result = new CreateProjectRequestValidator().Validate(new CreateProjectRequest("Projet", new string('a', 501)));

        result.Errors.Should().Contain(e => e.PropertyName == "Description");
    }

    [Fact]
    public void Update_WithNothingToChange_IsValid()
    {
        var result = new UpdateProjectRequestValidator().Validate(new UpdateProjectRequest(null, null));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Update_WithEmptyName_IsInvalid()
    {
        var result = new UpdateProjectRequestValidator().Validate(new UpdateProjectRequest("", null));

        result.Errors.Should().Contain(e => e.PropertyName == "Name");
    }
}
