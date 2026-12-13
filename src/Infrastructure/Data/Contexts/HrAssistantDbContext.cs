using HrAssistant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Data.Contexts;

public sealed class HrAssistantDbContext(DbContextOptions<HrAssistantDbContext> options)
    : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<EmailConfirmationToken> EmailConfirmationTokens => Set<EmailConfirmationToken>();
    public DbSet<AccessRole> AccessRoles => Set<AccessRole>();
    public DbSet<UserRoleScope> UserRoleScopes => Set<UserRoleScope>();
    public DbSet<AnalyticsResult> AnalyticsResults => Set<AnalyticsResult>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationEntry> ConversationEntries => Set<ConversationEntry>();
    public DbSet<AnalyticsRun> AnalyticsRuns => Set<AnalyticsRun>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ReportPanel> ReportPanels => Set<ReportPanel>();
    public DbSet<ResultChart> ResultCharts => Set<ResultChart>();
    public DbSet<ReportTemplate> ReportTemplates => Set<ReportTemplate>();
    public DbSet<ReportSnapshot> ReportSnapshots => Set<ReportSnapshot>();
    public DbSet<ReportAccess> ReportAccess => Set<ReportAccess>();
    public DbSet<ReportShareLink> ReportShareLinks => Set<ReportShareLink>();
    public DbSet<ReportFavorite> ReportFavorites => Set<ReportFavorite>();
    public DbSet<Dashboard> Dashboards => Set<Dashboard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var isNpgsql = Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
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

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("password_reset_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            var activeIndex = entity.HasIndex(token => new { token.UserId, token.ExpiresAt });
            if (isNpgsql)
            {
                activeIndex.HasFilter("used_at IS NULL");
            }
            if (!isNpgsql)
            {
                entity.Property(token => token.CreatedAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
                entity.Property(token => token.ExpiresAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
            }
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailConfirmationToken>(entity =>
        {
            entity.ToTable("email_confirmation_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            var activeIndex = entity.HasIndex(token => new { token.UserId, token.ExpiresAt });
            if (isNpgsql)
            {
                activeIndex.HasFilter("used_at IS NULL");
            }
            if (!isNpgsql)
            {
                entity.Property(token => token.CreatedAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
                entity.Property(token => token.ExpiresAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
                entity.Property(token => token.UsedAt).HasConversion(
                    value => value.HasValue ? value.Value.UtcTicks : (long?)null,
                    ticks => ticks.HasValue ? new DateTimeOffset(ticks.Value, TimeSpan.Zero) : null);
            }
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccessRole>(entity =>
        {
            entity.ToTable("access_roles");
            entity.HasKey(role => role.Code);
            entity.Property(role => role.Code).HasMaxLength(64).IsRequired();
            entity.Property(role => role.Name).HasMaxLength(160).IsRequired();
            entity.Property(role => role.Permissions).HasColumnType("text[]").IsRequired();
            entity.Property(role => role.DataGrants).HasColumnType("jsonb").IsRequired();
        });

        modelBuilder.Entity<UserRoleScope>(entity =>
        {
            entity.ToTable("user_role_scopes");
            entity.HasKey(scope => scope.UserId);
            entity.Property(scope => scope.OrganizationScopes).HasColumnType("jsonb").IsRequired();
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(scope => scope.UserId)
                .OnDelete(DeleteBehavior.Cascade);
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
            entity.Property(e => e.AccessScope).HasColumnName("access_scope");
            entity.Property(e => e.SuggestedReportTitle).HasColumnName("suggested_report_title");
            entity.Property(e => e.DashboardDataJson).HasColumnName("dashboard_data").HasColumnType("jsonb");
        });

        modelBuilder.Entity<Dashboard>(entity =>
        {
            entity.ToTable("dashboards", "public");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.OwnerId, e.AccessScope, e.UpdatedAt, e.Id }, "ix_dashboards_owner_scope_updated")
                .IsDescending(false, false, true, false);
            entity.HasIndex(e => e.ConversationId, "ix_dashboards_conversation_id");
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(e => e.OwnerId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Conversation>().WithMany().HasForeignKey(e => e.ConversationId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.ConversationId).HasColumnName("conversation_id");
            entity.Property(e => e.AccessScope).HasColumnName("access_scope");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(120);
            entity.Property(e => e.WidgetsJson).HasColumnName("widgets").HasColumnType("jsonb");
            entity.Property(e => e.SourcesJson).HasColumnName("sources").HasColumnType("jsonb");
            entity.Property(e => e.WidgetCount).HasColumnName("widget_count")
                .HasComputedColumnSql(isNpgsql ? "jsonb_array_length(widgets)" : "json_array_length(widgets)", stored: true);
            entity.Property(e => e.Version).HasColumnName("version").IsConcurrencyToken();
            entity.Property(e => e.ShareToken).HasColumnName("share_token").IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            if (!isNpgsql)
            {
                entity.Property(e => e.UpdatedAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
            }
        });

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.ToTable("conversations", "public");
            entity.HasKey(e => e.Id).HasName("conversations_pkey");
            entity.HasIndex(e => new { e.OwnerId, e.UpdatedAt, e.Id }, "ix_conversations_owner_updated")
                .IsDescending(false, true, false);
            entity.Property(e => e.Id).ValueGeneratedNever().HasColumnName("id");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.AccessScope).HasColumnName("access_scope");
            entity.Property(e => e.Title).HasMaxLength(120).HasColumnName("title");
            entity.Property(e => e.IsArchived).HasColumnName("is_archived").HasDefaultValue(false);
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            if (!isNpgsql)
            {
                entity.Property(e => e.UpdatedAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
            }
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
            entity.Property(e => e.ClarificationOptions)
                .HasColumnName("clarification_options")
                .HasDefaultValueSql(isNpgsql ? "'{}'::text[]" : "'[]'");
            entity.Property(e => e.ExecutedSql).HasColumnName("executed_sql");
            entity.HasOne<Conversation>().WithMany(e => e.Entries)
                .HasForeignKey(e => e.ConversationId)
                .HasConstraintName("conversation_entries_conversation_id_fkey");
            entity.HasOne(e => e.Result).WithOne()
                .HasForeignKey<ConversationEntry>(e => e.ResultId)
                .HasConstraintName("conversation_entries_result_id_fkey");
        });

        modelBuilder.Entity<AnalyticsRun>(entity =>
        {
            entity.ToTable("analytics_runs", "public");
            entity.Property(run => run.CostUnit).HasMaxLength(24);
            entity.Property(run => run.TypicalQuestionId).HasMaxLength(64);
            entity.HasKey(run => run.Id);
            entity.HasIndex(run => new { run.ConversationId, run.StartedAt }, "ix_analytics_runs_conversation");
            entity.Property(run => run.CacheHit).HasColumnName("cache_hit");
            entity.Property(run => run.CachedFromRunId).HasColumnName("cached_from_run_id");
            entity.HasIndex(run => run.CachedFromRunId, "ix_analytics_runs_cached_from_run_id")
                .HasFilter("cached_from_run_id IS NOT NULL");
            entity.HasOne<AnalyticsRun>().WithMany().HasForeignKey(run => run.CachedFromRunId)
                .OnDelete(DeleteBehavior.SetNull);
            if (!isNpgsql)
            {
                entity.Property(run => run.StartedAt).HasConversion(
                    value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
                entity.Property(run => run.JudgeStartedAt).HasConversion(
                    value => value.HasValue ? value.Value.UtcTicks : (long?)null,
                    ticks => ticks.HasValue ? new DateTimeOffset(ticks.Value, TimeSpan.Zero) : null);
            }
            entity.HasOne<Conversation>().WithMany().HasForeignKey(run => run.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(run => run.Result).WithMany().HasForeignKey(run => run.ResultId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("reports_pkey");

            entity.ToTable("reports", "public");

            entity.HasIndex(e => e.OwnerId, "ix_reports_owner_id");
            entity.HasIndex(e => e.ResultId, "ux_reports_result_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.AccessScope).HasColumnName("access_scope");
            entity.Property(e => e.Title).HasColumnName("title");
            entity.Property(e => e.Status).HasColumnName("status").IsRequired();
            entity.Property(e => e.ConversationId).HasColumnName("conversation_id");
            entity.Property(e => e.SourceRunId).HasColumnName("source_run_id");
            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.HasOne<Conversation>().WithMany().HasForeignKey(report => report.ConversationId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<AnalyticsRun>().WithMany().HasForeignKey(report => report.SourceRunId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<AnalyticsResult>().WithMany().HasForeignKey(report => report.ResultId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.Property(e => e.SuggestedTitle).HasColumnName("suggested_title");
            entity.Property(e => e.SourceText).HasColumnName("source_text").IsRequired();
            entity.Property(e => e.ViewMode).HasColumnName("view_mode").IsRequired();
            var chartProp = entity.Property(e => e.ChartSpec).HasColumnName("chart_spec");
            var viewConfigProp = entity.Property(e => e.ViewConfig).HasColumnName("view_config").IsRequired();
            var dataScopeProp = entity.Property(e => e.DataScope).HasColumnName("data_scope");
            if (isNpgsql)
            {
                chartProp.HasColumnType("jsonb");
                viewConfigProp.HasColumnType("jsonb");
                dataScopeProp.HasColumnType("jsonb");
            }
            entity.Property(e => e.Version).HasColumnName("version").IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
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

        modelBuilder.Entity<ReportTemplate>(entity =>
        {
            entity.ToTable("report_templates", "public");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ReportId).HasColumnName("report_id").IsRequired();
            entity.Property(e => e.DataSetId).HasColumnName("data_set_id").IsRequired();
            entity.Property(e => e.SourceId).HasColumnName("source_id").IsRequired();
            entity.Property(e => e.Sql).HasColumnName("sql").IsRequired();
            var chartProp = entity.Property(e => e.ChartSpec).HasColumnName("chart_spec");
            if (isNpgsql)
            {
                chartProp.HasColumnType("jsonb");
            }
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(e => e.ReportId).IsUnique();
            entity.HasOne(e => e.Report)
                .WithOne(r => r.Template)
                .HasForeignKey<ReportTemplate>(e => e.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportSnapshot>(entity =>
        {
            entity.ToTable("report_snapshots", "public");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ReportId).HasColumnName("report_id").IsRequired();
            entity.Property(e => e.SnapshotNo).HasColumnName("snapshot_no");
            entity.Property(e => e.RowCount).HasColumnName("row_count")
                .HasComputedColumnSql(isNpgsql ? "jsonb_array_length(rows)" : "json_array_length(rows)", stored: true);
            var colsProp = entity.Property(e => e.ColumnsJson).HasColumnName("columns").IsRequired();
            var rowsProp = entity.Property(e => e.RowsJson).HasColumnName("rows").IsRequired();
            var chartsProp = entity.Property(e => e.ChartsJson).HasColumnName("charts");
            if (isNpgsql)
            {
                colsProp.HasColumnType("jsonb");
                rowsProp.HasColumnType("jsonb");
                chartsProp.HasColumnType("jsonb");
            }
            entity.Property(e => e.Truncated).HasColumnName("truncated");
            entity.Property(e => e.Sql).HasColumnName("sql").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.HasIndex(e => new { e.ReportId, e.SnapshotNo }).IsUnique();
            entity.HasOne(e => e.Report)
                .WithMany(r => r.Snapshots)
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportFavorite>(entity =>
        {
            entity.ToTable("report_favorites", "public");
            entity.HasKey(e => new { e.UserId, e.ReportId });
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.ReportId).HasColumnName("report_id");
            entity.HasIndex(e => e.ReportId, "ix_report_favorites_report_id");
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Report>().WithMany(e => e.Favorites).HasForeignKey(e => e.ReportId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportAccess>(entity =>
        {
            entity.ToTable("report_access", "public");
            entity.HasKey(e => new { e.ReportId, e.UserId });
            entity.Property(e => e.ReportId).HasColumnName("report_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.Permission).HasColumnName("permission").IsRequired();
            entity.Property(e => e.GrantedBy).HasColumnName("granted_by").IsRequired();
            entity.Property(e => e.GrantedAt).HasColumnName("granted_at");
            entity.Property(e => e.ShareLinkId).HasColumnName("share_link_id");
            entity.HasIndex(e => e.UserId, "ix_report_access_user");
            entity.HasIndex(e => e.ShareLinkId, "ix_report_access_share_link_id")
                .HasFilter("share_link_id IS NOT NULL");
            entity.HasOne(e => e.Report)
                .WithMany(r => r.AccessGrants)
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ReportShareLink>()
                .WithMany()
                .HasForeignKey(e => e.ShareLinkId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportShareLink>(entity =>
        {
            entity.ToTable("report_share_links", "public");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ReportId).HasColumnName("report_id").IsRequired();
            entity.Property(e => e.Token).HasColumnName("token").IsRequired();
            entity.Property(e => e.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.RevokedAt).HasColumnName("revoked_at");
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.ReportId, "ux_report_share_links_active_report")
                .IsUnique()
                .HasFilter("revoked_at IS NULL");
            entity.HasOne(e => e.Report)
                .WithMany(r => r.ShareLinks)
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
