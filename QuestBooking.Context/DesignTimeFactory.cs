using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QuestBooking.Context;

internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<QuestBookingDbContext>
{
    public QuestBookingDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<QuestBookingDbContext>();
        ContextRegistration.Configure(builder, "Host=localhost;Database=questbooking");
        return new QuestBookingDbContext(builder.Options);
    }
}
