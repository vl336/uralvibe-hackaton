using HrAssistant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Data.Contexts;

public sealed class HrAssistantDbContext(DbContextOptions<HrAssistantDbContext> options)
    : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<AnalyticsResult> AnalyticsResults => Set<AnalyticsResult>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationEntry> ConversationEntries => Set<ConversationEntry>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ReportPanel> ReportPanels => Set<ReportPanel>();
    public DbSet<ResultChart> ResultCharts => Set<ResultChart>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("user_accounts");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
            entity.Property(user => user.DisplayName).HasMaxLength(160).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.Role).HasMaxLength(16).IsRequired();
            entity.Property(user => user.Status).HasMaxLength(16).IsRequired();
        });

        modelBuilder.Entity<RefreshSession>(entity =>
        {
            entity.ToTable("refresh_sessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(session => session.TokenHash).IsUnique();
            entity.HasIndex(session => new { session.UserId, session.ExpiresAt });
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(session => session.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<RefreshSession>().WithMany().HasForeignKey(session => session.ReplacedBySessionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AnalyticsResult>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("analytics_results_pkey");

            entity.ToTable("analytics_results", "public");

            entity.HasIndex(e => e.OwnerId, "ix_analytics_results_owner_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.SuggestedReportTitle).HasColumnName("suggested_report_title");
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.ToTable("conversations", "public");
            entity.HasKey(e => e.Id).HasName("conversations_pkey");
            entity.HasIndex(e => new { e.OwnerId, e.UpdatedAt, e.Id }, "ix_conversations_owner_updated")
                .IsDescending(false, true, false);
            entity.Property(e => e.Id).ValueGeneratedNever().HasColumnName("id");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.HasOne<UserAccount>().WithMany()
                .HasForeignKey(e => e.OwnerId)
                .HasConstraintName("conversations_owner_id_fkey");
        });

        modelBuilder.Entity<ConversationEntry>(entity =>
        {
            entity.ToTable("conversation_entries", "public");
            entity.HasKey(e => new { e.ConversationId, e.Position }).HasName("conversation_entries_pkey");
            entity.HasIndex(e => e.ResultId, "conversation_entries_result_id_key").IsUnique();
            entity.Property(e => e.ConversationId).HasColumnName("conversation_id");
            entity.Property(e => e.Position).HasColumnName("position");
            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.Property(e => e.Question).HasColumnName("question");
            entity.Property(e => e.Answer).HasColumnName("answer");
            entity.Property(e => e.NeedsClarification).HasColumnName("needs_clarification");
            entity.Property(e => e.ExecutedSql).HasColumnName("executed_sql");
            entity.HasOne<Conversation>().WithMany(e => e.Entries)
                .HasForeignKey(e => e.ConversationId)
                .HasConstraintName("conversation_entries_conversation_id_fkey");
            entity.HasOne(e => e.Result).WithOne()
                .HasForeignKey<ConversationEntry>(e => e.ResultId)
                .HasConstraintName("conversation_entries_result_id_fkey");
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("reports_pkey");

            entity.ToTable("reports", "public");

            entity.HasIndex(e => e.OwnerId, "ix_reports_owner_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.Title).HasColumnName("title");
        });

        modelBuilder.Entity<ReportPanel>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("report_panels_pkey");

            entity.ToTable("report_panels", "public");

            entity.HasIndex(e => new { e.ReportId, e.Position }, "report_panels_report_id_position_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ChartSpec)
                .HasColumnType("jsonb")
                .HasColumnName("chart_spec");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.Position).HasColumnName("position");
            entity.Property(e => e.ReportId).HasColumnName("report_id");
            entity.Property(e => e.SourceId).HasColumnName("source_id");
            entity.Property(e => e.Sql).HasColumnName("sql");

            entity.HasOne(d => d.Report).WithMany(p => p.ReportPanels)
                .HasForeignKey(d => d.ReportId)
                .HasConstraintName("report_panels_report_id_fkey");
        });

        modelBuilder.Entity<ResultChart>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("result_charts_pkey");

            entity.ToTable("result_charts", "public");

            entity.HasIndex(e => e.ResultId, "ix_result_charts_result_id");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ChartSpec)
                .HasColumnType("jsonb")
                .HasColumnName("chart_spec");
            entity.Property(e => e.DataSetId).HasColumnName("data_set_id");
            entity.Property(e => e.Position).HasColumnName("position");
            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.Property(e => e.SourceId).HasColumnName("source_id");
            entity.Property(e => e.Sql).HasColumnName("sql");

            entity.HasOne(d => d.Result).WithMany(p => p.ResultCharts)
                .HasForeignKey(d => d.ResultId)
                .HasConstraintName("result_charts_result_id_fkey");
        });
    }
}
