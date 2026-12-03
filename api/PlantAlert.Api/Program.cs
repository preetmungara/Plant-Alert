using System.Text.Json.Serialization;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PlantAlert.Api.Auth;
using PlantAlert.Api.Data;
using PlantAlert.Api.Endpoints;
using PlantAlert.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var auth = (builder.Configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions()).Validate();
builder.Services.AddSingleton(auth);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = auth.Issuer,
        ValidAudience = auth.Audience,
        IssuerSigningKey = auth.Key,
        NameClaimType = "name",
        RoleClaimType = "role"
    };
});
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
    {
        ["Bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" }
    };
    document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
    return Task.CompletedTask;
}));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Sql")));

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
builder.Services.AddHttpClient<AlertNotifier>(client => client.Timeout = TimeSpan.FromSeconds(10));

if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor();
}

builder.Services.AddSingleton<ChangeFeed>();
builder.Services.AddHostedService<AlertEvaluatorService>();

if (builder.Configuration.GetValue("Simulator:Enabled", true))
{
    builder.Services.AddHostedService<SimulatorService>();
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Plant Alert API");
        options.HeadContent = "<script>const media = window.matchMedia.bind(window); window.matchMedia = (query) => query.includes(\"dark\") ? { matches: false, media: query, addEventListener() {}, removeEventListener() {} } : media(query);</script>";
    });
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (HealthCheckService health) =>
        (await health.CheckHealthAsync()).Status == HealthStatus.Healthy ? Results.Text("Healthy") : Results.Text("Unhealthy", statusCode: 503))
    .AllowAnonymous().WithTags("Live updates and health");
app.MapGet("/api/events", (ChangeFeed feed, CancellationToken cancellationToken) =>
    TypedResults.ServerSentEvents(feed.Subscribe(cancellationToken), "changed")).WithTags("Live updates and health");
app.MapAuthEndpoints();
app.MapMachineEndpoints();
app.MapAlertEndpoints();
app.MapMaintenanceEndpoints();

app.Run();

public partial class Program;
