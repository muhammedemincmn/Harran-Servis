using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Servis.DataAccess;
using Servis.Entities;

namespace Servis.Business
{
    public sealed class Operations
    {
        private readonly string databaseFile;
        public Operations(string databaseFile) { this.databaseFile = databaseFile; }

        private ServiceDb Open() => new ServiceDb(databaseFile);

        public void Initialize()
        {
            using (var db = Open()) db.Database.EnsureCreated();
        }

        public bool HasUser()
        {
            using (var db = Open()) return db.Set<User>().Any();
        }

        public void CreateAdmin(string username, string password)
        {
            username = NormalizeUsername(username);
            if (username.Length < 3 || username.Length > 60 || password.Length < 10)
                throw new ValidationException("Kullanıcı adı 3–60, parola en az 10 karakter olmalıdır.");

            using (var db = Open())
            using (var transaction = db.Database.BeginTransaction())
            {
                if (db.Set<User>().Any()) throw new ValidationException("Yönetici hesabı zaten oluşturulmuş.");
                var salt = new byte[16];
                using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
                db.Add(new User
                {
                    Username = username,
                    PasswordHash = Convert.ToBase64String(salt) + "." + Convert.ToBase64String(Derive(password, salt))
                });
                db.SaveChanges();
                transaction.Commit();
            }
        }

        public User SignIn(string username, string password)
        {
            using (var db = Open())
            {
                var user = db.Set<User>().AsNoTracking().SingleOrDefault(x => x.Username == NormalizeUsername(username));
                if (user == null) return null;
                var parts = user.PasswordHash.Split('.');
                var expected = Convert.FromBase64String(parts[1]);
                var actual = Derive(password, Convert.FromBase64String(parts[0]));
                int mismatch = 0;
                for (int index = 0; index < expected.Length; index++) mismatch |= expected[index] ^ actual[index];
                if (mismatch != 0) return null;
                return new User { Id = user.Id, Username = user.Username };
            }
        }

        private static string NormalizeUsername(string value) => value.Trim().ToUpperInvariant();

        private static byte[] Derive(string password, byte[] salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, 600000, HashAlgorithmName.SHA256))
                return derive.GetBytes(32);
        }

        public List<T> List<T>() where T : Record
        {
            using (var db = Open()) return db.Set<T>().AsNoTracking().OrderBy(x => x.Id).ToList();
        }

        public List<Record> Lookup(Type type)
        {
            using (var db = Open())
            {
                if (type == typeof(Guardian)) return Read<Guardian>(db);
                if (type == typeof(School)) return Read<School>(db);
                if (type == typeof(Student)) return Read<Student>(db);
                if (type == typeof(Driver)) return Read<Driver>(db);
                if (type == typeof(Vehicle)) return Read<Vehicle>(db);
                if (type == typeof(Route)) return Read<Route>(db);
                if (type == typeof(Stop)) return Read<Stop>(db);
                if (type == typeof(Trip)) return Read<Trip>(db);
                throw new ArgumentException("Bilinmeyen kayıt türü.", nameof(type));
            }
        }

        private static List<Record> Read<T>(ServiceDb db) where T : Record =>
            db.Set<T>().AsNoTracking().ToList().Cast<Record>().OrderBy(x => x.Label).ToList();

        public void Save<T>(T record) where T : Record
        {
            using (var db = Open())
            using (var transaction = db.Database.BeginTransaction())
            {
                foreach (var property in typeof(T).GetProperties().Where(p => p.CanWrite && p.PropertyType == typeof(string)))
                    property.SetValue(record, ((string)property.GetValue(record))?.Trim());
                Validator.ValidateObject(record, new ValidationContext(record), true);
                CheckRecord(db, record);
                if (record.Id == 0) db.Add(record);
                else db.Update(record);
                db.SaveChanges();
                transaction.Commit();
            }
        }

        private static void CheckRecord(ServiceDb db, Record record)
        {
            if (record is Student student)
            {
                student.Number = student.Number.ToUpperInvariant();
                if (!student.Active && db.Set<Assignment>().Any(x => x.StudentId == student.Id && x.Ended == null))
                    throw new ValidationException("Öğrenciyi pasife almadan önce açık atamasını sonlandırın.");
            }

            if (record is Vehicle vehicle)
            {
                vehicle.Plate = vehicle.Plate.Replace(" ", "").ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(vehicle.Plate)) throw new ValidationException("Plaka zorunludur.");
                if (Occupancy(db, vehicle.Id) > vehicle.Capacity)
                    throw new ValidationException("Kapasite mevcut doluluğun altına düşürülemez.");
            }

            if (record is Stop stop && db.Set<Assignment>().Any(x => x.StopId == stop.Id && x.Trip.RouteId != stop.RouteId))
                throw new ValidationException("Atamalarda kullanılan durak başka bir güzergâha taşınamaz.");

            if (record is Trip trip)
            {
                var vehicleForTrip = db.Find<Vehicle>(trip.VehicleId);
                if (vehicleForTrip == null) throw new ValidationException("Bir araç seçin.");
                if (db.Set<Assignment>().Any(x => x.TripId == trip.Id && x.Stop.RouteId != trip.RouteId))
                    throw new ValidationException("Seferde farklı güzergâha ait atamalar bulunuyor.");
                int assigned = db.Set<Assignment>().Count(x => x.TripId == trip.Id && x.Ended == null);
                if (Occupancy(db, trip.VehicleId, trip.Id) + assigned > vehicleForTrip.Capacity)
                    throw new ValidationException("Seçilen aracın kapasitesi yetersiz.");
            }

            if (record is Assignment assignment) CheckAssignment(db, assignment);
            if (record is Expense expense && expense.Date.Date > DateTime.Today)
                throw new ValidationException("Gider tarihi gelecekte olamaz.");
        }

        private static int Occupancy(ServiceDb db, int vehicleId, int? excludeTrip = null) =>
            db.Set<Assignment>().Count(x => x.Trip.VehicleId == vehicleId && x.Ended == null
                && (!excludeTrip.HasValue || x.TripId != excludeTrip.Value));

        private static void CheckAssignment(ServiceDb db, Assignment assignment)
        {
            var student = db.Find<Student>(assignment.StudentId);
            var trip = db.Set<Trip>().Include(x => x.Vehicle).SingleOrDefault(x => x.Id == assignment.TripId);
            var stop = db.Find<Stop>(assignment.StopId);
            if (student == null || trip == null || stop == null)
                throw new ValidationException("Öğrenci, sefer ve durak seçin.");
            if (stop.RouteId != trip.RouteId) throw new ValidationException("Durak, seferin güzergâhında olmalıdır.");
            if (assignment.Started.Date > DateTime.Today || (assignment.Ended.HasValue &&
                (assignment.Ended.Value.Date < assignment.Started.Date || assignment.Ended.Value.Date > DateTime.Today)))
                throw new ValidationException("Atamanın başlangıç ve bitiş tarihlerini kontrol edin.");
            if (assignment.Ended.HasValue) return;
            if (!student.Active) throw new ValidationException("Pasif öğrenciye açık atama yapılamaz.");

            var open = db.Set<Assignment>().Where(x => x.Id != assignment.Id && x.Ended == null);
            if (open.Any(x => x.StudentId == assignment.StudentId))
                throw new ValidationException("Öğrencinin zaten açık bir ataması var.");
            if (open.Count(x => x.Trip.VehicleId == trip.VehicleId) >= trip.Vehicle.Capacity)
                throw new ValidationException("Aracın kapasitesi dolu.");
        }

        public void Delete<T>(int id) where T : Record
        {
            using (var db = Open())
            {
                var record = db.Find<T>(id);
                if (record == null) throw new ValidationException("Kayıt bulunamadı.");
                db.Remove(record);
                db.SaveChanges();
            }
        }

        public int CreateDebts(DateTime date, DateTime due)
        {
            var period = new DateTime(date.Year, date.Month, 1);
            if (due.Date < period) throw new ValidationException("Vade, borç döneminden önce olamaz.");
            using (var db = Open())
            using (var transaction = db.Database.BeginTransaction())
            {
                var current = db.Set<Debt>().Where(x => x.Period == period).Select(x => x.StudentId);
                var students = db.Set<Student>().Where(x => x.Active && !current.Contains(x.Id)).ToList();
                db.AddRange(students.Select(x => new Debt(x.Id, period, due, x.MonthlyFee)));
                db.SaveChanges();
                transaction.Commit();
                return students.Count;
            }
        }

        public Payment Collect(int debtId, int userId, int amount, DateTime date, string method)
        {
            using (var db = Open())
            using (var transaction = db.Database.BeginTransaction())
            {
                var debt = db.Find<Debt>(debtId);
                if (debt == null) throw new ValidationException("Borç kaydı bulunamadı.");
                var paid = db.Set<Payment>().Where(x => x.DebtId == debtId).Sum(x => (int?)x.Amount) ?? 0;
                if (amount <= 0 || amount > debt.Amount - paid)
                    throw new ValidationException("Tahsilat pozitif olmalı ve kalan borcu aşmamalıdır.");
                if (date.Date > DateTime.Today) throw new ValidationException("Ödeme tarihi gelecekte olamaz.");
                var payment = new Payment { DebtId = debtId, UserId = userId, Amount = amount, Date = date.Date, Method = method };
                Validator.ValidateObject(payment, new ValidationContext(payment), true);
                db.Add(payment);
                db.SaveChanges();
                transaction.Commit();
                return payment;
            }
        }

        public List<DebtRow> Debts()
        {
            using (var db = Open())
            {
                var totals = db.Set<Payment>().GroupBy(x => x.DebtId)
                    .Select(g => new { Id = g.Key, Amount = g.Sum(x => x.Amount) }).ToDictionary(x => x.Id, x => x.Amount);
                return db.Set<Debt>().AsNoTracking().Include(x => x.Student).OrderByDescending(x => x.Period).ToList()
                    .Select(x => new DebtRow { Id = x.Id, Student = x.Student.Label, Period = x.Period, Due = x.Due,
                        Amount = x.Amount / 100m, Paid = totals.TryGetValue(x.Id, out int amount) ? amount / 100m : 0m }).ToList();
            }
        }

        public List<PaymentRow> Payments()
        {
            using (var db = Open())
                return db.Set<Payment>().AsNoTracking().Include(x => x.Debt).ThenInclude(x => x.Student)
                    .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToList()
                    .Select(x => new PaymentRow { Id = x.Id, Student = x.Debt.Student.Label, Period = x.Debt.Period,
                        Date = x.Date, Method = x.Method, Amount = x.Amount / 100m }).ToList();
        }

        public Dashboard Summary(DateTime date)
        {
            var start = new DateTime(date.Year, date.Month, 1);
            var end = start.AddMonths(1);
            using (var db = Open())
            {
                return new Dashboard
                {
                    Students = db.Set<Student>().Count(x => x.Active),
                    Income = (db.Set<Payment>().Where(x => x.Date >= start && x.Date < end).Sum(x => (long?)x.Amount) ?? 0) / 100m,
                    Expense = (db.Set<Expense>().Where(x => x.Date >= start && x.Date < end).Sum(x => (long?)x.Amount) ?? 0) / 100m,
                    Vehicles = db.Set<Vehicle>().AsNoTracking().ToList().Select(x =>
                        new VehicleStatus { Plate = x.Label, Capacity = x.Capacity, Occupied = Occupancy(db, x.Id) }).ToList()
                };
            }
        }

        public void AddSampleData()
        {
            using (var db = Open())
            using (var transaction = db.Database.BeginTransaction())
            {
                if (db.Set<Student>().Any() || db.Set<School>().Any() || db.Set<Vehicle>().Any()
                    || db.Set<Route>().Any() || db.Set<Guardian>().Any() || db.Set<Driver>().Any())
                    throw new ValidationException("Örnek kayıtlar yalnızca boş işletme veritabanına eklenebilir.");

                var school = new School { Name = "Örnek Yıldız Ortaokulu", Address = "Örnek Mahalle" };
                var guardian = new Guardian { Name = "Örnek Veli", Phone = "000 000 00 00" };
                var first = new Student { Number = "DEMO-01", Name = "Deneme Öğrenci A", Grade = "6-A", School = school,
                    Guardian = guardian, MonthlyFee = 185000 };
                var second = new Student { Number = "DEMO-02", Name = "Deneme Öğrenci B", Grade = "7-B", School = school,
                    Guardian = guardian, MonthlyFee = 195000 };
                var route = new Route { Name = "Örnek Merkez" };
                var trip = new Trip { Name = "Merkez Sabah", Route = route,
                    Vehicle = new Vehicle { Plate = "00DEMO01", Capacity = 2 },
                    Driver = new Driver { Name = "Örnek Şoför", Phone = "000 000 00 00" } };
                var stop = new Stop { Name = "Örnek Meydan", Route = route, Sequence = 1 };
                db.Add(second);
                db.Add(new Assignment { Student = first, Trip = trip, Stop = stop });
                db.SaveChanges();
                transaction.Commit();
            }
        }
    }

    public sealed class DebtRow
    {
        public int Id { get; set; }
        public string Student { get; set; }
        public DateTime Period { get; set; }
        public DateTime Due { get; set; }
        public decimal Amount { get; set; }
        public decimal Paid { get; set; }
        public decimal Remaining => Amount - Paid;
    }

    public sealed class PaymentRow
    {
        public int Id { get; set; }
        public string Student { get; set; }
        public DateTime Period { get; set; }
        public DateTime Date { get; set; }
        public string Method { get; set; }
        public decimal Amount { get; set; }
    }

    public sealed class VehicleStatus
    {
        public string Plate { get; set; }
        public int Capacity { get; set; }
        public int Occupied { get; set; }
    }

    public sealed class Dashboard
    {
        public int Students { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public List<VehicleStatus> Vehicles { get; set; }
    }
}
