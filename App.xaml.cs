
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudentGradeManagement.Data;

namespace StudentGradeManagement
{
    public partial class App : Application
    {
        public App(IServiceScopeFactory scopeFactory)
        {
            InitializeComponent();

            using var scope = scopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            // Create the database and tables if they do not exist.
            dbContext.Database.EnsureCreated();

            // Safely add PinHash to an existing ApplicationUsers table.
            var connection = dbContext.Database.GetDbConnection();
            connection.Open();

            try
            {
                using var command = connection.CreateCommand();

                command.CommandText =
                    "PRAGMA table_info('ApplicationUsers');";

                bool pinColumnExists = false;

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (reader.GetString(1) == "PinHash")
                        {
                            pinColumnExists = true;
                            break;
                        }
                    }
                }

                if (!pinColumnExists)
                {
                    using var alterCommand = connection.CreateCommand();

                    alterCommand.CommandText =
                        "ALTER TABLE ApplicationUsers ADD COLUMN PinHash TEXT NULL;";

                    alterCommand.ExecuteNonQuery();
                }
            }
            finally
            {
                connection.Close();
            }
        }

        protected override Window CreateWindow(
            IActivationState? activationState)
        {
            return new Window(new MainPage())
            {
                Title = "StudentGradeManagement"
            };
        }
    }
}
