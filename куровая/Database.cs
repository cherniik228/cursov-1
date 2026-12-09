using System;
using System.Collections.Generic;
using System.Data.SQLite;
// Убираем неоднозначность Path: в этом файле используется только System.IO.Path
using Path = System.IO.Path;

namespace куровая
{
    /// <summary>
    /// Класс работы с базой данных SQLite (файл rockets.db открыт через DB Browser for SQLite)
    /// </summary>
    public static class Database
    {
        // Путь к файлу базы данных (рядом с exe)
        public static string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "rockets.db");
        private static string ConnString = "Data Source=" + DbPath + ";Version=3;";

        /// <summary>
        /// Создание таблиц и наполнение магазина деталями (выполняется один раз)
        /// </summary>
        public static void Init()
        {
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();

                // Пользователи
                cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Users(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Login TEXT UNIQUE NOT NULL,
                    Password TEXT NOT NULL);";
                cmd.ExecuteNonQuery();

                // Части ракеты (для картинки справа)
                cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Parts(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT UNIQUE NOT NULL);";
                cmd.ExecuteNonQuery();

                // Детали (магазин)
                cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Details(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    PartId INTEGER NOT NULL,
                    Price REAL NOT NULL,
                    Description TEXT);";
                cmd.ExecuteNonQuery();

                // Купленные детали пользователя (сборка ракеты)
                cmd.CommandText = @"CREATE TABLE IF NOT EXISTS UserDetails(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    DetailId INTEGER NOT NULL,
                    BuyDate TEXT NOT NULL);";
                cmd.ExecuteNonQuery();

                // Наполнение справочников, если они пустые
                cmd.CommandText = "SELECT COUNT(*) FROM Parts;";
                long partsCount = Convert.ToInt64(cmd.ExecuteScalar());
                if (partsCount == 0)
                {
                    string[] parts = { "Корпус", "Двигатель", "Топливный бак", "Кабина пилота", "Финишная обшивка (стабилизаторы)" };
                    foreach (string p in parts)
                    {
                        cmd.CommandText = "INSERT INTO Parts(Name) VALUES (@n);";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@n", p);
                        cmd.ExecuteNonQuery();
                    }
                }

                cmd.CommandText = "SELECT COUNT(*) FROM Details;";
                long detailsCount = Convert.ToInt64(cmd.ExecuteScalar());
                if (detailsCount == 0)
                {
                    // partId соответствует Parts.Id (1..5)
                    object[,] details =
                    {
                        { "Алюминиевый корпус", 1, 15000.0, "Лёгкий и прочный корпус из алюминия" },
                        { "Углепластиковый корпус", 1, 32000.0, "Сверхлёгкий композитный корпус" },
                        { "Стальной корпус", 1, 9000.0, "Дешёвый, но тяжёлый" },
                        { "Твердотопливный двигатель ТД-100", 2, 25000.0, "Простой и надёжный" },
                        { "Жидкостный двигатель ЖД-250", 2, 60000.0, "Большая тяга, сложное обслуживание" },
                        { "Ионный двигатель ИД-10", 2, 120000.0, "Малая тяга, огромный ресурс" },
                        { "Бак 500 л", 3, 8000.0, "Небольшой запас топлива" },
                        { "Бак 1500 л", 3, 18000.0, "Средний запас топлива" },
                        { "Бак 5000 л", 3, 42000.0, "Большой запас топлива" },
                        { "Одноместная кабина", 4, 20000.0, "Пилот + приборы" },
                        { "Двухместная кабина", 4, 35000.0, "Пилот и пассажир" },
                        { "Кабина-лаборатория", 4, 90000.0, "Для научных миссий" },
                        { "Стабилизаторы X-4", 5, 5000.0, "Четыре стабилизатора" },
                        { "Кольцевой обтекатель", 5, 12000.0, "Улучшенная аэродинамика" },
                        { "Термозащитная обшивка", 5, 27000.0, "Для входа в атмосферу" }
                    };

                    for (int i = 0; i < details.GetLength(0); i++)
                    {
                        cmd.CommandText = "INSERT INTO Details(Name, PartId, Price, Description) VALUES (@n,@p,@pr,@d);";
                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@n", details[i, 0]);
                        cmd.Parameters.AddWithValue("@p", details[i, 1]);
                        cmd.Parameters.AddWithValue("@pr", details[i, 2]);
                        cmd.Parameters.AddWithValue("@d", details[i, 3]);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        /// <summary>
        /// Регистрация нового пользователя. Возвращает Id или -1, если логин занят / ошибка.
        /// </summary>
        public static long Register(string login, string password)
        {
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand check = conn.CreateCommand();
                check.CommandText = "SELECT COUNT(*) FROM Users WHERE Login=@l;";
                check.Parameters.AddWithValue("@l", login);
                if (Convert.ToInt64(check.ExecuteScalar()) > 0) return -1;

                SQLiteCommand ins = conn.CreateCommand();
                ins.CommandText = "INSERT INTO Users(Login, Password) VALUES (@l,@p); SELECT last_insert_rowid();";
                ins.Parameters.AddWithValue("@l", login);
                ins.Parameters.AddWithValue("@p", password);
                return Convert.ToInt64(ins.ExecuteScalar());
            }
        }

        /// <summary>
        /// Вход. Возвращает Id пользователя или -1, если не найдено.
        /// </summary>
        public static long Login(string login, string password)
        {
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id FROM Users WHERE Login=@l AND Password=@p;";
                cmd.Parameters.AddWithValue("@l", login);
                cmd.Parameters.AddWithValue("@p", password);
                object res = cmd.ExecuteScalar();
                return res == null ? -1 : Convert.ToInt64(res);
            }
        }

        /// <summary>
        /// Список всех частей ракеты: (Id, Name)
        /// </summary>
        public static List<KeyValuePair<long, string>> GetParts()
        {
            var list = new List<KeyValuePair<long, string>>();
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id, Name FROM Parts ORDER BY Id;";
                using (SQLiteDataReader r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new KeyValuePair<long, string>(r.GetInt64(0), r.GetString(1)));
            }
            return list;
        }

        /// <summary>
        /// Список деталей для выбранной части корабля
        /// </summary>
        public static List<DetailItem> GetDetailsByPart(long partId)
        {
            var list = new List<DetailItem>();
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = @"SELECT d.Id, d.Name, d.Price, d.Description,
                                    (SELECT COUNT(*) FROM UserDetails ud WHERE ud.DetailId=d.Id AND ud.UserId=@u) AS Owned
                                    FROM Details d WHERE d.PartId=@p ORDER BY d.Price;";
                cmd.Parameters.AddWithValue("@p", partId);
                cmd.Parameters.AddWithValue("@u", Session.UserId);
                using (SQLiteDataReader r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new DetailItem(r.GetInt64(0), r.GetString(1), r.GetDouble(2), r.GetString(3), r.GetInt64(4) > 0));
            }
            return list;
        }

        /// <summary>
        /// Покупка детали пользователем (сохраняется в UserDetails)
        /// </summary>
        public static bool BuyDetail(long detailId)
        {
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = "INSERT INTO UserDetails(UserId, DetailId, BuyDate) VALUES (@u,@d,@t);";
                cmd.Parameters.AddWithValue("@u", Session.UserId);
                cmd.Parameters.AddWithValue("@d", detailId);
                cmd.Parameters.AddWithValue("@t", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        /// <summary>
        /// Общая стоимость сборки пользователя
        /// </summary>
        public static double GetTotalCost()
        {
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = @"SELECT COALESCE(SUM(d.Price),0) FROM UserDetails ud
                                    JOIN Details d ON d.Id = ud.DetailId WHERE ud.UserId=@u;";
                cmd.Parameters.AddWithValue("@u", Session.UserId);
                return Convert.ToDouble(cmd.ExecuteScalar());
            }
        }

        /// <summary>
        /// Количество купленных деталей по части (для подсветки на картинке)
        /// </summary>
        public static long GetOwnedCountForPart(long partId)
        {
            using (SQLiteConnection conn = new SQLiteConnection(ConnString))
            {
                conn.Open();
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = @"SELECT COUNT(*) FROM UserDetails ud
                                    JOIN Details d ON d.Id = ud.DetailId
                                    WHERE ud.UserId=@u AND d.PartId=@p;";
                cmd.Parameters.AddWithValue("@u", Session.UserId);
                cmd.Parameters.AddWithValue("@p", partId);
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }
    }

    /// <summary>
    /// Текущая сессия (кто вошёл)
    /// </summary>
    public static class Session
    {
        public static long UserId = -1;
        public static string Login = "";
    }

    /// <summary>
    /// Элемент списка деталей (для ListBox)
    /// </summary>
    public class DetailItem
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public double Price { get; set; }
        public string Description { get; set; }
        public bool Owned { get; set; }

        public DetailItem(long id, string name, double price, string description, bool owned)
        {
            Id = id; Name = name; Price = price; Description = description; Owned = owned;
        }

        // Для привязки в XAML (ListBox ItemTemplate)
        public string PriceText { get { return "Цена: " + Price.ToString("N0") + " руб."; } }

        public System.Windows.Visibility OwnedVisibility
        {
            get { return Owned ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed; }
        }
    }
}
