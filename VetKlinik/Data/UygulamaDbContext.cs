using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class UygulamaDbContext : IdentityDbContext<UygulamaKullanicisi>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<VeterinerHekim> VeterinerHekimler => Set<VeterinerHekim>();
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklar => Set<VeterinerUzmanlik>();
    public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<McpAnahtari> McpAnahtarlari => Set<McpAnahtari>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Klinik>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(120);
            e.Property(x => x.Adres).HasMaxLength(250);
            e.Property(x => x.Telefon).HasMaxLength(30);
            e.Property(x => x.Eposta).HasMaxLength(120);
            e.Property(x => x.Aciklama).HasMaxLength(1000);
        });

        modelBuilder.Entity<KlinikCalismaSaati>(e =>
        {
            e.HasOne(x => x.Klinik)
                .WithMany(x => x.CalismaSaatleri)
                .HasForeignKey(x => x.KlinikId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.KlinikId, x.Gun }).IsUnique();
        });

        modelBuilder.Entity<Hizmet>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100);
            e.Property(x => x.Aciklama).HasMaxLength(1000);
            e.Property(x => x.Ucret).HasPrecision(10, 2);
            e.HasOne(x => x.Klinik)
                .WithMany(x => x.Hizmetler)
                .HasForeignKey(x => x.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VeterinerHekim>(e =>
        {
            e.Property(x => x.AdSoyad).HasMaxLength(120);
            e.Property(x => x.Telefon).HasMaxLength(30);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.Kullanici)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Klinik)
                .WithMany(x => x.Hekimler)
                .HasForeignKey(x => x.KlinikId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VeterinerUzmanlik>(e =>
        {
            e.HasKey(x => new { x.VeterinerHekimId, x.Uzmanlik });
            e.HasOne(x => x.VeterinerHekim)
                .WithMany(x => x.Uzmanliklar)
                .HasForeignKey(x => x.VeterinerHekimId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VeterinerHizmet>(e =>
        {
            e.HasKey(x => new { x.VeterinerHekimId, x.HizmetId });
            e.HasOne(x => x.VeterinerHekim)
                .WithMany(x => x.HizmetBaglari)
                .HasForeignKey(x => x.VeterinerHekimId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Hizmet)
                .WithMany(x => x.Hekimler)
                .HasForeignKey(x => x.HizmetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VeterinerMusaitlik>(e =>
        {
            e.HasOne(x => x.VeterinerHekim)
                .WithMany(x => x.Musaitlikler)
                .HasForeignKey(x => x.VeterinerHekimId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.VeterinerHekimId, x.Gun }).IsUnique();
        });

        modelBuilder.Entity<EvcilHayvan>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(80);
            e.Property(x => x.Tur).HasMaxLength(40);
            e.Property(x => x.Irk).HasMaxLength(80);
            e.Property(x => x.Kilo).HasPrecision(5, 2);
            e.Property(x => x.FotografYolu).HasMaxLength(260);
            e.Property(x => x.Notlar).HasMaxLength(1000);
            e.HasOne(x => x.Sahip)
                .WithMany()
                .HasForeignKey(x => x.SahipId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SahipId);
        });

        modelBuilder.Entity<AsiKaydi>(e =>
        {
            e.Property(x => x.AsiAdi).HasMaxLength(80);
            e.Property(x => x.Not).HasMaxLength(500);
            e.HasOne(x => x.EvcilHayvan)
                .WithMany(x => x.Asilar)
                .HasForeignKey(x => x.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Randevu>(e =>
        {
            e.Property(x => x.Ucret).HasPrecision(10, 2);
            e.Property(x => x.RedNedeni).HasMaxLength(500);
            e.Property(x => x.MuayeneNotu).HasMaxLength(2000);
            e.HasOne(x => x.EvcilHayvan)
                .WithMany(x => x.Randevular)
                .HasForeignKey(x => x.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hizmet)
                .WithMany(x => x.Randevular)
                .HasForeignKey(x => x.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.VeterinerHekim)
                .WithMany(x => x.Randevular)
                .HasForeignKey(x => x.VeterinerHekimId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.VeterinerHekimId, x.Baslangic });
        });

        modelBuilder.Entity<McpAnahtari>(e =>
        {
            e.Property(x => x.AnahtarHash).HasMaxLength(128);
            e.Property(x => x.OnEk).HasMaxLength(16);
            e.HasIndex(x => x.KullaniciId).IsUnique();
            e.HasIndex(x => x.AnahtarHash).IsUnique();
            e.HasOne(x => x.Kullanici)
                .WithMany()
                .HasForeignKey(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
