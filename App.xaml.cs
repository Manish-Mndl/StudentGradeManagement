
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

            // Create the database and its tables if they do not exist.
            using var scope = scopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            dbContext.Database.EnsureCreated();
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
