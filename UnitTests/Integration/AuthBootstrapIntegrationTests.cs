using System.Net;
using System.Net.Http.Json;
using Api.Dtos;

namespace UnitTests.Integration;

public class AuthBootstrapIntegrationTests
{
    [Fact]
    public async Task ProductionBootstrap_RequiresTokenAndOnlyCreatesFirstAccount()
    {
        const string bootstrapToken =
            "test-bootstrap-token-with-at-least-32-bytes";

        using var factory = new CustomWebApplicationFactory(
            environment: "Production",
            bootstrapToken: bootstrapToken);
        using var client = factory.CreateClient();

        var statusResponse = await client.GetAsync(
            "/api/auth/bootstrap-status");
        var status = await statusResponse.Content
            .ReadFromJsonAsync<BootstrapStatus>();

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.True(status?.CanBootstrap);

        var request = new BootstrapAccountingRequest
        {
            FirstName = "Accounting",
            LastName = "Administrator",
            Email = "accounting@example.com",
            EmploymentStartDate = new DateOnly(2026, 1, 1),
            Username = "accounting",
            Password = "AccountingBootstrapPassword2026!"
        };

        var unauthorizedResponse = await client.PostAsJsonAsync(
            "/api/auth/bootstrap-accounting",
            request);

        Assert.Equal(HttpStatusCode.NotFound, unauthorizedResponse.StatusCode);

        using var invalidTokenRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/bootstrap-accounting")
        {
            Content = JsonContent.Create(request)
        };
        invalidTokenRequest.Headers.Add(
            "X-Bootstrap-Token",
            "incorrect-bootstrap-token");

        var invalidTokenResponse = await client.SendAsync(
            invalidTokenRequest);

        Assert.Equal(
            HttpStatusCode.NotFound,
            invalidTokenResponse.StatusCode);

        using var validRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/bootstrap-accounting")
        {
            Content = JsonContent.Create(request)
        };
        validRequest.Headers.Add("X-Bootstrap-Token", bootstrapToken);

        var bootstrapResponse = await client.SendAsync(validRequest);
        Assert.Equal(HttpStatusCode.OK, bootstrapResponse.StatusCode);

        using var duplicateRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/auth/bootstrap-accounting")
        {
            Content = JsonContent.Create(request)
        };
        duplicateRequest.Headers.Add(
            "X-Bootstrap-Token",
            bootstrapToken);

        var duplicateResponse = await client.SendAsync(duplicateRequest);

        Assert.Equal(
            HttpStatusCode.Conflict,
            duplicateResponse.StatusCode);

        var finalStatusResponse = await client.GetAsync(
            "/api/auth/bootstrap-status");
        var finalStatus = await finalStatusResponse.Content
            .ReadFromJsonAsync<BootstrapStatus>();

        Assert.Equal(HttpStatusCode.OK, finalStatusResponse.StatusCode);
        Assert.False(finalStatus?.CanBootstrap);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                request.Username,
                request.Password
            });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task ProductionBootstrap_IsUnavailableWithoutConfiguredToken()
    {
        using var factory = new CustomWebApplicationFactory(
            environment: "Production");
        using var client = factory.CreateClient();

        var statusResponse = await client.GetAsync(
            "/api/auth/bootstrap-status");
        var status = await statusResponse.Content
            .ReadFromJsonAsync<BootstrapStatus>();

        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        Assert.False(status?.CanBootstrap);

        var response = await client.PostAsJsonAsync(
            "/api/auth/bootstrap-accounting",
            new BootstrapAccountingRequest
            {
                FirstName = "Accounting",
                LastName = "Administrator",
                Email = "accounting@example.com",
                EmploymentStartDate = new DateOnly(2026, 1, 1),
                Username = "accounting",
                Password = "AccountingBootstrapPassword2026!"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed class BootstrapStatus
    {
        public bool CanBootstrap { get; set; }
    }
}
