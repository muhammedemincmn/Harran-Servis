using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Servis.DataAccess;
using Servis.Entities;

namespace Servis.Business
{
    public static class DemoData
    {
        private static readonly string[] Names = "İbrahim Ecrin Yusuf Zeynep Halil Elif Emir Meryem Ömer Zehra Eymen Duru Kerem Ayşe Mustafa Nehir Ahmet Esma Hamza Miray Ali Azra Mehmet Berfin Enes İpek Efe Tuğba Furkan Hira".Split();
        private static readonly string[] Adults = "Mehmet Fatma Halil Emine Mahmut Hatice İbrahim Zeliha Salih Leyla Abdullah Rabia Bekir Sema Hasan Nursel Ahmet Fadime Mustafa Ayşe Osman Dilek Hüseyin Zeynep".Split();
        private static readonly string[] Surnames = "Aydın Demir Kaya Aslan Yıldız Güneş Çelik Bulut Işık Karaca Çınar Acar Özkan Yılmaz Aksoy Ergin Kılıç Durmaz Yalçın Arı Şahin Polat Kurt Toprak Güler Akbaş Çetin Ekinci Dağ Koç".Split();
        private static readonly string[] Areas = "Akbayır Narlıkuyu Doğukent Seyrantepe Karşıyaka Bahçelievler Devteyşti Sırrın Yenice Akşemsettin Batıkent Hayati-Harrani".Split();
        private static readonly string[] Districts = { "Karaköprü", "Haliliye", "Eyyübiye" };
        private static readonly string[] Schools = { "Fırat", "Güneşli Bahçe", "Kuzey Yıldızı", "Bilgi Çınarı",
            "İpek Yolu", "Ufuk", "Güney Işığı", "Başak", "Harran Ovası", "Göbeklitepe", "Yeni Nesil", "Balıklıgöl" };
        private static readonly string[] Places = { "Parkı", "Pazar Yeri", "Aile Sağlığı Merkezi", "Muhtarlığı", "Cami Önü", "Kavşağı" };
        private static readonly string[] Prefixes = { "532", "505", "553", "542", "535", "506", "544", "530", "552", "538" };

        private static string DemoPhone(int index)
        {
            int exchange = 200 + (index * 137 + 41) % 797;
            return $"0 ({Prefixes[index % Prefixes.Length]}) {exchange} •• {(index * 31 + 17) % 100:D2}";
        }

        public static User OpenDemo(string file)
        {
            using (var db = new ServiceDb(file))
            {
                db.Database.EnsureCreated();
                using (var transaction = db.Database.BeginTransaction())
                {
                    var existing = db.Set<User>().AsNoTracking().SingleOrDefault();
                    if (existing != null) return existing;
                    var user = new User { Username = "DEMO" };
                    db.Add(user);
                    var today = DateTime.Today;
                    var first = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
                    var students = new List<Student>();
                    var random = new Random(1729);
                    for (int i = 0; i < Areas.Length; i++)
                    {
                        string area = Areas[i].Replace('-', ' ');
                        string district = Districts[i / 4];
                        var school = new School { Name = Schools[i] + " Ortaokulu",
                            Address = $"{area} Mah. {101 + i * 7}. Sok. No {4 + i * 3}, {district} / Şanlıurfa" };
                        var route = new Route { Name = district + " • " + area };
                        var stops = Places.Select((place, n) => new Stop { Name = area + " " + place,
                            Route = route, Sequence = n + 1 }).ToArray();
                        db.AddRange(stops);
                        var trips = new List<Trip>();
                        for (int j = 0; j < 2; j++)
                        {
                            int index = 2 * i + j;
                            var vehicle = new Vehicle { Plate = "63S" + (148 + (index * 173) % 1399).ToString("D4"), Capacity = 20 + index % 4 };
                            var driver = new Driver { Name = Adults[index] + " " + Surnames[(index + 5) % Surnames.Length],
                                Phone = DemoPhone(index + 500) };
                            var trip = new Trip { Name = area + (j == 0 ? " • 07.10" : " • 07.35"),
                                Vehicle = vehicle, Driver = driver, Route = route };
                            trips.Add(trip);
                            db.Add(trip);
                            for (int m = 0; m < 6; m++)
                            {
                                var month = first.AddMonths(m);
                                db.Add(new Expense { Vehicle = vehicle, User = user, Category = "Yakıt",
                                    Description = district + " hattı • Motorin", Date = month.AddDays(Math.Min((index * 7 + m) % 24, (today - month).Days)), Amount = random.Next(7200, 12500) * 100 });
                                if ((index + m) % 3 == 0)
                                    db.Add(new Expense { Vehicle = vehicle, User = user, Category = "Bakım",
                                        Description = "Periyodik servis", Date = month, Amount = random.Next(1800, 5300) * 100 });
                            }
                        }
                        Guardian guardian = null;
                        for (int j = 0; j < 36; j++)
                        {
                            int index = students.Count;
                            int family = j % 6 == 1 ? index - 1 : index;
                            var surname = Surnames[(family / Names.Length + family * 7) % Surnames.Length];
                            if (j % 6 != 1)
                                guardian = new Guardian { Name = Adults[(index + 9 + i) % Adults.Length] + " " + surname,
                                    Phone = DemoPhone(index) };
                            var student = new Student { Number = "63-" + (1001 + index), Name = Names[index % Names.Length] + " " + surname,
                                Grade = (5 + j % 4) + "-" + (char)('A' + j % 3), Guardian = guardian, School = school,
                                MonthlyFee = (2450 + 150 * (index % 8)) * 100 };
                            students.Add(student);
                            db.Add(student);
                            if (j < 35)
                                db.Add(new Assignment { Student = student, Trip = trips[j < 17 + i % 4 ? 0 : 1], Stop = stops[j % 6], Started = first });
                        }
                    }
                    db.SaveChanges();
                    var debts = new List<Debt>();
                    foreach (var student in students)
                    {
                        for (int m = 0; m < 6; m++)
                        {
                            var month = first.AddMonths(m);
                            debts.Add(new Debt(student.Id, month, month.AddDays(14), student.MonthlyFee));
                        }
                    }
                    db.AddRange(debts);
                    db.SaveChanges();
                    foreach (var debt in debts)
                    {
                        int score = random.Next(100);
                        bool current = debt.Period == first.AddMonths(5);
                        if (score < (current ? 19 : 5)) continue;
                        var date = debt.Period.AddDays(random.Next(0, Math.Min(23, (today - debt.Period).Days + 1)));
                        bool partial = score < (current ? 39 : 13);
                        bool split = score > 83;
                        int amount = partial || split ? debt.Amount / 2 : debt.Amount;
                        db.Add(new Payment { User = user, DebtId = debt.Id, Date = date, Amount = amount,
                            Method = new[] { "Kart", "Nakit", "Banka havalesi" }[random.Next(3)] });
                        if (split) db.Add(new Payment { User = user, DebtId = debt.Id, Date = date,
                            Amount = debt.Amount - amount, Method = "Kart" });
                    }
                    db.SaveChanges();
                    transaction.Commit();
                    return user;
                }
            }
        }
    }
}
