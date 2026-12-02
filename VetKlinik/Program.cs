using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<UygulamaDbContext>(secenek =>
    secenek.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan")));

var app = builder.Build();

using (var kapsam = app.Services.CreateScope())
{
    var veritabani = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
    veritabani.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
