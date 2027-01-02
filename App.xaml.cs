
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

            // Safely update existing SQLite columns.
            var connection = dbContext.Database.GetDbConnection();
            connection.Open();

            try
            {
                bool pinColumnExists = false;
                bool profilePictureColumnExists = false;

                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "PRAGMA table_info('ApplicationUsers');";

                    using var reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (reader.GetString(1) == "PinHash")
                        {
                            pinColumnExists = true;
                        }
                    }
                }

                using (var command = connection.CreateCommand())
                {
                    command.CommandText =
                        "PRAGMA table_info('Students');";

                    using var reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        if (reader.GetString(1) == "ProfilePicturePath")
                        {
                            profilePictureColumnExists = true;
                        }
                    }
                }

                if (!pinColumnExists)
                {
                    using var command = connection.CreateCommand();

                    command.CommandText =
                        "ALTER TABLE ApplicationUsers ADD COLUMN PinHash TEXT NULL;";

                    command.ExecuteNonQuery();
                }

                if (!profilePictureColumnExists)
                {
                    using var command = connection.CreateCommand();

                    command.CommandText =
                        "ALTER TABLE Students ADD COLUMN ProfilePicturePath TEXT NULL;";

                    command.ExecuteNonQuery();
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
