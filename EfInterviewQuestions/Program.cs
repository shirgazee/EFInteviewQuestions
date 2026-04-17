using System.Text.Json.Serialization;
using EfInterviewQuestions.Data;
using EfInterviewQuestions.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
    options.UseLazyLoadingProxies();
    if (builder.Environment.IsDevelopment())
    {
        options.EnableSensitiveDataLogging();
        options.EnableDetailedErrors();
    }
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SeedData.Initialize(db);
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapNPlusOneEndpoints();
app.MapLoadingEndpoints();
app.MapQueryableEndpoints();
app.MapConcurrencyEndpoints();
app.MapTrackingEndpoints();
app.MapFindVsFirstEndpoints();
app.MapInheritanceEndpoints();
app.MapUnitOfWorkEndpoints();
app.MapDapperVsEfEndpoints();

app.Run();
