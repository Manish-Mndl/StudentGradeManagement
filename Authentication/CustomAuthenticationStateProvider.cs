
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace StudentGradeManagement.Authentication;

public class CustomAuthenticationStateProvider
    : AuthenticationStateProvider
{
    private AuthenticationState _currentState =
        new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity())
        );

    public override Task<AuthenticationState>
        GetAuthenticationStateAsync()
    {
        return Task.FromResult(_currentState);
    }

    public void SignIn(string username)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, "Administrator")
        };

        var identity = new ClaimsIdentity(
            claims,
            "CustomAuthentication"
        );

        var user = new ClaimsPrincipal(identity);

        _currentState = new AuthenticationState(user);

        NotifyAuthenticationStateChanged(
            Task.FromResult(_currentState)
        );
    }

    public void SignOut()
    {
        var user = new ClaimsPrincipal(
            new ClaimsIdentity()
        );

        _currentState = new AuthenticationState(user);

        NotifyAuthenticationStateChanged(
            Task.FromResult(_currentState)
        );
    }
}
