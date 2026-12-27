using System;
using System.ComponentModel.DataAnnotations;

namespace Servis.Entities
{
    public abstract class Record
    {
        public int Id { get; set; }
        public abstract string Label { get; }
    }

    public sealed class Guardian : Record
    {
        [Required, StringLength(100)] public string Name { get; set; }
        [Required, StringLength(30)] public string Phone { get; set; }
        public override string Label => Name + " • " + Phone;
    }

    public sealed class School : Record
    {
        [Required, StringLength(120)] public string Name { get; set; }
        [StringLength(250)] public string Address { get; set; }
        public override string Label => Name;
    }

    public sealed class Student : Record
    {
        [Required, StringLength(30)] public string Number { get; set; }
        [Required, StringLength(100)] public string Name { get; set; }
        [Required, StringLength(20)] public string Grade { get; set; }
        public int GuardianId { get; set; }
        public Guardian Guardian { get; set; }
        public int SchoolId { get; set; }
        public School School { get; set; }
        [Range(1, 100000000)] public int MonthlyFee { get; set; }
        public bool Active { get; set; } = true;
        public override string Label => Name + " (" + Number + ")";
    }

    public sealed class Vehicle : Record
    {
        [Required, StringLength(15)] public string Plate { get; set; }
        [Range(1, 100)] public int Capacity { get; set; }
        public override string Label => Plate != null && Plate.Length == 7 && Plate.StartsWith("63S")
            ? "63 S " + Plate.Substring(3) : Plate;
    }

    public sealed class Driver : Record
    {
        [Required, StringLength(100)] public string Name { get; set; }
        [Required, StringLength(30)] public string Phone { get; set; }
        public override string Label => Name;
    }

    public sealed class Route : Record
    {
        [Required, StringLength(100)] public string Name { get; set; }
        public override string Label => Name;
    }

    public sealed class Stop : Record
    {
        [Required, StringLength(100)] public string Name { get; set; }
        public int RouteId { get; set; }
        public Route Route { get; set; }
        [Range(1, 1000)] public int Sequence { get; set; } = 1;
        public override string Label => Name;
    }

    public sealed class Trip : Record
    {
        [Required, StringLength(100)] public string Name { get; set; }
        public int VehicleId { get; set; }
        public Vehicle Vehicle { get; set; }
        public int DriverId { get; set; }
        public Driver Driver { get; set; }
        public int RouteId { get; set; }
        public Route Route { get; set; }
        public override string Label => Name;
    }

    public sealed class Assignment : Record
    {
        public int StudentId { get; set; }
        public Student Student { get; set; }
        public int TripId { get; set; }
        public Trip Trip { get; set; }
        public int StopId { get; set; }
        public Stop Stop { get; set; }
        public DateTime Started { get; set; } = DateTime.Today;
        public DateTime? Ended { get; set; }
        public override string Label => "Atama #" + Id;
    }

    public sealed class Debt : Record
    {
        public int StudentId { get; private set; }
        public Student Student { get; private set; }
        public DateTime Period { get; private set; }
        public DateTime Due { get; private set; }
        public int Amount { get; private set; }
        public override string Label => Period.ToString("MM/yyyy");

        private Debt() { }

        public Debt(int studentId, DateTime period, DateTime due, int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            StudentId = studentId;
            Period = new DateTime(period.Year, period.Month, 1);
            Due = due.Date;
            Amount = amount;
        }
    }

    public sealed class Payment : Record
    {
        public int DebtId { get; set; }
        public Debt Debt { get; set; }
        public int UserId { get; set; }
        public User User { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        [Range(1, 100000000)] public int Amount { get; set; }
        [Required, StringLength(40)] public string Method { get; set; }
        public override string Label => "Makbuz #" + Id;
    }

    public sealed class Expense : Record
    {
        public int? VehicleId { get; set; }
        public Vehicle Vehicle { get; set; }
        public int UserId { get; set; }
        public User User { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        [Range(1, 100000000)] public int Amount { get; set; }
        [Required, StringLength(80)] public string Category { get; set; }
        [StringLength(200)] public string Description { get; set; }
        public override string Label => Category;
    }

    public sealed class User : Record
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public override string Label => Username;
    }
}
