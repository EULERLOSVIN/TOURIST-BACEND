using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Persistence;

namespace Persistence.Context;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<AccountState> AccountStates { get; set; }

    public virtual DbSet<ActivityAbailable> ActivityAbailables { get; set; }

    public virtual DbSet<CategoryOfPlace> CategoryOfPlaces { get; set; }

    public virtual DbSet<Comment> Comments { get; set; }

    public virtual DbSet<CommentState> CommentStates { get; set; }

    public virtual DbSet<ImagePlace> ImagePlaces { get; set; }

    public virtual DbSet<Place> Places { get; set; }

    public virtual DbSet<Recommendation> Recommendations { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SystemConfig> SystemConfigs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=LOSVIN\\SQLEXPRESS;Database=TouristPlace;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.IdAccount);

            entity.ToTable("Account");

            entity.Property(e => e.IdAccount).HasColumnName("idAccount");
            entity.Property(e => e.Dni)
                .HasMaxLength(15)
                .HasColumnName("dni");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("email");
            entity.Property(e => e.IdAccountState).HasColumnName("idAccountState");
            entity.Property(e => e.IdRole).HasColumnName("idRole");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("passwordHash");
            entity.Property(e => e.RegistrationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("registrationDate");

            entity.HasOne(d => d.IdAccountStateNavigation).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.IdAccountState)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Account_AccountState");

            entity.HasOne(d => d.IdRoleNavigation).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.IdRole)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Account_Role");
        });

        modelBuilder.Entity<AccountState>(entity =>
        {
            entity.HasKey(e => e.IdAccountState);

            entity.ToTable("AccountState");

            entity.Property(e => e.IdAccountState).HasColumnName("idAccountState");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
        });

        modelBuilder.Entity<ActivityAbailable>(entity =>
        {
            entity.HasKey(e => e.IdActivityAbailable);

            entity.ToTable("ActivityAbailable");

            entity.Property(e => e.IdActivityAbailable).HasColumnName("idActivityAbailable");
            entity.Property(e => e.IdPlace).HasColumnName("idPlace");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");

            entity.HasOne(d => d.IdPlaceNavigation).WithMany(p => p.ActivityAbailables)
                .HasForeignKey(d => d.IdPlace)
                .HasConstraintName("FK_ActivityAbailable_Place");
        });

        modelBuilder.Entity<CategoryOfPlace>(entity =>
        {
            entity.HasKey(e => e.IdCategoryOfPlace);

            entity.ToTable("CategoryOfPlace");

            entity.Property(e => e.IdCategoryOfPlace).HasColumnName("idCategoryOfPlace");
            entity.Property(e => e.Icon)
                .HasMaxLength(50)
                .HasColumnName("icon");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasKey(e => new { e.IdComment, e.IdPlace, e.IdCommentState });

            entity.ToTable("Comment");

            entity.Property(e => e.IdComment)
                .ValueGeneratedOnAdd()
                .HasColumnName("idComment");
            entity.Property(e => e.IdPlace).HasColumnName("idPlace");
            entity.Property(e => e.IdCommentState).HasColumnName("idCommentState");
            entity.Property(e => e.Comment1).HasColumnName("comment");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("creationDate");
            entity.Property(e => e.NameUser)
                .HasMaxLength(100)
                .HasDefaultValue("Anonymous")
                .HasColumnName("nameUser");
            entity.Property(e => e.Qualification).HasColumnName("qualification");

            entity.HasOne(d => d.IdCommentStateNavigation).WithMany(p => p.Comments)
                .HasForeignKey(d => d.IdCommentState)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comment_CommentState");

            entity.HasOne(d => d.IdPlaceNavigation).WithMany(p => p.Comments)
                .HasForeignKey(d => d.IdPlace)
                .HasConstraintName("FK_Comment_Place");
        });

        modelBuilder.Entity<CommentState>(entity =>
        {
            entity.HasKey(e => e.IdCommentState);

            entity.ToTable("CommentState");

            entity.Property(e => e.IdCommentState).HasColumnName("idCommentState");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
        });

        modelBuilder.Entity<ImagePlace>(entity =>
        {
            entity.HasKey(e => e.IdImagePlace);

            entity.ToTable("ImagePlace");

            entity.Property(e => e.IdImagePlace).HasColumnName("idImagePlace");
            entity.Property(e => e.IdPlace).HasColumnName("idPlace");
            entity.Property(e => e.IsMain).HasColumnName("isMain");
            entity.Property(e => e.UrlImage)
                .HasMaxLength(500)
                .HasColumnName("urlImage");

            entity.HasOne(d => d.IdPlaceNavigation).WithMany(p => p.ImagePlaces)
                .HasForeignKey(d => d.IdPlace)
                .HasConstraintName("FK_ImagePlace_Place");
        });

        modelBuilder.Entity<Place>(entity =>
        {
            entity.HasKey(e => e.IdPlace);

            entity.ToTable("Place");

            entity.Property(e => e.IdPlace).HasColumnName("idPlace");
            entity.Property(e => e.BusinessHours)
                .HasMaxLength(100)
                .HasColumnName("businessHours");
            entity.Property(e => e.CostAdult)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("costAdult");
            entity.Property(e => e.CostChild)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("costChild");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.DestinationState)
                .HasMaxLength(50)
                .HasDefaultValue("Active")
                .HasColumnName("destinationState");
            entity.Property(e => e.IdCategoryOfPlace).HasColumnName("idCategoryOfPlace");
            entity.Property(e => e.LinkGoogleMaps)
                .HasMaxLength(500)
                .HasColumnName("linkGoogleMaps");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.Ubication)
                .HasMaxLength(255)
                .HasColumnName("ubication");

            entity.HasOne(d => d.IdCategoryOfPlaceNavigation).WithMany(p => p.Places)
                .HasForeignKey(d => d.IdCategoryOfPlace)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Place_CategoryOfPlace");
        });

        modelBuilder.Entity<Recommendation>(entity =>
        {
            entity.HasKey(e => e.IdRecommendation);

            entity.ToTable("Recommendation");

            entity.Property(e => e.IdRecommendation).HasColumnName("idRecommendation");
            entity.Property(e => e.IdPlace).HasColumnName("idPlace");
            entity.Property(e => e.Text).HasColumnName("text");

            entity.HasOne(d => d.IdPlaceNavigation).WithMany(p => p.Recommendations)
                .HasForeignKey(d => d.IdPlace)
                .HasConstraintName("FK_Recommendation_Place");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.IdRole);

            entity.ToTable("Role");

            entity.Property(e => e.IdRole).HasColumnName("idRole");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
        });

        modelBuilder.Entity<SystemConfig>(entity =>
        {
            entity.HasKey(e => e.IdSystemConfig).HasName("PK__SystemCo__091FC64A06A9C54A");

            entity.ToTable("SystemConfig");

            entity.Property(e => e.IdSystemConfig).HasColumnName("idSystemConfig");
            entity.Property(e => e.Subtitle)
                .HasMaxLength(255)
                .HasColumnName("subtitle");
            entity.Property(e => e.TitleMain)
                .HasMaxLength(255)
                .HasColumnName("titleMain");
            entity.Property(e => e.UrlImageMain)
                .HasMaxLength(500)
                .HasColumnName("urlImageMain");
            entity.Property(e => e.UrlLoginImage)
                .HasMaxLength(500)
                .HasColumnName("urlLoginImage");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
