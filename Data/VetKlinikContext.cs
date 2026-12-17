using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class VetKlinikContext : IdentityDbContext<ApplicationUser>
{
    public VetKlinikContext(DbContextOptions<VetKlinikContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Veteriner - Hizmet çoka çok ara tablosu için bileşik anahtar
        builder.Entity<VeterinerHizmet>()
            .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

        // SQLite'da decimal sıralama ve toplama sorunu olmaması için double dönüşümü
        builder.Entity<Hizmet>()
            .Property(h => h.Ucret)
            .HasConversion<double>();

        builder.Entity<Randevu>()
            .Property(r => r.Ucret)
            .HasConversion<double>();

        // Geçmiş randevu kayıtları bozulmasın diye bağlı kayıtların silinmesini kısıtla (Restrict)
        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(hz => hz.Randevular)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithOne()
            .HasForeignKey<Veteriner>(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Veteriner>()
            .HasIndex(v => v.KullaniciId)
            .IsUnique();

        builder.Entity<VeterinerMusaitlik>()
            .HasIndex(m => new { m.VeterinerId, m.Gun, m.BaslangicSaati })
            .IsUnique();
    }
}
