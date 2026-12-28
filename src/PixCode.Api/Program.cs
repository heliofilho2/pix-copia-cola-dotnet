using PixCode;

var app = WebApplication.CreateBuilder(args).Build();

app.MapPost("/pix", (PixRequest request) => Try(() => new
{
    copiaECola = new PixPayload
    {
        Key = request.Key ?? "",
        MerchantName = request.Name ?? "",
        MerchantCity = request.City ?? "",
        Amount = request.Amount,
        TxId = string.IsNullOrWhiteSpace(request.TxId) ? "***" : request.TxId,
        Description = request.Description,
    }.ToString(),
}));

app.MapPost("/pix/read", (ReadRequest request) => Try(() => PixPayload.Parse(request.CopiaECola ?? "")));

app.Run();

static IResult Try(Func<object> action)
{
    try { return Results.Ok(action()); }
    catch (Exception e) when (e is ArgumentException or FormatException)
    {
        return Results.BadRequest(new { error = e.Message });
    }
}

internal sealed record PixRequest(string? Key, string? Name, string? City, decimal? Amount, string? TxId, string? Description);
internal sealed record ReadRequest(string? CopiaECola);
