using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ImageLabApp.Inference;

public sealed class ModelUnavailableException : Exception
{
    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    public ModelUnavailableException(string message) : base(message) { }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}

public sealed class InferenceClient
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private readonly HttpClient _http;

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Constructores
    //******************************************************************
    //************************** begin region **************************
    //************************* Constructores **************************
    //******************************************************************

    public InferenceClient(string baseUrl, TimeSpan? timeout = null)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = timeout ?? TimeSpan.FromSeconds(30)
        };
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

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

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
