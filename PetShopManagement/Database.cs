using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace PetShopManagement
{
    public class SaleRecord
    {
        public int Id { get; set; }
        public string PetName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal TotalPrice { get; set; }
        public string SaleDate { get; set; } = "";
    }

    public class AppointmentRecord
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string PetName { get; set; } = "";
        public string VisitDate { get; set; } = "";
        public string TimeSlot { get; set; } = "";
        public string Status { get; set; } = "Confirmed";
    }

    public class ReviewRecord
    {
        public int Id { get; set; }
        public string PetName { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public int Rating { get; set; }
        public string Comment { get; set; } = "";
        public string ReviewDate { get; set; } = "";
    }

    public class PetRatingSummary
    {
        public string PetName { get; set; } = "";
        public string Type { get; set; } = "";
        public int Stock { get; set; }
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public string StarDisplay { get; set; } = "";
        public string StockStatus => Stock <= 2 ? "⚠ LOW STOCK" : "OK";
    }

    public static class Database
    {
        private static string Conn(string db = "PetShopDB")
        {
            return $@"Server=(localdb)\mssqllocaldb;Database={db};Trusted_Connection=True;TrustServerCertificate=True;";
        }

        public static void Initialize()
        {
            using (var masterCon = new SqlConnection(Conn("master")))
            {
                masterCon.Open();
                using var createDb = new SqlCommand(
                    "IF DB_ID('PetShopDB') IS NULL CREATE DATABASE PetShopDB;", masterCon);
                createDb.ExecuteNonQuery();
            }

            Run(@"
                IF OBJECT_ID('dbo.Pets', 'U') IS NULL
                CREATE TABLE dbo.Pets (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    Name NVARCHAR(50) NOT NULL,
                    Type NVARCHAR(30) NOT NULL,
                    Breed NVARCHAR(50) NOT NULL,
                    Age INT NOT NULL CHECK (Age BETWEEN 0 AND 100),
                    Price DECIMAL(10,2) NOT NULL CHECK (Price > 0),
                    Stock INT NOT NULL DEFAULT 5
                );");

            Run(@"
                IF COL_LENGTH('dbo.Pets', 'Stock') IS NULL
                ALTER TABLE dbo.Pets ADD Stock INT NOT NULL DEFAULT 5;");

            Run(@"
                IF OBJECT_ID('dbo.Sales', 'U') IS NULL
                CREATE TABLE dbo.Sales (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    PetName NVARCHAR(50) NOT NULL,
                    Quantity INT NOT NULL,
                    TotalPrice DECIMAL(10,2) NOT NULL,
                    SaleDate NVARCHAR(30) NOT NULL
                );");

            Run(@"
                IF OBJECT_ID('dbo.Appointments', 'U') IS NULL
                CREATE TABLE dbo.Appointments (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    CustomerName NVARCHAR(80) NOT NULL,
                    Phone NVARCHAR(30) NOT NULL,
                    PetName NVARCHAR(50) NOT NULL,
                    VisitDate NVARCHAR(30) NOT NULL,
                    TimeSlot NVARCHAR(30) NOT NULL,
                    Status NVARCHAR(20) NOT NULL DEFAULT 'Confirmed'
                );");

            Run(@"
                IF OBJECT_ID('dbo.Reviews', 'U') IS NULL
                CREATE TABLE dbo.Reviews (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    PetName NVARCHAR(50) NOT NULL,
                    CustomerName NVARCHAR(80) NOT NULL,
                    Rating INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
                    Comment NVARCHAR(300) NOT NULL,
                    ReviewDate NVARCHAR(30) NOT NULL
                );");

            EnsureCategory("Dog", new[]
            {
                ("Buddy", "Golden Retriever", 2, 45000m),
                ("Rocky", "German Shepherd", 3, 60000m),
                ("Max", "Labrador", 4, 40000m),
                ("Bella", "Beagle", 1, 35000m),
                ("Simba", "Pomeranian", 2, 30000m)
            });

            EnsureCategory("Cat", new[]
            {
                ("Milo", "Persian", 1, 25000m),
                ("Luna", "Siamese", 2, 28000m),
                ("Oliver", "British Shorthair", 3, 32000m),
                ("Coco", "Bengal", 1, 27000m),
                ("Leo", "Maine Coon", 4, 38000m)
            });

            EnsureCategory("Rabbit", new[]
            {
                ("Snowy", "Holland Lop", 1, 12000m),
                ("Clover", "Lionhead", 2, 10000m),
                ("Thumper", "Dutch", 1, 9000m),
                ("Oreo", "Mini Rex", 2, 11000m),
                ("Daisy", "Angora", 1, 14000m)
            });

            EnsureCategory("Bird", new[]
            {
                ("Kiwi", "Budgie Parakeet", 1, 5000m),
                ("Sky", "Cockatiel", 2, 15000m),
                ("Mango", "Lovebird", 1, 8000m),
                ("Pearl", "Zebra Finch", 1, 3000m),
                ("Rio", "Sun Conure", 2, 22000m)
            });
        }

        private static void EnsureCategory(string type, (string Name, string Breed, int Age, decimal Price)[] samples)
        {
            using var con = new SqlConnection(Conn());
            con.Open();

            using (var countCmd = new SqlCommand("SELECT COUNT(*) FROM Pets WHERE Type = @type", con))
            {
                countCmd.Parameters.AddWithValue("@type", type);
                int existing = Convert.ToInt32(countCmd.ExecuteScalar());
                if (existing >= 5) return;
            }

            foreach (var s in samples)
            {
                using var check = new SqlCommand("SELECT COUNT(*) FROM Pets WHERE Name = @n AND Type = @t", con);
                check.Parameters.AddWithValue("@n", s.Name);
                check.Parameters.AddWithValue("@t", type);
                int exists = Convert.ToInt32(check.ExecuteScalar());
                if (exists > 0) continue;

                using var ins = new SqlCommand(
                    "INSERT INTO Pets (Name, Type, Breed, Age, Price, Stock) VALUES (@n, @t, @b, @a, @p, 5)", con);
                ins.Parameters.AddWithValue("@n", s.Name);
                ins.Parameters.AddWithValue("@t", type);
                ins.Parameters.AddWithValue("@b", s.Breed);
                ins.Parameters.AddWithValue("@a", s.Age);
                ins.Parameters.AddWithValue("@p", s.Price);
                ins.ExecuteNonQuery();
            }
        }

        private static void Run(string sql, Pet? p = null)
        {
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand(sql, con);
            if (p != null)
            {
                cmd.Parameters.AddWithValue("@id", p.Id);
                cmd.Parameters.AddWithValue("@name", p.Name);
                cmd.Parameters.AddWithValue("@type", p.Type);
                cmd.Parameters.AddWithValue("@breed", p.Breed);
                cmd.Parameters.AddWithValue("@age", p.Age);
                cmd.Parameters.AddWithValue("@price", p.Price);
                cmd.Parameters.AddWithValue("@stock", p.Stock);
            }
            con.Open();
            cmd.ExecuteNonQuery();
        }

        public static List<Pet> GetAll()
        {
            var list = new List<Pet>();
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand("SELECT Id, Name, Type, Breed, Age, Price, Stock FROM Pets ORDER BY Id", con);
            con.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Pet
                {
                    Id = r.GetInt32(0),
                    Name = r.GetString(1),
                    Type = r.GetString(2),
                    Breed = r.GetString(3),
                    Age = r.GetInt32(4),
                    Price = r.GetDecimal(5),
                    Stock = r.GetInt32(6)
                });
            }
            return list;
        }

        public static void Add(Pet p)
        {
            Run(@"INSERT INTO Pets (Name, Type, Breed, Age, Price, Stock) 
                  VALUES (@name, @type, @breed, @age, @price, @stock)", p);
        }

        public static void Update(Pet p)
        {
            Run(@"UPDATE Pets 
                  SET Name = @name, Type = @type, Breed = @breed, Age = @age, Price = @price, Stock = @stock 
                  WHERE Id = @id", p);
        }

        public static void Delete(int id)
        {
            Run("DELETE FROM Pets WHERE Id = @id", new Pet { Id = id });
        }

        public static void RecordSale(string petName, int qty, decimal total)
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand(
                "INSERT INTO Sales (PetName, Quantity, TotalPrice, SaleDate) VALUES (@n, @q, @t, @d)", con);
            cmd.Parameters.AddWithValue("@n", petName);
            cmd.Parameters.AddWithValue("@q", qty);
            cmd.Parameters.AddWithValue("@t", total);
            cmd.Parameters.AddWithValue("@d", date);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        public static List<SaleRecord> GetSales()
        {
            var list = new List<SaleRecord>();
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand("SELECT Id, PetName, Quantity, TotalPrice, SaleDate FROM Sales ORDER BY Id DESC", con);
            con.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new SaleRecord
                {
                    Id = r.GetInt32(0),
                    PetName = r.GetString(1),
                    Quantity = r.GetInt32(2),
                    TotalPrice = r.GetDecimal(3),
                    SaleDate = r.GetString(4)
                });
            }
            return list;
        }

        public static void AddAppointment(AppointmentRecord a)
        {
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand(
                @"INSERT INTO Appointments (CustomerName, Phone, PetName, VisitDate, TimeSlot, Status)
                  VALUES (@cn, @ph, @pn, @vd, @ts, @st)", con);
            cmd.Parameters.AddWithValue("@cn", a.CustomerName);
            cmd.Parameters.AddWithValue("@ph", a.Phone);
            cmd.Parameters.AddWithValue("@pn", a.PetName);
            cmd.Parameters.AddWithValue("@vd", a.VisitDate);
            cmd.Parameters.AddWithValue("@ts", a.TimeSlot);
            cmd.Parameters.AddWithValue("@st", a.Status);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        public static List<AppointmentRecord> GetAppointments()
        {
            var list = new List<AppointmentRecord>();
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand(
                "SELECT Id, CustomerName, Phone, PetName, VisitDate, TimeSlot, Status FROM Appointments ORDER BY Id DESC", con);
            con.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new AppointmentRecord
                {
                    Id = r.GetInt32(0),
                    CustomerName = r.GetString(1),
                    Phone = r.GetString(2),
                    PetName = r.GetString(3),
                    VisitDate = r.GetString(4),
                    TimeSlot = r.GetString(5),
                    Status = r.GetString(6)
                });
            }
            return list;
        }

        public static void DeleteAppointment(int id)
        {
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand("DELETE FROM Appointments WHERE Id = @id", con);
            cmd.Parameters.AddWithValue("@id", id);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        public static void AddReview(ReviewRecord r)
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand(
                @"INSERT INTO Reviews (PetName, CustomerName, Rating, Comment, ReviewDate)
                  VALUES (@pn, @cn, @rt, @cm, @rd)", con);
            cmd.Parameters.AddWithValue("@pn", r.PetName);
            cmd.Parameters.AddWithValue("@cn", r.CustomerName);
            cmd.Parameters.AddWithValue("@rt", r.Rating);
            cmd.Parameters.AddWithValue("@cm", r.Comment);
            cmd.Parameters.AddWithValue("@rd", date);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        public static List<ReviewRecord> GetReviews()
        {
            var list = new List<ReviewRecord>();
            using var con = new SqlConnection(Conn());
            using var cmd = new SqlCommand(
                "SELECT Id, PetName, CustomerName, Rating, Comment, ReviewDate FROM Reviews ORDER BY Id DESC", con);
            con.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new ReviewRecord
                {
                    Id = r.GetInt32(0),
                    PetName = r.GetString(1),
                    CustomerName = r.GetString(2),
                    Rating = r.GetInt32(3),
                    Comment = r.GetString(4),
                    ReviewDate = r.GetString(5)
                });
            }
            return list;
        }

        public static double GetAverageRating(string petName)
        {
            var reviews = GetReviews().Where(r => r.PetName.Equals(petName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (reviews.Count == 0) return 0;
            return Math.Round(reviews.Average(r => r.Rating), 1);
        }

        public static List<PetRatingSummary> GetPetRatingSummaries()
        {
            var pets = GetAll();
            var reviews = GetReviews();
            var list = new List<PetRatingSummary>();

            foreach (var p in pets)
            {
                var petRevs = reviews.Where(r => r.PetName.Equals(p.Name, StringComparison.OrdinalIgnoreCase)).ToList();
                double avg = petRevs.Count > 0 ? Math.Round(petRevs.Average(r => r.Rating), 1) : 0;
                int fullStars = (int)Math.Round(avg);
                string stars = petRevs.Count == 0 ? "No reviews" : new string('★', fullStars) + new string('☆', 5 - fullStars) + $" ({avg:0.0})";

                list.Add(new PetRatingSummary
                {
                    PetName = p.Name,
                    Type = p.Type,
                    Stock = p.Stock,
                    ReviewCount = petRevs.Count,
                    AverageRating = avg,
                    StarDisplay = stars
                });
            }

            return list;
        }
    }
}