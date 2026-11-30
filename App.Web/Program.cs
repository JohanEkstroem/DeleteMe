using App.Application.Todos;
using App.Application.Administration;
using App.Infrastructure.Identity;
using App.Infrastructure.Persistence;
using App.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.FluentUI.AspNetCore.Components;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("TodoDatabase")
    ?? throw new InvalidOperationException("The TodoDatabase connection string is missing.");

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddFluentUIComponents();
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TodoService>();
builder.Services.AddScoped<AdminManagementService>();
builder.Services.AddScoped<IAdminAccess, CurrentAdminAccess>();
builder.Services.AddScoped<IAdminUserRepository, IdentityAdminUserRepository>();
builder.Services.AddScoped<IdentitySeeder>();
builder.Services.AddDbContextFactory<TodoDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<ITodoRepository, EfTodoRepository>();
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;

        // Password settings - for demo purposes, we are using very weak password requirements
        options.Password.RequiredLength = 3;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
        
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<TodoDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<TodoDbContext>>();
    await using var dbContext = await dbContextFactory.CreateDbContextAsync();
    await dbContext.Database.MigrateAsync();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider
        .GetRequiredService<IdentitySeeder>()
        .SeedAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    var componentPath = context.Request.Path.Value switch
    {
        string path when path.Equals("/Identity/Account/Login", StringComparison.OrdinalIgnoreCase) => "/login",
        string path when path.Equals("/Identity/Account/Register", StringComparison.OrdinalIgnoreCase) => "/register",
        string path when path.Equals("/Identity/Account/Manage", StringComparison.OrdinalIgnoreCase) => "/account",
        string path when path.Equals("/Identity/Account/Logout", StringComparison.OrdinalIgnoreCase) => "/",
        _ => null
    };

    if (componentPath is not null)
    {
        context.Response.Redirect($"{componentPath}{context.Request.QueryString}");
        return;
    }

    await next();
});
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    branch => branch.Use(async (context, next) =>
    {
        context.Response.Headers.CacheControl = "no-store";
        await next();
    }));

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();
app.MapStaticAssets();
app.MapRazorComponents<App.Web.Components.App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(App.Web.Client.Components.Pages.Home).Assembly)
    .AllowAnonymous();

app.Run();
