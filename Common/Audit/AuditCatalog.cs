namespace RAQEEB.Common.Audit
{
    // The list of recorded actions: "Controller.Action" -> stable code, entity type and a readable sentence.
    //
    // Any write endpoint (POST / PUT / PATCH / DELETE) that is NOT in this list is still recorded,
    // with a generic code like "PatientNotes.AddNote" - so new endpoints added by the team are never missed.
    // Add a line here to give them a nicer name.
    public static class AuditCatalog
    {
        public sealed record Entry(string Action, string? EntityType, string Description, bool IsRead = false);

        private static readonly Dictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase)
        {
            // ---------- Account
            ["Auth.Login"] = new("Login", "User", "Signed in"),
            ["Auth.ChangePassword"] = new("PasswordChanged", "User", "Changed own password"),
            ["Auth.Register"] = new("UserRegistered", "User", "Registered a new user account"),
            ["Users.UpdateUser"] = new("UserUpdated", "User", "Updated a user account"),
            ["Users.DeactivateUser"] = new("UserDeactivated", "User", "Deactivated a user account"),
            ["Users.ActivateUser"] = new("UserActivated", "User", "Activated a user account"),

            // ---------- Patients
            ["Patients.CreatePatient"] = new("PatientCreated", "Patient", "Created a patient profile"),
            ["Patients.UpdatePatient"] = new("PatientUpdated", "Patient", "Updated a patient profile"),
            ["Patients.DeletePatient"] = new("PatientDeactivated", "Patient", "Deactivated a patient profile"),
            ["Patients.ReactivatePatient"] = new("PatientReactivated", "Patient", "Reactivated a patient profile"),

            // ---------- Assignments
            ["PatientAssignments.CreateAssignment"] = new("AssignmentCreated", "Assignment", "Assigned a staff member / caregiver to a patient"),
            ["PatientAssignments.UnassignUser"] = new("AssignmentRemoved", "Assignment", "Removed an assignment"),
            ["PatientAssignments.ReactivateAssignment"] = new("AssignmentReactivated", "Assignment", "Reactivated an assignment"),

            // ---------- Clinical data
            ["PatientMedicalHistory.AddMedicalHistoryEntry"] = new("MedicalHistoryAdded", "MedicalHistory", "Added a medical history entry"),
            ["PatientMedicalHistory.UpdateMedicalHistoryEntry"] = new("MedicalHistoryUpdated", "MedicalHistory", "Updated a medical history entry"),
            ["PatientMedicalHistory.DeleteMedicalHistoryEntry"] = new("MedicalHistoryDeleted", "MedicalHistory", "Deleted a medical history entry"),
            ["PatientDiagnostics.CreateLabResult"] = new("LabResultAdded", "LabResult", "Added a lab result"),
            ["PatientDiagnostics.CreateImaging"] = new("ImagingAdded", "Imaging", "Added an imaging record"),
            ["PatientDiagnostics.GetFile"] = new("DiagnosticFileOpened", "DiagnosticFile", "Opened a diagnostic PDF report", IsRead: true),
            ["PatientChemotherapy.AddChemotherapy"] = new("ChemotherapyAdded", "Chemotherapy", "Added a chemotherapy record"),
            ["PatientChemotherapy.UpdateChemotherapy"] = new("ChemotherapyUpdated", "Chemotherapy", "Updated a chemotherapy record"),
            ["PatientTreatments.AddTreatment"] = new("TreatmentAdded", "Treatment", "Added a treatment record"),
            ["PatientTreatments.UpdateTreatment"] = new("TreatmentUpdated", "Treatment", "Updated a treatment record"),
            ["PatientCare.AddJournalEntry"] = new("JournalEntryAdded", "JournalEntry", "Added a journal entry"),
            ["PatientCare.AddAppointment"] = new("AppointmentAdded", "Appointment", "Added an appointment"),
            ["PatientCare.UpdateAppointment"] = new("AppointmentUpdated", "Appointment", "Updated an appointment"),
            ["PatientCare.DeleteAppointment"] = new("AppointmentDeleted", "Appointment", "Deleted an appointment"),

            // ---------- Caregivers (assigned with PatientAssignments above)
            ["PatientAssignments.UpdateCaregiverDetails"] = new("CaregiverDetailsUpdated", "Assignment", "Updated a caregiver's relationship / primary flag"),

            // ---------- Monitoring
            ["PatientCheckIns.SubmitCheckIn"] = new("CheckInSubmitted", "CheckIn", "Sent a daily check-in"),
            ["Alerts.AcknowledgeAlert"] = new("AlertAcknowledged", "Alert", "Acknowledged an alert"),

            // ---------- Audit log itself
            ["AuditLogs.ExportCsv"] = new("AuditLogExported", "AuditLog", "Exported the audit log (CSV)", IsRead: true),

            // ---------- Reads (recorded only when "AuditLog:IncludeReads" is true)
            ["Patients.GetPatientById"] = new("PatientViewed", "Patient", "Viewed a patient profile", IsRead: true),
            ["PatientOverview.GetOverview"] = new("PatientViewed", "Patient", "Viewed a patient overview", IsRead: true),
        };

        // Reads that are always recorded (sensitive), even when IncludeReads is false.
        private static readonly HashSet<string> AlwaysRecordedReads = new(StringComparer.OrdinalIgnoreCase)
        {
            "PatientDiagnostics.GetFile",
            "AuditLogs.ExportCsv"
        };

        public static Entry? Find(string key) =>
            Entries.TryGetValue(key, out var entry) ? entry : null;

        public static bool IsAlwaysRecordedRead(string key) =>
            AlwaysRecordedReads.Contains(key);

        // Every known action code (for the dashboard's filter dropdown).
        public static IEnumerable<string> KnownActions =>
            Entries.Values.Select(e => e.Action).Distinct().OrderBy(a => a);
    }
}
