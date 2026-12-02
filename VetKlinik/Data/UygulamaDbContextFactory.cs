using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class UygulamaDbContextFactory : IDesignTimeDbContextFactory<UygulamaDbContext>
{
    public UygulamaDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .Build();

        var options = new DbContextOptionsBuilder<UygulamaDbContext>()
            .UseSqlite(config.GetConnectionString("Varsayilan"))
            .Options;

        return new UygulamaDbContext(options);
    }
}
