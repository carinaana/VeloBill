using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TransportApp.Core.Entities;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace TransportApp.Infrastructure.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Company> Companies { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Service> Services { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<Route> Routes { get; set; }
        public DbSet<UserCompany> UserCompanies { get; set; }
        public DbSet<InvoiceSeries> InvoiceSeries { get; set; }
        public DbSet<CompanySetting> CompanySettings { get; set; }
        public DbSet<RouteTariff> RouteTariffs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserCompany>()
                .HasKey(uc => new { uc.UserId, uc.CompanyId });

            modelBuilder.Entity<UserCompany>()
                .HasOne(uc => uc.User)
                .WithMany(u => u.UserCompanies)
                .HasForeignKey(uc => uc.UserId);

            modelBuilder.Entity<UserCompany>()
                .HasOne(uc => uc.Company)
                .WithMany(c => c.UserCompanies)
                .HasForeignKey(uc => uc.CompanyId);

            modelBuilder.Entity<Service>().Property(s => s.FixedPrice).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Invoice>().Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<InvoiceItem>().Property(i => i.Quantity).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<InvoiceItem>().Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<InvoiceItem>().Property(i => i.VatPercentage).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<InvoiceItem>().Property(i => i.TotalPrice).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Route>().Property(r => r.DistanceKm).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<InvoiceItem>()
                .HasOne(i => i.Route)
                .WithOne(r => r.InvoiceItem)
                .HasForeignKey<Route>(r => r.InvoiceItemId);

            modelBuilder.Entity<Invoice>()
                .HasOne(i => i.Company)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Invoice>()
                .HasOne(i => i.Client)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InvoiceItem>()
                .HasOne(i => i.Service)
                .WithMany()
                .HasForeignKey(i => i.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Invoice>()
                .Property(i => i.ExchangeRate)
                .HasPrecision(18, 4);

            modelBuilder.Entity<Invoice>()
                .Property(i => i.TotalAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Invoice>()
                .Property(i => i.TotalVAT)
                .HasPrecision(18, 2);

            modelBuilder.Entity<InvoiceItem>()
                .Property(i => i.Quantity)
                .HasPrecision(18, 3); // 3 decimals for quantities (e.g., 1.550 tons)

            modelBuilder.Entity<InvoiceItem>()
                .Property(i => i.UnitPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<InvoiceItem>()
                .Property(i => i.VatPercentage)
                .HasPrecision(5, 2);

            modelBuilder.Entity<InvoiceItem>()
                .Property(i => i.TotalPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Invoice>()
                .HasIndex(i => new { i.CompanyId, i.Series, i.Number })
                .IsUnique();

            modelBuilder.Entity<CompanySetting>()
                .Property(c => c.DefaultPricePerKm)
                .HasPrecision(18, 4);

            modelBuilder.Entity<RouteTariff>()
                .Property(t => t.PricePerKm)
                .HasPrecision(18, 4);
        }

    }
}
