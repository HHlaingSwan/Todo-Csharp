using GrpcService1.Components;
using GrpcService1.Data;
using GrpcService1.Repositories;
using GrpcService1.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ──────────────────────────────────────
// 1. Register gRPC services
// ──────────────────────────────────────
builder.Services.AddGrpc();

// ──────────────────────────────────────
// 2. Register Blazor interactive server components
// ──────────────────────────────────────
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// ──────────────────────────────────────
// 3. Register database (Entity Framework Core + PostgreSQL)
// ──────────────────────────────────────
builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseNpgsql("Host=localhost;Database=todoapp;Username=todoapp;Password=todoapp123"));

// ──────────────────────────────────────
// 4. Register application services
// ──────────────────────────────────────
builder.Services.AddScoped<TodoRepository>();
builder.Services.AddScoped<TodoService>();

// ──────────────────────────────────────
// 5. Build the application
// ──────────────────────────────────────
var app = builder.Build();

// ──────────────────────────────────────
// 6. Auto-apply pending database migrations on startup
// ──────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
    db.Database.Migrate();
}

// ──────────────────────────────────────
// 7. Middleware pipeline
// ──────────────────────────────────────
app.UseStaticFiles();
app.UseAntiforgery();

// ──────────────────────────────────────
// 8. Map endpoints
// ──────────────────────────────────────
app.MapGrpcService<TodoService>();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// ──────────────────────────────────────
// 9. Start the server
// ──────────────────────────────────────
app.Run();
