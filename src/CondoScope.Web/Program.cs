using CondoScope.Application;
using CondoScope.Application.Ledger.Queries.GetLedger;
using CondoScope.Application.Statement.Pdf;
using CondoScope.Application.Statement.Queries;
using CondoScope.Persistence;
using CondoScope.Web.Components;
using CondoScope.Web.Infrastructure;
using MediatR;
using MudBlazor.Services;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

var culture = CultureInfo.GetCultureInfo("en-CA");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(GetLedgerQuery).Assembly));

var configuredPath =
    builder.Configuration.GetValue<string>("DATABASE_PATH") ??
    builder.Configuration.GetConnectionString("CondoScopeDb") ??
    "condoscope.db";

var dbPath = Path.GetFullPath(configuredPath, AppContext.BaseDirectory);

builder.Services.AddApplication();
builder.Services.AddPersistence($"Data Source={dbPath}");
builder.Services.AddMudServices();
builder.Services.AddHostedService<RecurringFeePostingService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();


var app = builder.Build();

await app.Services.ApplyPersistenceAsync();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapGet("/statement-pdf/{unitId}", async (string unitId, int? year, string? owner, IMediator mediator, IStatementPdfGenerator pdfGenerator) =>
{
    var today = DateOnly.FromDateTime(DateTime.Today);
    var reportYear = year ?? today.Year;
    if (reportYear < 1 || reportYear > today.Year)
        return Results.BadRequest("Invalid statement year.");

    var statementResult = await mediator.Send(new GetStatementQuery(unitId, reportYear, owner));
    if (statementResult.IsFailed)
        return Results.NotFound();

    var pdfBytes = pdfGenerator.Generate(statementResult.Value,
        reportYear == today.Year ? today : new DateOnly(reportYear, 12, 31));
    return Results.File(pdfBytes, "application/pdf");
});

app.Run();
