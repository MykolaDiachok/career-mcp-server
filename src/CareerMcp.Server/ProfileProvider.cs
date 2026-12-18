using System.Text.Json;

namespace CareerMcp.Server;

public sealed class CareerOptions
{
    public string ProfileUrl { get; set; } = "https://mykoladiachok.github.io/react-cv/resume.json";
    public string? ProfileFile { get; set; }
    public string? AccessToken { get; set; }
    public int CacheDurationMinutes { get; set; } = 60;
}

public sealed record ProfileSnapshot(JsonElement Data, DateTimeOffset FetchedAt, bool IsStale);

public sealed class ProfileProvider(IHttpClientFactory factory, CareerOptions options)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ProfileSnapshot? _current;
    private const int MaxBytes = 2 * 1024 * 1024;

    public async Task<ProfileSnapshot> GetAsync(bool refresh, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!refresh && _current is { IsStale: false } cached &&
                DateTimeOffset.UtcNow - cached.FetchedAt < TimeSpan.FromMinutes(Math.Clamp(options.CacheDurationMinutes, 1, 1440)))
                return cached;
            try
            {
                byte[] bytes;
                if (!string.IsNullOrWhiteSpace(options.ProfileFile))
                {
                    if (new FileInfo(options.ProfileFile).Length > MaxBytes)
                        throw new InvalidDataException("Profile exceeds size limit.");
                    bytes = await File.ReadAllBytesAsync(options.ProfileFile, cancellationToken);
                }
                else
                {
                    if (!Uri.TryCreate(options.ProfileUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https")
                        throw new InvalidOperationException("Profile URL must be HTTPS.");
                    using var response = await factory.CreateClient("profile").GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var buffer = new MemoryStream();
                    var chunk = new byte[8192];
                    int read;
                    while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
                    {
                        if (buffer.Length + read > MaxBytes)
                            throw new InvalidDataException("Profile exceeds size limit.");
                        await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
                    }
                    bytes = buffer.ToArray();
                }
                if (bytes.Length > MaxBytes) throw new InvalidDataException("Profile exceeds size limit.");
                using var document = JsonDocument.Parse(bytes);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object ||
                    !root.TryGetProperty("schemaVersion", out var version) ||
                    version.ValueKind != JsonValueKind.String || version.GetString() != "1.0" ||
                    !root.TryGetProperty("profile", out var profile) || profile.ValueKind != JsonValueKind.Object ||
                    !profile.TryGetProperty("experiences", out var experiences) || experiences.ValueKind != JsonValueKind.Array)
                    throw new InvalidDataException("Expected CareerMCP profile schema 1.0.");
                _current = new(root.Clone(), DateTimeOffset.UtcNow, false);
                return _current;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or JsonException or InvalidOperationException or TaskCanceledException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_current is not null) return _current with { IsStale = true };
                throw new InvalidOperationException("Unable to load candidate profile. Verify the configured JSON endpoint or file.", ex);
            }
        }
        finally { _gate.Release(); }
    }
}
