using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ImageLabApp.Inference;

/// <summary>Se lanza cuando el microservicio responde 503 (modelo no disponible).</summary>
public sealed class ModelUnavailableException : Exception
{
    public ModelUnavailableException(string message) : base(message) { }
}

/// <summary>
/// Cliente HTTP hacia el microservicio Python de inferencia (FastAPI + ultralytics).
/// Todos los métodos son asíncronos; los errores de red/timeouts se propagan como
/// HttpRequestException / TaskCanceledException para que la UI los muestre.
/// </summary>
public sealed class InferenceClient
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _http;

    public InferenceClient(string baseUrl, TimeSpan? timeout = null)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = timeout ?? TimeSpan.FromSeconds(30)
        };
    }

    public async Task<StatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var dto = await _http.GetFromJsonAsync<StatusDto>("/status", JsonOpts, ct);
        return dto ?? new StatusDto(new Dictionary<string, bool>());
    }

    public Task<ClassifyDto> ClassifyAsync(byte[] jpeg, CancellationToken ct = default)
        => PostImageAsync<ClassifyDto>("/classify", jpeg, ct);

    public Task<DetectDto> DetectAsync(byte[] jpeg, CancellationToken ct = default)
        => PostImageAsync<DetectDto>("/detect", jpeg, ct);

    public Task<SegmentDto> SegmentAsync(byte[] jpeg, CancellationToken ct = default)
        => PostImageAsync<SegmentDto>("/segment", jpeg, ct);

    private async Task<T> PostImageAsync<T>(string path, byte[] jpeg, CancellationToken ct)
    {
        using var content = new MultipartFormDataContent();
        var img = new ByteArrayContent(jpeg);
        img.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(img, "file", "frame.jpg");

        using var resp = await _http.PostAsync(path, content, ct);
        if (resp.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            string detail = await resp.Content.ReadAsStringAsync(ct);
            throw new ModelUnavailableException($"Modelo no disponible en el microservicio: {detail}");
        }
        resp.EnsureSuccessStatusCode();
        var dto = await resp.Content.ReadFromJsonAsync<T>(JsonOpts, ct);
        return dto ?? throw new InvalidOperationException("Respuesta vacía del microservicio.");
    }
}
