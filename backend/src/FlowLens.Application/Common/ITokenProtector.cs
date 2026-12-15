namespace FlowLens.Application.Common;

/// <summary>Encrypts provider tokens and webhook secrets before they are stored (ASP.NET Core Data Protection).</summary>
public interface ITokenProtector
{
    string Protect(string plainText);

    string Unprotect(string protectedText);
}
