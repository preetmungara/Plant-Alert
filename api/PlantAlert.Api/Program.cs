using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PlantAlert.Api.Data;
using PlantAlert.Api.Endpoints;
using PlantAlert.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Sql")));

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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Plant Alert API"));
}

app.MapMachineEndpoints();
app.MapAlertEndpoints();
app.MapMaintenanceEndpoints();

app.Run();
