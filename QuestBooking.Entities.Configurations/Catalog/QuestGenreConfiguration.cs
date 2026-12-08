using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuestBooking.Entities.Catalog;

namespace QuestBooking.Entities.Configurations.Catalog;

internal sealed class QuestGenreConfiguration : IEntityTypeConfiguration<QuestGenre>
{
    public void Configure(EntityTypeBuilder<QuestGenre> builder)
    {
        builder.ToTable("quest_genres", "public");
        builder.HasKey(x => new { x.QuestId, x.GenreId }).HasName("quest_genres_pkey");
        builder.HasOne(x => x.Quest).WithMany(x => x.Genres).HasForeignKey(x => x.QuestId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("quest_genres_quest_id_fkey");
        builder.HasOne(x => x.Genre).WithMany().HasForeignKey(x => x.GenreId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("quest_genres_genre_id_fkey");
    }
}
