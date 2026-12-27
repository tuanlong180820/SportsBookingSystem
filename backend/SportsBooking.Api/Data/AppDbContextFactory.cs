
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Data;

public class AppDbContextFactory
	: IDesignTimeDbContextFactory<AppDbContext>
{
	public AppDbContext CreateDbContext(string[] args)
	{
		var optionsBuilder =
			new DbContextOptionsBuilder<AppDbContext>();

		var connectionString =
			Environment.GetEnvironmentVariable(
				"ConnectionStrings__Default"
			);

		if (string.IsNullOrWhiteSpace(connectionString))
		{
			connectionString =
				"Host=localhost;Port=5432;" +
				"Database=sportsbooking;" +
				"Username=postgres;Password=postgres123";
		}

		optionsBuilder.UseNpgsql(connectionString);

		return new AppDbContext(optionsBuilder.Options);
	}
}
