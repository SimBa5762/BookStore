using System.Windows;
using bookstore.DB;
using bookstore.Services;

namespace bookstore
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                DbManager.Initialize();
                AppDataService.LoadFromDatabase();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не вдалося ініціалізувати базу даних:\n{ex.Message}",
                    "Помилка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
                return;
            }

            base.OnStartup(e);
        }
    }
}