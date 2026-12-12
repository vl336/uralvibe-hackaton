using HrAssistant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Data.Contexts;

public sealed class HrAssistantDbContext(DbContextOptions<HrAssistantDbContext> options)
    : DbContext(options)
{
    public DbSet<AnalyticsResult> AnalyticsResults => Set<AnalyticsResult>();

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<ReportPanel> ReportPanels => Set<ReportPanel>();

    public DbSet<ResultChart> ResultCharts => Set<ResultChart>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
            entity.Property(e => e.ResultId).HasColumnName("result_id");
            entity.Property(e => e.SourceId).HasColumnName("source_id");
            entity.Property(e => e.Sql).HasColumnName("sql");

            entity.HasOne(d => d.Result).WithMany(p => p.ResultCharts)
                .HasForeignKey(d => d.ResultId)
                .HasConstraintName("result_charts_result_id_fkey");
        });
    }
}
