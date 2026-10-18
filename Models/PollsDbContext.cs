using System;
using Microsoft.EntityFrameworkCore;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Контекст базы данных платформы проведения опросов и голосований (MS SQL Server)
/// </summary>
public partial class PollsDbContext : DbContext
{
    /// <summary>
    /// Инициализирует новый экземпляр контекста базы данных <see cref="PollsDbContext"/>.
    /// </summary>
    public PollsDbContext()
    {
    }

    /// <summary>
    /// Инициализирует новый экземпляр контекста базы данных с заданными параметрами.
    /// </summary>
    /// <param name="options">Параметры конфигурации контекста базы данных.</param>
    public PollsDbContext(DbContextOptions<PollsDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Answer> Answers { get; set; }
    public virtual DbSet<AuditActionType> AuditActionTypes { get; set; }
    public virtual DbSet<AuditLog> AuditLogs { get; set; }
    public virtual DbSet<Category> Categories { get; set; }
    public virtual DbSet<Poll> Polls { get; set; }
    public virtual DbSet<PollComment> PollComments { get; set; }
    public virtual DbSet<PollStatus> PollStatuses { get; set; }
    public virtual DbSet<PollTag> PollTags { get; set; }
    public virtual DbSet<PollTargetGroup> PollTargetGroups { get; set; }
    public virtual DbSet<Question> Questions { get; set; }
    public virtual DbSet<QuestionOption> QuestionOptions { get; set; }
    public virtual DbSet<QuestionType> QuestionTypes { get; set; }
    public virtual DbSet<Response> Responses { get; set; }
    public virtual DbSet<Role> Roles { get; set; }
    public virtual DbSet<Tag> Tags { get; set; }
    public virtual DbSet<UserAccount> UserAccounts { get; set; }
    public virtual DbSet<UserGroup> UserGroups { get; set; }

    /// <summary>
    /// Конфигурирует параметры подключения к базе данных MS SQL Server.
    /// </summary>
    /// <param name="optionsBuilder">Построитель параметров конфигурации контекста.</param>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(GetConnectionString());
        }
    }

    public static string GetConnectionString()
    {
        var env = Environment.GetEnvironmentVariable("POLLS_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(env))
        {
            return env;
        }

        return @"Server=.\SQLEXPRESS;Database=DB_Korzh_Polls;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    /// <summary>
    /// Настраивает сопоставление сущностей и связей с таблицами базы данных.
    /// </summary>
    /// <param name="modelBuilder">Построитель модели данных EF Core.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("role");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.RoleName).HasColumnName("role_name").HasMaxLength(50);
            entity.HasIndex(e => e.RoleName).IsUnique();
        });

        modelBuilder.Entity<UserGroup>(entity =>
        {
            entity.ToTable("user_group");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.GroupName).HasColumnName("group_name").HasMaxLength(100);
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.HasIndex(e => e.GroupName).IsUnique();
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("user_account", tb => tb.UseSqlOutputClause(false));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Login).HasColumnName("login").HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash").HasMaxLength(255);
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.Property(e => e.FullName).HasColumnName("full_name").HasMaxLength(255);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255);
            entity.Property(e => e.Phone).HasColumnName("phone").HasMaxLength(50);
            entity.Property(e => e.Photo).HasColumnName("photo");
            entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.HasIndex(e => e.Login).IsUnique();

            entity.HasOne(d => d.RoleNavigation)
                .WithMany(p => p.UserAccounts)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(d => d.Group)
                .WithMany(p => p.UserAccounts)
                .HasForeignKey(d => d.GroupId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("category");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CategoryName).HasColumnName("category_name").HasMaxLength(255);
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(500);
            entity.HasIndex(e => e.CategoryName).IsUnique();
        });

        modelBuilder.Entity<PollStatus>(entity =>
        {
            entity.ToTable("poll_status");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.StatusName).HasColumnName("status_name").HasMaxLength(50);
            entity.HasIndex(e => e.StatusName).IsUnique();
        });

        modelBuilder.Entity<Poll>(entity =>
        {
            entity.ToTable("poll", tb => tb.UseSqlOutputClause(false));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.StatusId).HasColumnName("status_id");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(255);
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.Property(e => e.EndDate).HasColumnName("end_date").HasColumnType("datetime");
            entity.Property(e => e.IsAnonymous).HasColumnName("is_anonymous");
            entity.Property(e => e.MaxResponses).HasColumnName("max_responses");

            entity.HasOne(d => d.User)
                .WithMany(p => p.Polls)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Category)
                .WithMany(p => p.Polls)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.StatusNavigation)
                .WithMany(p => p.Polls)
                .HasForeignKey(d => d.StatusId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PollTargetGroup>(entity =>
        {
            entity.ToTable("poll_target_group");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PollId).HasColumnName("poll_id");
            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.HasIndex(e => new { e.PollId, e.GroupId }).IsUnique();

            entity.HasOne(d => d.Poll)
                .WithMany(p => p.PollTargetGroups)
                .HasForeignKey(d => d.PollId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Group)
                .WithMany(p => p.PollTargetGroups)
                .HasForeignKey(d => d.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.ToTable("tag");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.TagName).HasColumnName("tag_name").HasMaxLength(100);
            entity.HasIndex(e => e.TagName).IsUnique();
        });

        modelBuilder.Entity<PollTag>(entity =>
        {
            entity.ToTable("poll_tag");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PollId).HasColumnName("poll_id");
            entity.Property(e => e.TagId).HasColumnName("tag_id");
            entity.HasIndex(e => new { e.PollId, e.TagId }).IsUnique();

            entity.HasOne(d => d.Poll)
                .WithMany(p => p.PollTags)
                .HasForeignKey(d => d.PollId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Tag)
                .WithMany(p => p.PollTags)
                .HasForeignKey(d => d.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestionType>(entity =>
        {
            entity.ToTable("question_type");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.TypeName).HasColumnName("type_name").HasMaxLength(100);
            entity.Property(e => e.AllowsMultiple).HasColumnName("allows_multiple");
            entity.Property(e => e.RequiresOptions).HasColumnName("requires_options");
            entity.HasIndex(e => e.TypeName).IsUnique();
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.ToTable("question");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PollId).HasColumnName("poll_id");
            entity.Property(e => e.QuestionTypeId).HasColumnName("question_type_id");
            entity.Property(e => e.QuestionText).HasColumnName("question_text");
            entity.Property(e => e.OrderNumber).HasColumnName("order_number").HasDefaultValue(1);
            entity.Property(e => e.IsRequired).HasColumnName("is_required").HasDefaultValue(true);

            entity.HasOne(d => d.Poll)
                .WithMany(p => p.Questions)
                .HasForeignKey(d => d.PollId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.QuestionType)
                .WithMany(p => p.Questions)
                .HasForeignKey(d => d.QuestionTypeId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<QuestionOption>(entity =>
        {
            entity.ToTable("question_option");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.QuestionId).HasColumnName("question_id");
            entity.Property(e => e.OptionText).HasColumnName("option_text").HasMaxLength(255);
            entity.Property(e => e.OrderNumber).HasColumnName("order_number").HasDefaultValue(1);

            entity.HasOne(d => d.Question)
                .WithMany(p => p.QuestionOptions)
                .HasForeignKey(d => d.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Response>(entity =>
        {
            entity.ToTable("response", tb => tb.UseSqlOutputClause(false));
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PollId).HasColumnName("poll_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.StartedAt).HasColumnName("started_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.Property(e => e.SubmittedAt).HasColumnName("submitted_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");
            entity.HasIndex(e => new { e.PollId, e.UserId }).IsUnique();

            entity.HasOne(d => d.Poll)
                .WithMany(p => p.Responses)
                .HasForeignKey(d => d.PollId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(d => d.User)
                .WithMany(p => p.Responses)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Answer>(entity =>
        {
            entity.ToTable("answer");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ResponseId).HasColumnName("response_id");
            entity.Property(e => e.QuestionId).HasColumnName("question_id");
            entity.Property(e => e.OptionId).HasColumnName("option_id");
            entity.Property(e => e.TextAnswer).HasColumnName("text_answer");

            entity.HasOne(d => d.Option)
                .WithMany(p => p.Answers)
                .HasForeignKey(d => d.OptionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(d => d.Question)
                .WithMany(p => p.Answers)
                .HasForeignKey(d => d.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(d => d.Response)
                .WithMany(p => p.Answers)
                .HasForeignKey(d => d.ResponseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PollComment>(entity =>
        {
            entity.ToTable("poll_comment");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PollId).HasColumnName("poll_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.CommentText).HasColumnName("comment_text").HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Poll)
                .WithMany(p => p.PollComments)
                .HasForeignKey(d => d.PollId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.User)
                .WithMany(p => p.PollComments)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<AuditActionType>(entity =>
        {
            entity.ToTable("audit_action_type");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ActionName).HasColumnName("action_name").HasMaxLength(100);
            entity.HasIndex(e => e.ActionName).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_log");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.ActionTypeId).HasColumnName("action_type_id");
            entity.Property(e => e.TableName).HasColumnName("table_name").HasMaxLength(100);
            entity.Property(e => e.RecordId).HasColumnName("record_id");
            entity.Property(e => e.Details).HasColumnName("details");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime").HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.User)
                .WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(d => d.ActionType)
                .WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.ActionTypeId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
