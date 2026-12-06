namespace RAQEEB.Services.Home
{
    // Section "CheckIns" in appsettings.json. Everything is optional:
    // missing values use the defaults below.
    //
    //   "CheckIns": {
    //     "MissedAfterHours": 4,
    //     "RiskValidHours": 24,
    //     "VitalsValidHours": 24,
    //     "Slots": [
    //       { "Type": "Morning", "DueTime": "08:00" },
    //       { "Type": "Evening", "DueTime": "20:30" }
    //     ]
    //   }
    public class CheckInScheduleOptions
    {
        public const string SectionName = "CheckIns";

        // Same time for every patient (Cairo time). Empty = the default two slots (08:00, 20:30).
        public List<CheckInSlotOptions> Slots { get; set; } = new();

        // A slot becomes "Missed" this many hours after its due time.
        public int MissedAfterHours { get; set; } = 4;

        // How long the latest check-in counts as the patient's "current risk".
        public int RiskValidHours { get; set; } = 24;

        // How long the latest vital values are shown on Home.
        public int VitalsValidHours { get; set; } = 24;
    }

    public class CheckInSlotOptions
    {
        // "Morning" or "Evening"
        public string Type { get; set; } = string.Empty;

        // "HH:mm" in Cairo time
        public string DueTime { get; set; } = string.Empty;
    }
}
