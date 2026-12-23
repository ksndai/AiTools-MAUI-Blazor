using AiTools.Core.Services.DB;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

Console.WriteLine("This is a migration helper tool.");

namespace AiTools.Migration
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            string dbPath = Path.Combine(Directory.GetCurrentDirectory(), "appdata_design.db3");
            optionsBuilder.UseSqlite($"Filename={dbPath}");

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}