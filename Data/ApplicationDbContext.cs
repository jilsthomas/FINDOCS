using Microsoft.EntityFrameworkCore;
using HRM.Models;
using FormFile = HRM.Models.FormFile;

namespace HRM.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Branch> Branches { get; set; }
        public DbSet<HRUser> HRUsers { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<FormSubmission> FormSubmissions { get; set; }
        public DbSet<FormFile> FormFiles { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<EmployeeMaster> emp_master { get; set; }
        public DbSet<Notification> Notifications { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Branch configuration
            modelBuilder.Entity<Branch>()
                .HasKey(b => b.BranchId);
            modelBuilder.Entity<Branch>()
                .HasIndex(b => b.BranchName)
                .IsUnique();
            modelBuilder.Entity<Branch>()
                .Property(b => b.BranchId)
                .ValueGeneratedNever();
            modelBuilder.Entity<Branch>()
                .Property(b => b.BranchName)
                .HasMaxLength(400)
                .IsRequired();
            modelBuilder.Entity<Branch>()
                .Property(b => b.BranchDistrict)
                .HasMaxLength(400);
            modelBuilder.Entity<Branch>()
                .Property(b => b.BranchLocation)
                .HasMaxLength(2000);
            modelBuilder.Entity<Branch>()
                .Property(b => b.PasswordHash)
                .HasMaxLength(1020)
                .IsRequired();
            modelBuilder.Entity<Branch>()
                .Property(b => b.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();
            modelBuilder.Entity<Branch>()
                .Property(b => b.UpdatedAt)
                .HasColumnType("datetime2");

            // HRUser configuration
            modelBuilder.Entity<HRUser>()
                .HasKey(h => h.EmployeeCode);
            modelBuilder.Entity<HRUser>()
                .Property(h => h.EmployeeCode)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<HRUser>()
                .Property(h => h.EmployeeName)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<HRUser>()
                .Property(h => h.PasswordHash)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<HRUser>()
                .Property(h => h.Role)
                .HasMaxLength(900)
                .IsRequired()
                .HasDefaultValue("HR");
            modelBuilder.Entity<HRUser>()
                .Property(h => h.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();
            modelBuilder.Entity<HRUser>()
                .Property(h => h.UpdatedAt)
                .HasColumnType("datetime2"); // Nullable to match schema

            // Admin configuration
            modelBuilder.Entity<Admin>()
                .HasKey(a => a.EmployeeCode);
            modelBuilder.Entity<Admin>()
                .Property(a => a.EmployeeCode)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<Admin>()
                .Property(a => a.EmployeeName)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<Admin>()
                .Property(a => a.PasswordHash)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<Admin>()
                .Property(a => a.Role)
                .HasMaxLength(900)
                .IsRequired()
                .HasDefaultValue("Admin");
            modelBuilder.Entity<Admin>()
                .Property(a => a.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();
            modelBuilder.Entity<Admin>()
                .Property(a => a.UpdatedAt)
                .HasColumnType("datetime2"); // Nullable to match schema

            // FormSubmission configuration
            modelBuilder.Entity<FormSubmission>()
                .HasKey(f => f.FormId);
            modelBuilder.Entity<FormSubmission>()
                .HasOne(f => f.Branch)
                .WithMany()
                .HasForeignKey(f => f.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FormSubmission>()
                .HasOne(f => f.HREmployee)
                .WithMany(h => h.FormSubmissions)
                .HasForeignKey(f => f.HREmployeeCode)
                .HasPrincipalKey(h => h.EmployeeCode)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<FormSubmission>()
                .HasMany(f => f.Files)
                .WithOne(f => f.FormSubmission)
                .HasForeignKey(f => f.FormId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.EmployeeCode)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.EmployeeName)
                .HasMaxLength(450)
                .IsRequired();
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.HREmployeeCode)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.Comment)
                .HasMaxLength(2000)
                .IsRequired(); // Schema says NO
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.BranchName)
                .HasMaxLength(450)
                .IsRequired(); // Align with previous ALTER
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.BranchDistrict)
                .HasMaxLength(450)
                .IsRequired(); // Align with previous ALTER
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.BranchLocation)
                .HasMaxLength(450)
                .IsRequired(); // Align with previous ALTER
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.Status)
                .HasMaxLength(40)
                .IsRequired()
                .HasDefaultValue("Pending");
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.VerifiedAt)
                .HasColumnType("datetime2");
            modelBuilder.Entity<FormSubmission>()
                .Property(f => f.HRComment)
                .HasMaxLength(2000);
            modelBuilder.Entity<FormSubmission>()
                .HasIndex(f => f.HREmployeeCode);

            // FormFile configuration
            modelBuilder.Entity<FormFile>()
                .HasKey(f => f.FileId);
            modelBuilder.Entity<FormFile>()
                .HasOne(f => f.FormSubmission)
                .WithMany(f => f.Files)
                .HasForeignKey(f => f.FormId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<FormFile>()
                .Property(f => f.FileName)
                .HasMaxLength(450)
                .IsRequired();
            modelBuilder.Entity<FormFile>()
                .Property(f => f.FileSize)
                .HasColumnType("bigint")
                .IsRequired();
            modelBuilder.Entity<FormFile>()
                .Property(f => f.UploadedAt)
                .HasColumnType("datetime2")
                .IsRequired();
            modelBuilder.Entity<FormFile>()
                .Property(f => f.FileContent)
                .HasColumnType("varbinary(max)")
                .IsRequired();

            // AuditLog configuration
            modelBuilder.Entity<AuditLog>()
                .HasKey(a => a.LogId);
            modelBuilder.Entity<AuditLog>()
                .Property(a => a.Action)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<AuditLog>()
                .Property(a => a.UserId)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<AuditLog>()
                .Property(a => a.UserRole)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<AuditLog>()
                .Property(a => a.Details)
                .HasMaxLength(900)
                .IsRequired();
            modelBuilder.Entity<AuditLog>()
                .Property(a => a.ActionDate)
                .HasColumnType("datetime2")
                .IsRequired();

            // EmployeeMaster configuration
            modelBuilder.Entity<EmployeeMaster>()
                .HasKey(e => e.EMP_CODE);
            modelBuilder.Entity<EmployeeMaster>()
                .ToTable("emp_master");
            modelBuilder.Entity<EmployeeMaster>()
                .Property(e => e.EMP_CODE)
                .HasMaxLength(900);
            modelBuilder.Entity<EmployeeMaster>()
                .Property(e => e.BRANCH_ID)
                .HasColumnType("int");
            modelBuilder.Entity<EmployeeMaster>()
                .Property(e => e.EMP_NAME)
                .HasMaxLength(450);
            modelBuilder.Entity<EmployeeMaster>()
                .Property(e => e.POST)
                .HasMaxLength(450);
            modelBuilder.Entity<EmployeeMaster>()
                .Property(e => e.STATUS)
                .HasMaxLength(450);
        }
    }
}