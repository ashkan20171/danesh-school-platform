using System.Net.Http.Json;
using DaneshSchool.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DaneshSchool.API.Services;

public sealed class ExpoPushService(SchoolDbContext db, IHttpClientFactory clients, ILogger<ExpoPushService> logger)
{
    private sealed record ExpoMessage(string To, string Title, string Body, string Sound, string ChannelId, object Data);

    public async Task<int> SendToUsersAsync(IEnumerable<int> userIds, string title, string body, string? targetUrl, CancellationToken ct)
    {
        var ids = userIds.Distinct().ToArray();
        if (ids.Length == 0) return 0;
        var tokens = await db.MobileDevices.AsNoTracking()
            .Where(x => ids.Contains(x.UserId) && x.RevokedAtUtc == null)
            .Select(x => x.ExpoPushToken).Distinct().ToListAsync(ct);
        if (tokens.Count == 0) return 0;

        var client = clients.CreateClient("ExpoPush");
        var accepted = 0;
        foreach (var batch in tokens.Chunk(100))
        {
            var messages = batch.Select(token => new ExpoMessage(token, title, body, "default", "school-updates", new { targetUrl })).ToArray();
            try
            {
                using var response = await client.PostAsJsonAsync("https://exp.host/--/api/v2/push/send", messages, ct);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Expo push gateway returned HTTP {StatusCode}", (int)response.StatusCode);
                    continue;
                }
                var result = await response.Content.ReadFromJsonAsync<ExpoTicketResponse>(cancellationToken: ct);
                accepted += result?.Data?.Count(x => x.Status == "ok") ?? 0;
            }
            catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException)
            {
                logger.LogWarning(ex, "Could not deliver a mobile push batch.");
            }
        }
        return accepted;
    }

    private sealed class ExpoTicketResponse { public List<ExpoTicket>? Data { get; set; } }
    private sealed class ExpoTicket { public string? Status { get; set; } }
}
