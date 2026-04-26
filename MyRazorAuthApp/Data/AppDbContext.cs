using Microsoft.EntityFrameworkCore;
using MyRazorAuthApp.Models;
using MyRazorAuthApp.Models.Media;

namespace MyRazorAuthApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<AppUser> Users { get; set; }
        public DbSet<ImageModel> Images { get; set; }

        public DbSet<Shipper> Shippers { get; set; }
        public DbSet<ContactInfo> ContactInfos { get; set; }
    }
}