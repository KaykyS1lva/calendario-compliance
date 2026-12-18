using Calendario.Web;
using Calendario.Application;
using Calendario.Infrastructure;
using Calendario.Infrastructure.Identidade;
using Calendario.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Camadas
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Default")
    ?? "Server=(localdb)\\mssqllocaldb;Database=CalendarioDb;Trusted_Connection=True;MultipleActiveResultSets=true",
    builder.Configuration);

// Auth: cookie + papéis (Dono / Auxiliar)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AcessoNegado";
});

builder.Services.AddRazorPages();

var app = builder.Build();

// Banco: aplica migrations e semeia papéis (dev; em produção usar pipeline de deploy)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var papel in new[] { "Dono", "Auxiliar" })
        if (!await roleManager.RoleExistsAsync(papel))
            await roleManager.CreateAsync(new IdentityRole(papel));

    // Feriados nacionais (tabela editável — M6 permite edição por tela depois)
    if (!await db.Feriados.AnyAsync())
    {
        db.Feriados.AddRange(FeriadosNacionais.Todos());
        await db.SaveChangesAsync();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
