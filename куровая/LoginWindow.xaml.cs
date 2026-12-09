using System;
using System.Windows;

namespace куровая
{
    /// <summary>
    /// Окно 1 — регистрация / вход в аккаунт
    /// </summary>
    public partial class LoginWindow : Window
    {
        private bool isRegisterMode = false; // false = вход, true = регистрация

        public LoginWindow()
        {
            InitializeComponent();
        }

        // Переключение между режимом входа и регистрации
        private void LnkToggle_Click(object sender, RoutedEventArgs e)
        {
            isRegisterMode = !isRegisterMode;
            if (isRegisterMode)
            {
                LblTitle.Text = "Регистрация";
                BtnAccept.Content = "Зарегистрироваться";
                LnkText.Text = "Уже есть аккаунт? Войти";
                PanelRepeat.Visibility = Visibility.Visible;
            }
            else
            {
                LblTitle.Text = "Вход в аккаунт";
                BtnAccept.Content = "Войти";
                LnkText.Text = "Нет аккаунта? Создать аккаунт";
                PanelRepeat.Visibility = Visibility.Collapsed;
            }
            LblError.Text = "";
        }

        // Кнопка "Войти" / "Зарегистрироваться"
        private void BtnAccept_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string pass = TxtPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
            {
                LblError.Text = "Заполните логин и пароль.";
                return;
            }

            if (isRegisterMode)
            {
                if (pass != TxtPassword2.Password)
                {
                    LblError.Text = "Пароли не совпадают.";
                    return;
                }
                long id = Database.Register(login, pass);
                if (id == -1)
                {
                    LblError.Text = "Такой логин уже занят. Попробуйте войти.";
                    return;
                }
                Session.UserId = id;
                Session.Login = login;
            }
            else
            {
                long id = Database.Login(login, pass);
                if (id == -1)
                {
                    LblError.Text = "Неверный логин или пароль.";
                    return;
                }
                Session.UserId = id;
                Session.Login = login;
            }

            // Открыть окно 2 — сборка ракеты
            MainWindow main = new MainWindow();
            Application.Current.MainWindow = main;
            main.Show();
            this.Close();
        }
    }
}
