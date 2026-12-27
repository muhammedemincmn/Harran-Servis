using System;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Servis.Business;
using Servis.Entities;

namespace Servis.UI
{
    internal static class SmokeTest
    {
        public static int Run(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            var log = Path.Combine(outputDirectory, "self-test.txt");
            try
            {
                var operations = new Operations(Path.Combine(outputDirectory, Guid.NewGuid() + ".sqlite"));
                operations.Initialize();
                string password = Guid.NewGuid().ToString();
                operations.CreateAdmin("TestYonetici", password);
                Require(operations.SignIn("TestYonetici", password + "-yanlış") == null, "Hatalı parola reddi");
                var user = operations.SignIn("TestYonetici", password);
                Require(user != null, "Yönetici girişi");
                operations.AddSampleData();
                Require(operations.List<Student>().Count == 2, "Örnek veri");
                var second = operations.List<Student>().Single(x => x.Number == "DEMO-02");
                var trip = operations.List<Trip>().Single();
                var stop = operations.List<Stop>().Single();
                var assignment = new Assignment { StudentId = second.Id, StopId = stop.Id, TripId = trip.Id };
                var vehicle = operations.List<Vehicle>().Single();
                vehicle.Capacity = 1;
                operations.Save(vehicle);
                Reject(() => operations.Save(assignment), "Dolu araç reddedilmeli.");
                vehicle.Capacity = 2;
                operations.Save(vehicle);
                operations.Save(assignment);
                Require(operations.Summary(DateTime.Today).Vehicles.Single().Occupied == 2, "Kapasite ve atama");
                Reject(() => operations.Save(new Assignment { StudentId = second.Id, StopId = stop.Id,
                    TripId = trip.Id }), "Mükerrer açık atama reddedilmeli.");
                vehicle.Capacity = 1;
                Reject(() => operations.Save(vehicle), "Kapasite mevcut doluluğun altına düşürülememeli.");
                vehicle.Capacity = 2;

                var today = DateTime.Today;
                Require(operations.CreateDebts(today, today) == 2 && operations.CreateDebts(today, today) == 0,
                    "Aylık borç ve mükerrer dönem denetimi");
                var debt = operations.Debts().First();
                operations.Collect(debt.Id, user.Id, 12510, today, "Nakit");
                Require(operations.Debts().Single(x => x.Id == debt.Id).Remaining == debt.Amount - 125.10m, "Kısmi ödeme");
                Reject(() => operations.Collect(debt.Id, user.Id, (int)(debt.Amount * 100), today, "Nakit"), "Fazla tahsilat");
                operations.Collect(debt.Id, user.Id, (int)(debt.Amount * 100) - 12510, today, "Kart");
                Require(operations.Debts().Single(x => x.Id == debt.Id).Remaining == 0m, "Tam ödeme");
                operations.Save(new Expense { UserId = user.Id, VehicleId = vehicle.Id, Category = "Yakıt", Amount = 15025 });
                var summary = operations.Summary(today);
                Require(summary.Income == debt.Amount && summary.Expense == 150.25m, "Aylık finans özeti");

                var pdf = Path.Combine(outputDirectory, "test-makbuz.pdf");
                Reports.Receipt(operations.Payments().First(), pdf);
                Require(new FileInfo(pdf).Length > 1000, "DevExpress makbuz çıktısı");
                using (var grid = new TablePage())
                {
                    grid.Size = new Size(800, 500);
                    grid.CreateControl();
                    grid.SetRows(operations.Debts(), new[] { new Field("Student", "Öğrenci"),
                        new Field("Remaining", "Kalan") }, operations);
                    var excel = Path.Combine(outputDirectory, "test-borclar.xlsx");
                    grid.ExportExcel(excel);
                    Require(new FileInfo(excel).Length > 1000, "DevExpress Excel çıktısı");
                }
                string demoFile = Path.Combine(outputDirectory, Guid.NewGuid() + ".sqlite");
                var demoUser = DemoData.OpenDemo(demoFile);
                var demo = new Operations(demoFile);
                Require(demo.List<Student>().Count == 432 && demo.List<Guardian>().Count == 360, "Demo öğrenci ve veli sayısı");
                Require(demo.List<Vehicle>().All(x => x.Label.StartsWith("63 S ")), "Şanlıurfa servis plakaları");
                Require(demo.List<Guardian>().All(x => x.Phone.Contains("••")), "Maskeli telefonlar");
                Require(demo.Debts().Count == 2592 && demo.Debts().All(x => x.Remaining >= 0), "Demo borçları");
                Require(demo.Summary(today).Vehicles.All(x => x.Occupied <= x.Capacity), "Demo kapasitesi");
                Require(DemoData.OpenDemo(demoFile).Id == demoUser.Id, "Demo tekrar açılışı");
                using (var form = new MainForm(demo, demoUser, true))
                using (var image = new Bitmap(form.Width, form.Height))
                {
                    form.ShowInTaskbar = false;
                    form.Show();
                    Application.DoEvents();
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
                    image.Save(Path.Combine(outputDirectory, "genel-bakis.png"), ImageFormat.Png);
                    var debtsPage = form.DebtPage();
                    form.ShowPage("Aylık Borçlar", debtsPage);
                    Application.DoEvents();
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
                    image.Save(Path.Combine(outputDirectory, "borclar.png"), ImageFormat.Png);
                    debtsPage.ExportExcel(Path.Combine(outputDirectory, "Aylik-Borclar.xlsx"));
                }
                var testSettings = Path.Combine(outputDirectory, Guid.NewGuid() + ".env");
                File.WriteAllText(testSettings, "SERVIS_AI_ENDPOINT=\nSERVIS_AI_MODEL=");
                var assistant = new HttpServiceAssistant(operations, testSettings);
                Reject(() => assistant.AskAsync("Özetle", today, CancellationToken.None)
                    .GetAwaiter().GetResult(), "Yapay zekâ API ayarı yok");
                File.WriteAllText(testSettings, "SERVIS_AI_ENDPOINT=https://api.openai.com/v1/chat/completions\nSERVIS_AI_MODEL=test\nSERVIS_AI_KEY=");
                Reject(() => assistant.AskAsync("Özetle", today, CancellationToken.None)
                    .GetAwaiter().GetResult(), "Eksik API anahtarı");
                File.WriteAllText(log, "BAŞARILI — SQLite, giriş, örnek veriler, araç kapasitesi, açık atama, " +
                    "dönem borcu, kısmi/tam ödeme, fazla tahsilat, gider, finans özeti, DevExpress ana formu, Excel ve PDF makbuzu.");
                return 0;
            }
            catch (Exception error)
            {
                File.WriteAllText(log, error.ToString());
                return 1;
            }
        }

        private static void Require(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException(scenario);
        }

        private static void Reject(Action action, string scenario)
        {
            try { action(); }
            catch (ValidationException) { return; }
            throw new InvalidOperationException(scenario);
        }
    }
}
