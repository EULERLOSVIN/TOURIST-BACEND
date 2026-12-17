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

    public virtual DbSet<Business> Businesses { get; set; }

    public virtual DbSet<BusinessCategory> BusinessCategories { get; set; }

    public virtual DbSet<BusinessPlace> BusinessPlaces { get; set; }

    public virtual DbSet<CategoryOfPlace> CategoryOfPlaces { get; set; }

    public virtual DbSet<Comment> Comments { get; set; }

    public virtual DbSet<CommentState> CommentStates { get; set; }

    public virtual DbSet<ImagePlace> ImagePlaces { get; set; }

    public virtual DbSet<Itinerary> Itineraries { get; set; }

    public virtual DbSet<ItineraryDay> ItineraryDays { get; set; }

    public virtual DbSet<ItineraryItem> ItineraryItems { get; set; }

    public virtual DbSet<Place> Places { get; set; }

    public virtual DbSet<Recommendation> Recommendations { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SystemConfig> SystemConfigs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) { }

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

        modelBuilder.Entity<Business>(entity =>
        {
            entity.HasKey(e => e.IdBusiness).HasName("PK__Business__79BC445DFBE10249");

            entity.ToTable("Business");

            entity.Property(e => e.IdBusiness).HasColumnName("idBusiness");
            entity.Property(e => e.Address).HasColumnName("address");
            entity.Property(e => e.EndDate).HasColumnName("endDate");
            entity.Property(e => e.IdBusinessCategory).HasColumnName("idBusinessCategory");
            entity.Property(e => e.ImageUrl).HasColumnName("imageUrl");
            entity.Property(e => e.LinkGoogleMaps).HasColumnName("linkGoogleMaps");
            entity.Property(e => e.MonthlyFee)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("monthlyFee");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.OwnerName).HasColumnName("ownerName");
            entity.Property(e => e.ShortDescription).HasColumnName("shortDescription");
            entity.Property(e => e.StartDate).HasColumnName("startDate");
            entity.Property(e => e.State).HasColumnName("state");
            entity.Property(e => e.WhatsappNumber).HasColumnName("whatsappNumber");

            entity.HasOne(d => d.IdBusinessCategoryNavigation).WithMany(p => p.Businesses)
                .HasForeignKey(d => d.IdBusinessCategory)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Business_BusinessCategory");
        });

        modelBuilder.Entity<BusinessCategory>(entity =>
        {
            entity.HasKey(e => e.IdBusinessCategory).HasName("PK__Business__A12C1D0A92883BFF");

            entity.ToTable("BusinessCategory");

            entity.Property(e => e.IdBusinessCategory).HasColumnName("idBusinessCategory");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<BusinessPlace>(entity =>
        {
            entity.HasKey(e => e.IdBusinessPlace).HasName("PK__Bussines__EA1A9E1C758D4536");

            entity.ToTable("BusinessPlace");

            entity.Property(e => e.IdBusinessPlace).HasColumnName("idBusinessPlace");
            entity.Property(e => e.IdBusiness).HasColumnName("idBusiness");
            entity.Property(e => e.IdPlace).HasColumnName("idPlace");

            entity.HasOne(d => d.IdBusinessNavigation).WithMany(p => p.BusinessPlaces)
                .HasForeignKey(d => d.IdBusiness)
                .HasConstraintName("FK_BussinessPlace_Business");

            entity.HasOne(d => d.IdPlaceNavigation).WithMany(p => p.BusinessPlaces)
                .HasForeignKey(d => d.IdPlace)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BusinessPlace_Place");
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

        modelBuilder.Entity<Itinerary>(entity =>
        {
            entity.HasKey(e => e.IdItinerary).HasName("PK__Itinerar__BBACA59CDFC7362A");

            entity.ToTable("Itinerary");

            entity.Property(e => e.IdItinerary).HasColumnName("idItinerary");
            entity.Property(e => e.CreationDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("creationDate");
            entity.Property(e => e.EndDate).HasColumnName("endDate");
            entity.Property(e => e.IdAccount).HasColumnName("idAccount");
            entity.Property(e => e.StartDate).HasColumnName("startDate");
            entity.Property(e => e.Title)
                .HasMaxLength(150)
                .HasColumnName("title");

            entity.HasOne(d => d.IdAccountNavigation).WithMany(p => p.Itineraries)
                .HasForeignKey(d => d.IdAccount)
                .HasConstraintName("FK_Itinerary_Account");
        });

        modelBuilder.Entity<ItineraryDay>(entity =>
        {
            entity.HasKey(e => e.IdItineraryDay).HasName("PK__Itinerar__A04392D836E148C5");

            entity.ToTable("ItineraryDay");

            entity.Property(e => e.IdItineraryDay).HasColumnName("idItineraryDay");
            entity.Property(e => e.BreakfastPlace)
                .HasMaxLength(150)
                .HasColumnName("breakfastPlace");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.DayNumber).HasColumnName("dayNumber");
            entity.Property(e => e.DinnerPlace)
                .HasMaxLength(150)
                .HasColumnName("dinnerPlace");
            entity.Property(e => e.IdItinerary).HasColumnName("idItinerary");
            entity.Property(e => e.LodgingName)
                .HasMaxLength(150)
                .HasColumnName("lodgingName");
            entity.Property(e => e.LunchPlace)
                .HasMaxLength(150)
                .HasColumnName("lunchPlace");

            entity.HasOne(d => d.IdItineraryNavigation).WithMany(p => p.ItineraryDays)
                .HasForeignKey(d => d.IdItinerary)
                .HasConstraintName("FK_ItineraryDay_Itinerary");
        });

        modelBuilder.Entity<ItineraryItem>(entity =>
        {
            entity.HasKey(e => e.IdItineraryItem).HasName("PK__Itinerar__B126F20CE8F6BA53");

            entity.ToTable("ItineraryItem");

            entity.Property(e => e.IdItineraryItem).HasColumnName("idItineraryItem");
            entity.Property(e => e.EndTime).HasColumnName("endTime");
            entity.Property(e => e.IdItinerary).HasColumnName("idItinerary");
            entity.Property(e => e.IdItineraryDay).HasColumnName("idItineraryDay");
            entity.Property(e => e.IdPlace).HasColumnName("idPlace");
            entity.Property(e => e.ItemOrder).HasColumnName("itemOrder");
            entity.Property(e => e.StartTime).HasColumnName("startTime");

            entity.HasOne(d => d.IdItineraryNavigation).WithMany(p => p.ItineraryItems)
                .HasForeignKey(d => d.IdItinerary)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ItineraryItem_Itinerary");

            entity.HasOne(d => d.IdItineraryDayNavigation).WithMany(p => p.ItineraryItems)
                .HasForeignKey(d => d.IdItineraryDay)
                .HasConstraintName("FK_ItineraryItem_ItineraryDay");

            entity.HasOne(d => d.IdPlaceNavigation).WithMany(p => p.ItineraryItems)
                .HasForeignKey(d => d.IdPlace)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ItineraryItem_Place");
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
