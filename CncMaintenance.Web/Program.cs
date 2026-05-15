using CncMaintenance.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<MachineService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<MachineTypeService>();
builder.Services.AddScoped<LookupService>();
builder.Services.AddScoped<AlertService>();
builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<SparePartService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var isLoginPage = path.StartsWithSegments("/Account/Login");
    var isLogoutPage = path.StartsWithSegments("/Account/Logout");
    var isStaticFile = path.StartsWithSegments("/css")
        || path.StartsWithSegments("/js")
        || path.StartsWithSegments("/lib")
        || path.StartsWithSegments("/favicon.ico");

    if (!isLoginPage && !isStaticFile && context.Session.GetString("FullName") == null)
    {
        context.Response.Redirect("/Account/Login");
        return;
    }

    if (!isLoginPage && !isLogoutPage && !isStaticFile)
    {
        if (IsDeleteAction(path) && context.Session.GetInt32("RoleId") != 1)
        {
            context.Response.Redirect("/Home/AccessDenied");
            return;
        }

        var requiredPermission = GetRequiredPermission(path);
        if (requiredPermission != null && !HasPermission(context, requiredPermission))
        {
            context.Response.Redirect("/Home/AccessDenied");
            return;
        }
    }

    await next();
});
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static bool HasPermission(HttpContext context, string permissionCode)
{
    var permissions = context.Session.GetString("Permissions") ?? "";
    return permissions
        .Split('|', StringSplitOptions.RemoveEmptyEntries)
        .Contains(permissionCode, StringComparer.OrdinalIgnoreCase);
}

static string? GetRequiredPermission(PathString path)
{
    var segments = path.Value?
        .Trim('/')
        .Split('/', StringSplitOptions.RemoveEmptyEntries)
        ?? Array.Empty<string>();

    var controller = segments.Length > 0 ? segments[0] : "Home";
    var action = segments.Length > 1 ? segments[1] : "Index";

    return controller.ToLowerInvariant() switch
    {
        "home" => action.Equals("AccessDenied", StringComparison.OrdinalIgnoreCase) ? null : "DASHBOARD_VIEW",
        "machine" => IsReadAction(action) ? "MACHINE_VIEW" : "MACHINE_MANAGE",
        "machinetype" => IsReadAction(action) ? "MACHINE_VIEW" : "MACHINE_MANAGE",
        "alert" => action.Equals("Index", StringComparison.OrdinalIgnoreCase) ? "ALERT_VIEW" : "ALERT_MANAGE",
        "maintenance" => IsReadAction(action) ? "MAINTENANCE_VIEW" : "MAINTENANCE_MANAGE",
        "schedule" => action.Equals("CompleteMaintenance", StringComparison.OrdinalIgnoreCase)
            ? "MAINTENANCE_MANAGE"
            : IsReadAction(action) ? "SCHEDULE_VIEW" : "SCHEDULE_MANAGE",
        "sparepart" => IsReadAction(action) ? "SPAREPART_VIEW" : "SPAREPART_MANAGE",
        "user" => "USER_MANAGE",
        "role" => "ROLE_MANAGE",
        "audit" => "USER_MANAGE",
        "account" => null,
        _ => null
    };
}

static bool IsReadAction(string action)
{
    return action.Equals("Index", StringComparison.OrdinalIgnoreCase)
        || action.Equals("Details", StringComparison.OrdinalIgnoreCase);
}

static bool IsDeleteAction(PathString path)
{
    var segments = path.Value?
        .Trim('/')
        .Split('/', StringSplitOptions.RemoveEmptyEntries)
        ?? Array.Empty<string>();

    var action = segments.Length > 1 ? segments[1] : "";
    return action.Equals("Delete", StringComparison.OrdinalIgnoreCase);
}
