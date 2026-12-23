namespace AiTools.Core.Services.DB;

/// <summary>
/// アプリケーションのデータベース操作を管理するEntity Framework Coreのコンテキストクラス。
/// </summary>
public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>履歴</summary>
    public DbSet<History> Histories { get; set; }

    /// <summary>音声キャッシュ</summary>
    public DbSet<AudioCache> AudioCaches { get; set; }

    /// <summary>コメント</summary>
    public DbSet<Comment> Comments { get; set; }

    /// <summary>ポッドキャスト対話</summary>
    public DbSet<PodcastDialogue> PodcastDialogues { get; set; }

    /// <summary>音声参照</summary>
    public DbSet<AudioReference> AudioReferences { get; set; }

    /// <summary>LLM実行ログ</summary>
    public DbSet<LlmExecutionLog> LlmExecutionLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- History (履歴) の設定 ---
        modelBuilder.Entity<History>(entity =>
        {
            entity.HasMany(s => s.Comments)
                  .WithOne(c => c.History)
                  .HasForeignKey(c => c.HistoryId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(s => s.PodcastDialogues)
                  .WithOne(pd => pd.History)
                  .HasForeignKey(pd => pd.HistoryId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(s => s.AudioReferences)
                  .WithOne(a => a.History)
                  .HasForeignKey(a => a.HistoryId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(s => s.LlmExecutionLogs)
                  .WithOne(l => l.History)
                  .HasForeignKey(l => l.HistoryId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => s.CreatedAt);
        });

        // --- AudioReference (音声参照) の設定 ---
        modelBuilder.Entity<AudioReference>(entity =>
        {
            entity.HasOne(afr => afr.AudioCache)
                  .WithMany()
                  .HasForeignKey(afr => afr.AudioCacheId)
                  .OnDelete(DeleteBehavior.Cascade);

            // 複合インデックス
            entity.HasIndex(afr => new { afr.HistoryId, afr.TaskType });
        });

        // --- LlmExecutionLog (LLM実行ログ) の設定 ---
        modelBuilder.Entity<LlmExecutionLog>(entity =>
        {
            entity.HasIndex(l => new { l.HistoryId, l.TaskType, l.ExecutedAt });
        });

        // --- Comment (コメント) の設定 ---
        modelBuilder.Entity<Comment>(entity =>
        {
            entity.HasOne(c => c.Parent)
                  .WithMany(c => c.Replies)
                  .HasForeignKey(c => c.ParentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // --- その他インデックス ---
        modelBuilder.Entity<PodcastDialogue>()
            .HasIndex(pd => new { pd.HistoryId, pd.OrderIndex });

        modelBuilder.Entity<AudioCache>()
            .HasIndex(a => a.CreatedAt);
    }
}