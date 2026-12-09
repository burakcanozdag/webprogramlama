using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<UygulamaDbContext>(secenek =>
    secenek.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan")));

builder.Services.AddIdentity<UygulamaKullanicisi, IdentityRole>(secenek =>
{
    secenek.Password.RequiredLength = 3;
    secenek.Password.RequireDigit = false;
    secenek.Password.RequireUppercase = false;
    secenek.Password.RequireLowercase = false;
    secenek.Password.RequireNonAlphanumeric = false;
    secenek.User.RequireUniqueEmail = true;
    secenek.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<UygulamaDbContext>()
.AddErrorDescriber<TurkceKimlikHatalari>()
.AddDefaultTokenProviders();

builder.Services.AddScoped<IUserClaimsPrincipalFactory<UygulamaKullanicisi>, UygulamaClaimleri>();
builder.Services.AddScoped<RolTohumu>();
builder.Services.AddScoped<VetKlinik.Services.ErisimServisi>();
builder.Services.AddScoped<VetKlinik.Services.RandevuServisi>();
builder.Services.ConfigureApplicationCookie(secenek =>
{
    secenek.LoginPath = "/Hesap/Giris";
    secenek.AccessDeniedPath = "/Hesap/ErisimYok";
});

var app = builder.Build();

using (var kapsam = app.Services.CreateScope())
{
    var veritabani = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
    veritabani.Database.Migrate();
    await kapsam.ServiceProvider.GetRequiredService<RolTohumu>().BaslatAsync();
}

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

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
