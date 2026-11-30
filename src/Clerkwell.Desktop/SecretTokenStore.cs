using Clerkwell.Data;
using Clerkwell.Xero.Auth;

namespace Clerkwell.Desktop;

/// <summary>A sign-in's refresh token kept in the app's secret store (Credential Manager on Windows) under a name.</summary>
public sealed class SecretTokenStore(ISecretStore secrets, string name) : ITokenStore
{
    public string? ReadRefreshToken() => secrets.Read(name);
    public void WriteRefreshToken(string refreshToken) => secrets.Write(name, refreshToken);
    public void Clear() => secrets.Delete(name);
}
