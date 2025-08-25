using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using Waracle.HotelBooking.Api;
using Waracle.HotelBooking.Application;
using Waracle.HotelBooking.Infrastructure.Data;
using Waracle.HotelBooking.Infrastructure.Repositories;
using FluentValidation;
using Waracle.HotelBooking.Api.Controllers;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

// Controllers + versioning + explorer
builder.Services.AddControllers();
// Register THIS validator explicitly
builder.Services.AddTransient<IValidator<CreateBookingRequest>, CreateBookingRequestValidator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApiVersioning(o =>
{
    o.DefaultApiVersion = new ApiVersion(1, 0);
    o.AssumeDefaultVersionWhenUnspecified = true;
    o.ReportApiVersions = true;
});
builder.Services.AddVersionedApiExplorer(o =>
{
    o.GroupNameFormat = "'v'VVV";
    o.SubstituteApiVersionInUrl = true;
});

// EF Core (SQL Server + pooling + retries)
var cs = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContextPool<AppDbContext>(opt =>
{
    opt.UseSqlServer(cs, sql =>
    {
        sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
        sql.CommandTimeout(30);
    });
});

// DI
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IHotelRepository, HotelRepository>();
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<RulesRunner>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IQueryService, QueryService>();
builder.Services.AddValidatorsFromAssembly(typeof(IBookingService).Assembly);
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("db");
builder.Services.AddSwaggerGen();
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();

var app = builder.Build();

// Apply migrations on startup (production-style)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
app.UseSwagger();
app.UseSwaggerUI(o =>
{
    foreach (var d in provider.ApiVersionDescriptions)
        o.SwaggerEndpoint($"/swagger/{d.GroupName}/swagger.json", d.GroupName.ToUpperInvariant());
});
app.MapGet("/", () => Results.Redirect("/swagger"));


app.UseSerilogRequestLogging();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

public sealed class ValidationFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
            context.Result = new BadRequestObjectResult(new { errors });
        }
    }
    public void OnActionExecuted(ActionExecutedContext context) { }
}

public partial class Program { }
