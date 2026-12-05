namespace RAQEEB.Entities
{
    public class PatientAssignment
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        // The patient receiving care
        public Guid PatientId { get; set; }

        public Patient Patient { get; set; } = null!;



        // This stores the ID of the healthcare professional assigned to the patient.
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;



        // Assignment information
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;



        // ---------- Caregiver only (null / false for Doctor and Nurse) ----------

        // How the caregiver is related to the patient: Spouse, Son, Daughter, Mother, Father,
        // Sibling, Relative, Friend, Other (see Common/CaregiverRelationships).
        public string? Relationship { get; set; }

        // The main caregiver of the patient (shown first; at most ONE active per patient).
        // A patient can have several caregivers, and a caregiver can have several patients.
        public bool IsPrimaryCaregiver { get; set; }
    }
}