using System.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Servis.Entities;

namespace Servis.DataAccess
{
    public sealed class ServiceDb : DbContext
    {
        private readonly string connection;

        public ServiceDb(string file)
        {
            connection = new SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true }.ToString();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            options.UseSqlite(connection);
        }

        protected override void OnModelCreating(ModelBuilder model)
        {
            model.Entity<Guardian>();
            model.Entity<School>();
            model.Entity<Student>().HasIndex(x => x.Number).IsUnique();
            model.Entity<Vehicle>().HasIndex(x => x.Plate).IsUnique();
            model.Entity<Driver>();
            model.Entity<Route>();
            model.Entity<Stop>().HasIndex(x => new { x.RouteId, x.Sequence }).IsUnique();
            model.Entity<Trip>();
            model.Entity<Assignment>().HasIndex(x => x.StudentId).IsUnique().HasFilter("Ended IS NULL");
            model.Entity<Debt>().HasIndex(x => new { x.StudentId, x.Period }).IsUnique();
            model.Entity<Payment>();
            model.Entity<Expense>();
            model.Entity<User>().HasIndex(x => x.Username).IsUnique();

            foreach (var entity in model.Model.GetEntityTypes().ToList())
            {
                model.Entity(entity.ClrType).Ignore(nameof(Record.Label));
                foreach (var relation in entity.GetForeignKeys())
                    relation.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
