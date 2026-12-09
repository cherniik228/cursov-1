using System;
using System.Windows;

namespace куровая
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Инициализация базы данных SQLite (rockets.db — можно открыть в DB Browser for SQLite)
            Database.Init();

            // Окно 1: регистрация / вход
            LoginWindow login = new LoginWindow();
            this.MainWindow = login;
            login.Show();
        }
    }
}
