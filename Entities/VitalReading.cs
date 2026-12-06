namespace RAQEEB.Entities
{
    // Saved as text in the database.
    public enum VitalType
    {
        HeartRate,
        SpO2,
        Temperature
    }

    // One vital sign value. For now they are typed by the patient in
    // Step 1 of the check-in (Source = "Manual"); a wearable can use the same table later.
    public class VitalReading
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;

        // The check-in these values were sent with (null for other sources)
        public Guid? CheckInId { get; set; }

        public DailyCheckIn? CheckIn { get; set; }

        public VitalType Type { get; set; }

        public decimal Value { get; set; }

        // "bpm", "%", "°C"
        public string Unit { get; set; } = string.Empty;

        // UTC
        public DateTime MeasuredAt { get; set; } = DateTime.UtcNow;

        // "Manual" / "Wearable"
        public string Source { get; set; } = "Manual";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
