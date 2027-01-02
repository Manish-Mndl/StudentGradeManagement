
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace StudentGradeManagement.Authentication;

public class CustomAuthenticationStateProvider
    : AuthenticationStateProvider
{
    private ClaimsPrincipal _currentUser =
        new ClaimsPrincipal(new ClaimsIdentity());

    public override Task<AuthenticationState>
        GetAuthenticationStateAsync()
    {
        return Task.FromResult(
            new AuthenticationState(_currentUser)
        );
    }

    public void SignIn(string username)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username)
        };

        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "CustomAuthentication"
        );

        _currentUser = new ClaimsPrincipal(identity);

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync()
        );
    }

    public void SignOut()
    {
        _currentUser = new ClaimsPrincipal(
            new ClaimsIdentity()
        );

        NotifyAuthenticationStateChanged(
            GetAuthenticationStateAsync()
        );
    }
}
