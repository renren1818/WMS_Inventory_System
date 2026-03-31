using Microsoft.EntityFrameworkCore;
using WMS_Inventory_System.Data.DTO;
using WMS_Inventory_System.Models;
using static WMS_Inventory_System.Data.DTO.ItemMasterfileDTO;

namespace WMS.Data
{
    public class WMSDBContext : DbContext
    {
        public WMSDBContext(DbContextOptions<WMSDBContext> options)
            : base(options)
        {
        }

        public DbSet<UserDTO> Users { get; set; }
        public DbSet<ItemMasterfileDTO> ItemMasterfiles { get; set; }
        public DbSet<PhysicalCountDTO> PhysicalCounts { get; set; }
        public DbSet<PickingSlotsDTO> PickingSlots { get; set; }
        public DbSet<CYBTCHDTO> CYBTCHs { get; set; }
        public DbSet<UpdatedLPNDTO> UpdatedLPNs { get; set; }


        public virtual DbSet<VarianceReportViewModel> VarianceReports { get; set; }
        public virtual DbSet<VarianceCostReportViewModel> VarianceCostReports { get; set; }
        public virtual DbSet<SearchLocationResult> SearchLocationResults { get; set; }
        public virtual DbSet<LevelModel> Levels { get; set; }

        public virtual DbSet<AuditTrailDTO> AuditTrails { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<VarianceReportViewModel>().HasNoKey().ToView(null);
            modelBuilder.Entity<VarianceCostReportViewModel>().HasNoKey().ToView(null);
            modelBuilder.Entity<SearchLocationResult>().HasNoKey().ToView(null);
            modelBuilder.Entity<LevelModel>().HasNoKey().ToView(null);
            modelBuilder.Entity<AuditTrailDTO>().HasNoKey().ToView(null);
            modelBuilder.Entity<CYBTCHDTO>().HasNoKey().ToTable("CYBTCH");
            modelBuilder.Entity<UpdatedLPNDTO>().ToTable("Updated_LPNs");
        }
    }
}