using System.Diagnostics;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

// CORS DEV
builder.Services.AddCors(o =>
{
    o.AddPolicy("Dev", p => p
        .AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader());
});

// HttpClient vers l'API distante
builder.Services.AddHttpClient("target", c =>
{
    c.BaseAddress = new Uri("https://b0s0kwos00g48ow8cg0skg4w.89.116.111.143.sslip.io");
    c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
});

var app = builder.Build();
app.UseCors("Dev");

// Ping pour vérifier que l'app tourne
app.MapGet("/", () => Results.Ok(new { ok = true, service = "ApiProxy" }));

// Helpers
static string BuildUrl(string path, IQueryCollection q)
{
    Debug.Assert(!string.IsNullOrWhiteSpace(path));
    if (q.Count == 0) return path;
    var pairs = new List<string>(q.Count);
    foreach (var k in q.Keys) pairs.Add($"{k}={Uri.EscapeDataString(q[k]!)}");
    return $"{path}?{string.Join("&", pairs)}";
}

static async Task<IResult> ForwardGet(IHttpClientFactory f, string path, IQueryCollection q)
{
    var http = f.CreateClient("target");
    var url = BuildUrl(path, q);
    var resp = await http.GetAsync(url);
    if (!resp.IsSuccessStatusCode) return Results.StatusCode((int)resp.StatusCode);
    var body = await resp.Content.ReadAsStringAsync();
    var ct = resp.Content.Headers.ContentType?.ToString() ?? "application/json; charset=utf-8";
    return Results.Content(body, ct);
}

// Routes proxy
app.MapGet("/api/inscriptions", (IHttpClientFactory f, HttpRequest r) => ForwardGet(f, "/inscriptions", r.Query));
app.MapGet("/api/notes", (IHttpClientFactory f, HttpRequest r) => ForwardGet(f, "/notes", r.Query));
app.MapGet("/api/cours", (IHttpClientFactory f, HttpRequest r) => ForwardGet(f, "/cours", r.Query));

app.Run();
