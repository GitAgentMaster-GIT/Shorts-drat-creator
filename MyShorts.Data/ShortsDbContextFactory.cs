using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MyShorts.Data;

public class ShortsDbContextFactory : IDesignTimeDbContextFactory<ShortsDbContext>
{
    public ShortsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ShortsDbContext>();
        optionsBuilder.UseSqlite("Data Source=MyShortsAI.db");
        return new ShortsDbContext(optionsBuilder.Options);
    }
}
