using FlowLens.Application.Auth;
using FlowLens.Application.Validation;
using FluentAssertions;

namespace FlowLens.UnitTests.Validation;

public class RegisterRequestValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    private static RegisterRequest Valid() => new(
        "Yassir",
        "Ezzaari",
        "yassir@example.com",
        "Secret#2026",
        "Secret#2026",
        "0612345678",
        "Chef de projet",
        new CompanyDto("Acme", "Logiciel", "1-10", "Maroc", "Casablanca", "1 rue X", null, null));

    [Fact]
    public void Validate_CompleteRequest_IsValid() =>
        _validator.Validate(Valid()).IsValid.Should().BeTrue();

    [Theory]
    [InlineData("Sh1!")]
    [InlineData("nouppercase1!")]
    [InlineData("NOLOWERCASE1!")]
    [InlineData("NoDigits!!")]
    [InlineData("NoSpecial12")]
    public void Validate_PasswordMissingARule_IsInvalid(string password)
    {
        var request = Valid() with { Password = password, ConfirmPassword = password };

        _validator.Validate(request).Errors.Should().Contain(e => e.PropertyName == "Password");
    }

    [Fact]
    public void Validate_PasswordsDoNotMatch_IsInvalid() =>
        _validator.Validate(Valid() with { ConfirmPassword = "Other#2026" })
            .Errors.Should().Contain(e => e.PropertyName == "ConfirmPassword");

    [Fact]
    public void Validate_MissingCompany_IsInvalid() =>
        _validator.Validate(Valid() with { Company = null! })
            .Errors.Should().Contain(e => e.PropertyName == "Company");

    [Fact]
    public void Validate_UnknownCompanySize_IsInvalid() =>
        _validator.Validate(Valid() with { Company = Valid().Company with { Size = "huge" } })
            .Errors.Should().Contain(e => e.PropertyName == "Company.Size");

    [Fact]
    public void Validate_WebsiteNotHttp_IsInvalid() =>
        _validator.Validate(Valid() with { Company = Valid().Company with { Website = "ftp://acme.ma" } })
            .Errors.Should().Contain(e => e.PropertyName == "Company.Website");

    [Theory]
    [InlineData("abc")]
    [InlineData("06-12")]
    public void Validate_BadPhone_IsInvalid(string phone) =>
        _validator.Validate(Valid() with { Phone = phone })
            .Errors.Should().Contain(e => e.PropertyName == "Phone");
}
