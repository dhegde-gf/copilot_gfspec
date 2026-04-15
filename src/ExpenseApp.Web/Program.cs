using ExpenseApp.Infrastructure;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;

var builder = WebApplication.CreateBuilder(args);

// ─── Authentication & Authorization ────────────────────────────────────────
builder.Services
    .AddMicrosoftIdentityWebAppAuthentication(builder.Configuration)
    .EnableTokenAcquisitionToCallDownstreamApi()
    .AddInMemoryTokenCaches();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Expense.Approve", policy =>
        policy.RequireRole("Expense.Approve"));
    options.AddPolicy("Expense.Admin", policy =>
        policy.RequireRole("Expense.Admin"));
});

// ─── EF Core + Infrastructure ──────────────────────────────────────────────
builder.Services.AddInfrastructure(builder.Configuration);

// ─── Application services ──────────────────────────────────────────────────
builder.Services.AddScoped<ExpenseApp.Application.Services.ReceiptValidator>();
builder.Services.AddScoped<ExpenseApp.Application.Services.ExpenseService>();
builder.Services.AddScoped<ExpenseApp.Application.Services.AdminSyncService>();
builder.Services.AddScoped<ExpenseApp.Application.Services.ApprovalService>();

// ─── Razor Pages + MVC + Swagger ───────────────────────────────────────────
builder.Services.AddRazorPages()
    .AddMicrosoftIdentityUI();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ExpenseApp API", Version = "v1" });
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
});

// ─── Problem Details (RFC 7807) ────────────────────────────────────────────
builder.Services.AddProblemDetails();

var app = builder.Build();

// ─── Middleware ────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "ExpenseApp API v1"));
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapControllers();

app.Run();
