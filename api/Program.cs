using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using TaskApi.Data;
using TaskApi.Models;
using TaskApi.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Structured logging (logs every HTTP request + status code)
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console());

// 2. OpenAPI, Health Checks, ProblemDetails
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();

// 3. EF Core (SQLite so data survives API restart)
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// 4. DI for TaskService
builder.Services.AddScoped<ITaskService, TaskService>();

// 5. JWT Authentication & Role Authorization
var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"]!;
var jwtAudience = builder.Configuration["Jwt:Audience"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});

// 6. CORS for Angular dev server
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("Angular", p =>
        p.WithOrigins("http://localhost:4200")
         .AllowAnyHeader()
         .AllowAnyMethod());
});

var app = builder.Build();

// Consistent ProblemDetails JSON for unhandled 500s
app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Detail = app.Environment.IsDevelopment() ? exception?.Message : null
        };
        context.Response.StatusCode = problem.Status.Value;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    });
});

// Consistent ProblemDetails JSON for status codes (400, 401, 403, 404)
app.UseStatusCodePages(async statusCodeContext =>
{
    var ctx = statusCodeContext.HttpContext;
    var problem = new ProblemDetails
    {
        Status = ctx.Response.StatusCode,
        Title = ctx.Response.StatusCode switch
        {
            400 => "Bad Request",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not Found",
            _ => "Error"
        }
    };
    ctx.Response.ContentType = "application/problem+json";
    await ctx.Response.WriteAsJsonAsync(problem);
});

app.UseSerilogRequestLogging();
app.UseCors("Angular");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // Serves /openapi/v1.json
}

app.UseAuthentication();
app.UseAuthorization();

// Apply migrations automatically on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
        db.Database.Migrate();
}

// Health Endpoint
app.MapHealthChecks("/health");

// Auth Endpoint (issues JWT for testing Admin vs User roles)
app.MapPost("/api/auth/token", (LoginRequest req) =>
{
    var claims = new[]
    {
        new Claim(ClaimTypes.Name, req.Username),
        new Claim(ClaimTypes.Role, req.Role) // "Admin" or "User"
    };
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: DateTime.UtcNow.AddHours(2),
        signingCredentials: creds
    );

    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
}).AllowAnonymous();

// Categories Endpoint
app.MapGet("/api/categories", async (ITaskService svc) =>
    Results.Ok(await svc.GetCategoriesAsync()))
    .RequireAuthorization();

// Task CRUD Endpoints
var tasks = app.MapGroup("/api/tasks").RequireAuthorization();

tasks.MapGet("/", async (TaskItemStatus? status, int page = 1, int pageSize = 10, ITaskService svc = null!) =>
    Results.Ok(await svc.GetTasksAsync(status, page, pageSize)));

tasks.MapGet("/{id:int}", async (int id, ITaskService svc) =>
{
    var task = await svc.GetByIdAsync(id);
    return task is null
        ? Results.Problem(statusCode: 404, title: "Task not found", detail: $"Task {id} was not found.")
        : Results.Ok(task);
});

tasks.MapPost("/", async (CreateTaskRequest req, ITaskService svc) =>
{
    if (string.IsNullOrWhiteSpace(req.Title))
        return Results.Problem(statusCode: 400, title: "Validation failed", detail: "Title is required.");

    var (task, error) = await svc.CreateAsync(req);
    if (error is not null)
        return Results.Problem(statusCode: 400, title: "Validation failed", detail: error);

    return Results.Created($"/api/tasks/{task!.Id}", task);
});

tasks.MapPut("/{id:int}", async (int id, UpdateTaskRequest req, ITaskService svc) =>
{
    if (string.IsNullOrWhiteSpace(req.Title))
        return Results.Problem(statusCode: 400, title: "Validation failed", detail: "Title is required.");

    var (task, error, notFound) = await svc.UpdateAsync(id, req);
    if (notFound)
        return Results.Problem(statusCode: 404, title: "Task not found", detail: $"Task {id} was not found.");
    if (error is not null)
        return Results.Problem(statusCode: 400, title: "Validation failed", detail: error);

    return Results.Ok(task);
});

tasks.MapDelete("/{id:int}", async (int id, ITaskService svc) =>
{
    var deleted = await svc.DeleteAsync(id);
    return deleted
        ? Results.Ok(new { message = $"Task {id} deleted." })
        : Results.Problem(statusCode: 404, title: "Task not found", detail: $"Task {id} was not found.");
}).RequireAuthorization("AdminOnly");

app.Run();

public partial class Program { }