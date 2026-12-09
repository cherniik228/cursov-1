using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace куровая
{
    /// <summary>
    /// Окно 2 — сборка ракеты: слева список деталей, справа картинка ракеты.
    /// Клик по части ракеты меняет список деталей под эту часть.
    /// </summary>
    public partial class MainWindow : Window
    {
        private long currentPartId = -1;
        private string currentPartName = "";

        // Соответствие: фигура на Canvas -> Id части из таблицы Parts
        private Dictionary<long, Shape> partToShape = new Dictionary<long, Shape>();
        private Dictionary<long, Brush> baseColors = new Dictionary<long, Brush>();

        public MainWindow()
        {
            InitializeComponent();

            LblUser.Text = "Пользователь: " + Session.Login;

            // Собираем кликабельные фигуры ракеты
            Part1.Tag = 1L; Part2.Tag = 2L; Part3.Tag = 3L; Part4.Tag = 4L; Part5.Tag = 5L;
            partToShape[1] = Part1;
            partToShape[2] = Part2;
            partToShape[3] = Part3;
            partToShape[4] = Part4;
            partToShape[5] = Part5;
            foreach (var kv in partToShape)
                baseColors[kv.Key] = kv.Value.Fill;

            UpdateSelectionHighlight();
            UpdateTotal();
        }

        // ==================== Клик по части ракеты ====================
        private void Part_Click(object sender, MouseButtonEventArgs e)
        {
            Shape shape = sender as Shape;
            if (shape == null || shape.Tag == null) return;

            currentPartId = Convert.ToInt64(shape.Tag);

            // Название части берём из БД (таблица Parts)
            string name = "Часть " + currentPartId;
            foreach (KeyValuePair<long, string> p in Database.GetParts())
                if (p.Key == currentPartId) { name = p.Value; break; }
            currentPartName = name;

            LblPartTitle.Text = "Детали для части: " + name;
            LoadDetails();
            UpdateSelectionHighlight();
        }

        // Подсветка выбранной и купленных частей на картинке
        private void UpdateSelectionHighlight()
        {
            foreach (KeyValuePair<long, Shape> kv in partToShape)
            {
                if (kv.Key == currentPartId)
                    kv.Value.Fill = new SolidColorBrush(Color.FromRgb(0x3D, 0x7E, 0xFF)); // выбрана
                else if (Database.GetOwnedCountForPart(kv.Key) > 0)
                    kv.Value.Fill = new SolidColorBrush(Color.FromRgb(0x3C, 0xB9, 0x6E)); // куплено
                else
                    kv.Value.Fill = baseColors[kv.Key];
            }
        }

        // Загрузка списка деталей слева из БД
        private void LoadDetails()
        {
            LstDetails.ItemsSource = null;
            BtnBuy.IsEnabled = false;
            if (currentPartId <= 0) return;

            List<DetailItem> items = Database.GetDetailsByPart(currentPartId);
            LstDetails.ItemsSource = items;
            if (items.Count == 0)
                LblPartTitle.Text += "  (нет доступных деталей)";
        }

        private void LstDetails_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BtnBuy.IsEnabled = LstDetails.SelectedItem != null;
        }

        // ==================== Покупка ====================
        private void BtnBuy_Click(object sender, RoutedEventArgs e)
        {
            DetailItem item = LstDetails.SelectedItem as DetailItem;
            if (item == null) return;

            MessageBoxResult res = MessageBox.Show(
                "Купить «" + item.Name + "» за " + item.Price.ToString("N0") + " руб.?",
                "Покупка детали", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res != MessageBoxResult.Yes) return;

            if (Database.BuyDetail(item.Id))
            {
                MessageBox.Show("Деталь «" + item.Name + "» добавлена в вашу сборку!\nЗапись сохранена в базе данных rockets.db",
                    "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadDetails();          // перезагрузить список (появится отметка "куплено")
                // сохраняем выделение той же детали
                foreach (object o in LstDetails.Items)
                {
                    DetailItem d = o as DetailItem;
                    if (d != null && d.Id == item.Id) { LstDetails.SelectedItem = d; break; }
                }
                UpdateSelectionHighlight();
                UpdateTotal();
            }
            else
            {
                MessageBox.Show("Ошибка покупки.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateTotal()
        {
            LblTotal.Text = "Итого потрачено: " + Database.GetTotalCost().ToString("N0") + " руб.";
        }

        // ==================== Выход ====================
        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            Session.UserId = -1;
            Session.Login = "";
            LoginWindow login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            this.Close();
        }
    }
}
