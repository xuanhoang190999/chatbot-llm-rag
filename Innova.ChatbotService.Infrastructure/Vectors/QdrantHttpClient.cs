using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Core.Models.Qdrants;
using Innova.ChatbotService.Core.Models.Vectors;
using Innova.ChatbotService.Shared.AppSettings;
using System.Net.Http.Json;

namespace Innova.ChatbotService.Infrastructure.Vectors;

public class QdrantHttpClient : IQdrantClient
{
    private readonly HttpClient _http;
    private readonly AppSetting _appSetting;
    private string? _activeCollection;
    public QdrantHttpClient(IHttpClientFactory f, AppSetting appSetting)
    {
        _appSetting = appSetting;
        _http = f.CreateClient(nameof(QdrantHttpClient));
        _http.BaseAddress = new Uri(appSetting.Qdrant.Endpoint.TrimEnd('/') + "/");
    }

    public async Task EnsureCollectionAsync(int vectorSize, CancellationToken ct = default)
    {
        var baseName = _appSetting.Qdrant.Collection;       // Example: "docs_basic"
        var name = $"{baseName}_{vectorSize}";              // -> "docs_basic_1536"
        _activeCollection = name;
        // check exists
        var check = await _http.GetAsync($"collections/{name}", ct);
        if (check.IsSuccessStatusCode) return;

        var body = new
        {
            vectors = new { size = vectorSize, distance = "Cosine" }
        };
        var resp = await _http.PutAsJsonAsync($"collections/{name}", body, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task UpsertAsync(IEnumerable<VecPoint> points, CancellationToken ct = default)
    {
        var name = _activeCollection ?? _appSetting.Qdrant.Collection;
        var payload = new
        {
            points = points.Select(p => new {
                id = p.Id,
                vector = p.Vector,
                payload = new { text = p.Text, source = p.Source }
            })
        };
        var resp = await _http.PutAsJsonAsync($"collections/{name}/points?wait=true", payload, ct);
        resp.EnsureSuccessStatusCode();
    }

    public async Task<List<VecHit>> SearchAsync(float[] query, int topK, CancellationToken ct = default)
    {
        var name = _activeCollection ?? _appSetting.Qdrant.Collection;
        var body = new
        {
            vector = query,
            limit = topK,
            with_payload = true
        };
        var resp = await _http.PostAsJsonAsync($"collections/{name}/points/search", body, ct);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<QdrantSearchResponse>(cancellationToken: ct);

        var results = new List<VecHit>();
        foreach (var r in json.Result)
        {
            results.Add(new VecHit(r.Id, r.Score, r.Payload.Text, r.Payload.Source));
        }
        return results;
    }
}
