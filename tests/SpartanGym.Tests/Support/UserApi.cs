using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SpartanGym.Tests.Support;

public static class UserApi
{
    public const string Sync = "/api/users/me/sync";
    public const string Me = "/api/users/me";
    public const string Users = "/api/users";
    public const string Summary = "/api/users/summary";

    public static Task<HttpResponseMessage> SendAsync(
        this HttpClient client, HttpMethod method, string url, string? token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        return client.SendAsync(request);
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }
}
