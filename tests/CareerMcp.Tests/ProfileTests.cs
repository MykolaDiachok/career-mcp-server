using System.Net;
using System.Text.Json;
using CareerMcp.Server;
using Xunit;

namespace CareerMcp.Tests;

public class ProfileTests
{
    const string Valid = """{"schemaVersion":1,"experiences":[],"skills":[],"projects":[{"id":"demo","name":"MCP prototype","skills":["MCP"],"maturity":"Prototype"}]}""";
    sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    sealed class Source : HttpMessageHandler, IHttpClientFactory
    {
        public string Body = Valid;
        public HttpStatusCode Status = HttpStatusCode.OK;
        public int Calls;
        public HttpClient CreateClient(string name) => new(this, false);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Body) });
        }
    }
    [Fact]
    public async Task LoadsWithMissingOptionalFieldsAndPreservesMaturity()
    {
        var provider = new ProfileProvider(new Source(), new(), new Clock());
        var snapshot = await provider.GetAsync(false, default);
        Assert.False(snapshot.IsStale);
        using var projects = JsonDocument.Parse(await CareerTools.GetProjects(provider, default));
        Assert.Equal("Prototype", projects.RootElement.GetProperty("data").GetProperty("portfolio")[0].GetProperty("maturity").GetString());
        using var matches = JsonDocument.Parse(await CareerTools.MatchRequirements(provider, default, ["MCP", "Kubernetes"]));
        var rows = matches.RootElement.GetProperty("data");
        Assert.Equal("Prototype", rows[0].GetProperty("evidence")[0].GetProperty("maturity").GetString());
        Assert.Equal("not_verified", rows[1].GetProperty("status").GetString());
    }
    [Theory]
    [InlineData("{")]
    [InlineData("{\"schemaVersion\":2,\"experiences\":[]}")]
    [InlineData("{\"schemaVersion\":\"1.0\",\"experiences\":[]}")]
    [InlineData("{\"schemaVersion\":1}")]
    public async Task RejectsInvalidContract(string body)
    {
        var provider = new ProfileProvider(new Source { Body = body }, new(), new Clock());
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetAsync(false, default));
    }
    [Fact]
    public async Task HttpFailureWithoutCacheFails()
    {
        var provider = new ProfileProvider(new Source { Status = HttpStatusCode.ServiceUnavailable }, new(), new Clock());
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetAsync(false, default));
    }
    [Fact]
    public async Task CacheExpiresAndRefreshFailureIsStaleThenRecovers()
    {
        var source = new Source(); var clock = new Clock();
        var provider = new ProfileProvider(source, new() { CacheDurationMinutes = 1 }, clock);
        var first = await provider.GetAsync(false, default);
        Assert.Same(first, await provider.GetAsync(false, default));
        Assert.Equal(1, source.Calls);
        clock.Now += TimeSpan.FromMinutes(2);
        source.Status = HttpStatusCode.ServiceUnavailable;
        Assert.True((await provider.GetAsync(false, default)).IsStale);
        Assert.True((await provider.GetAsync(true, default)).IsStale);
        source.Status = HttpStatusCode.OK;
        Assert.False((await provider.GetAsync(false, default)).IsStale);
        Assert.Equal(4, source.Calls);
    }
}
