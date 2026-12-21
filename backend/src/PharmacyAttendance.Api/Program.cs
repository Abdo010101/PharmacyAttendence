using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;
using PharmacyAttendance.Api.Middleware;
using PharmacyAttendance.Api.OpenApi;
using PharmacyAttendance.Application;
using PharmacyAttendance.Application.Common.Interfaces;
using PharmacyAttendance.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration).WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IJwtTokenService>((options, jwt) =>
    {
        options.TokenValidationParameters = jwt.GetValidationParameters();
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("OwnerOnly", p => p.RequireRole("Owner"));
    options.AddPolicy("ManagerOrOwner", p => p.RequireRole("Owner", "Manager"));
    options.AddPolicy("AttendanceRole", p => p.RequireRole("Employee", "Manager"));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, PharmacyAttendance.Api.Services.CurrentUser>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Pharmacy Attendance API", Version = "v1" });

    // SRS §10.1 API conventions.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "JWT access token (docs/SRS.md §10.1): `Authorization: Bearer <access_token>`.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.OperationFilter<SrsSecurityOperationFilter>();
});
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapHangfireDashboard("/hangfire");

app.Run();

public partial class Program;
