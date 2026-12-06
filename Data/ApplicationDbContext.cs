using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RAQEEB.Entities;

namespace RAQEEB.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Hospital> Hospitals => Set<Hospital>();

        public DbSet<Patient> Patients => Set<Patient>();

        public DbSet<PatientAssignment> PatientAssignments
        => Set<PatientAssignment>();

        public DbSet<PatientMedicalHistoryEntry> PatientMedicalHistoryEntries
        => Set<PatientMedicalHistoryEntry>();

        public DbSet<DiagnosticFile> DiagnosticFiles => Set<DiagnosticFile>();

        public DbSet<LabResult> LabResults => Set<LabResult>();

        public DbSet<Imaging> ImagingRecords => Set<Imaging>();

        public DbSet<PatientJournalEntry> PatientJournalEntries
        => Set<PatientJournalEntry>();

        public DbSet<PatientAppointment> PatientAppointments
        => Set<PatientAppointment>();

        public DbSet<DailyCheckIn> DailyCheckIns => Set<DailyCheckIn>();

        public DbSet<CheckInSymptom> CheckInSymptoms => Set<CheckInSymptom>();

        public DbSet<CheckInAnswer> CheckInAnswers => Set<CheckInAnswer>();

        public DbSet<PatientAlert> PatientAlerts => Set<PatientAlert>();

        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        public DbSet<PatientChemotherapy> PatientChemotherapies => Set<PatientChemotherapy>();

        public DbSet<PatientTreatment> PatientTreatments => Set<PatientTreatment>();

        public DbSet<TreatmentProtocol> TreatmentProtocols => Set<TreatmentProtocol>();

        public DbSet<VitalReading> VitalReadings => Set<VitalReading>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Hospital>(entity =>
            {
                entity.HasKey(h => h.Id);

                entity.Property(h => h.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(h => h.Address)
                    .HasMaxLength(500);

                entity.Property(h => h.IsActive)
                    .HasDefaultValue(true);

                entity.Property(h => h.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.HasOne(u => u.Hospital)
                    .WithMany(h => h.Users)
                    .HasForeignKey(u => u.HospitalId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(u => u.IsActive)
                    .HasDefaultValue(true);

                entity.Property(u => u.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(u => u.FullName)
                    .HasMaxLength(200);
            });

            builder.Entity<Patient>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.HasIndex(p => p.UserId)
                    .IsUnique();

                entity.HasIndex(p => new
                {
                    p.HospitalId,
                    p.MedicalRecordNumber
                })
                .IsUnique()
                .HasFilter("[MedicalRecordNumber] IS NOT NULL"); //Within the same hospital,
                                                                 //two patient records cannot have
                                                                 //the same non-null medical record number.

                entity.Property(p => p.Gender)
                    .HasMaxLength(30);

                entity.Property(p => p.BloodGroup)
                    .HasMaxLength(10);

                entity.Property(p => p.MedicalRecordNumber)
                    .HasMaxLength(100);

                entity.Property(p => p.Diagnosis)
                    .HasMaxLength(200);

                entity.Property(p => p.Stage)
                    .HasMaxLength(100);

                entity.Property(p => p.Treatment)
                    .HasMaxLength(200);

                entity.Property(p => p.Protocol)
                    .HasMaxLength(200);

                entity.Property(p => p.RiskLevel)
                    .HasMaxLength(50);

                entity.Property(p => p.IsActive)
                    .HasDefaultValue(true);

                entity.Property(p => p.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(p => p.User)
                    .WithOne()
                    .HasForeignKey<Patient>(p => p.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(p => p.Hospital)
                    .WithMany()
                    .HasForeignKey(p => p.HospitalId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<PatientAssignment>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.HasOne(a => a.Patient)
                    .WithMany()
                    .HasForeignKey(a => a.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.Property(a => a.AssignedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(a => a.IsActive)
                    .HasDefaultValue(true);

                entity.HasIndex(a => new
                {
                    a.PatientId,
                    a.UserId
                })
                .IsUnique()
                .HasFilter("[IsActive] = 1");

                // Caregiver fields.
                entity.Property(a => a.Relationship)
                    .HasMaxLength(30);

                entity.Property(a => a.IsPrimaryCaregiver)
                    .HasDefaultValue(false);

                // At most ONE active primary caregiver per patient (guaranteed by the database).
                entity.HasIndex(a => a.PatientId)
                    .IsUnique()
                    .HasFilter("[IsActive] = 1 AND [IsPrimaryCaregiver] = 1")
                    .HasDatabaseName("IX_PatientAssignments_OnePrimaryCaregiver");
            });

            builder.Entity<PatientMedicalHistoryEntry>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Type)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.Property(e => e.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(e => e.Notes)
                    .HasMaxLength(1000);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Patient)
                    .WithMany()
                    .HasForeignKey(e => e.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => new { e.PatientId, e.Type });
            });
            

            builder.Entity<DiagnosticFile>(entity =>
            {
                entity.HasKey(f => f.Id);

                entity.Property(f => f.FileName)
                    .IsRequired()
                    .HasMaxLength(255);

                entity.Property(f => f.ContentType)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(f => f.StoredFileName)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(f => f.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(f => f.Patient)
                    .WithMany()
                    .HasForeignKey(f => f.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(f => f.PatientId);
            });

            builder.Entity<LabResult>(entity =>
            {
                entity.HasKey(l => l.Id);

                entity.Property(l => l.TestName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(l => l.ResultValue)
                    .HasMaxLength(50);

                entity.Property(l => l.Unit)
                    .HasMaxLength(50);

                entity.Property(l => l.Flag)
                    .HasMaxLength(20);

                entity.Property(l => l.IsActive)
                    .HasDefaultValue(true);

                entity.Property(l => l.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(l => l.Patient)
                    .WithMany()
                    .HasForeignKey(l => l.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(l => l.DiagnosticFile)
                    .WithMany()
                    .HasForeignKey(l => l.DiagnosticFileId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(l => new { l.PatientId, l.RecordedAt });
            });

            builder.Entity<Imaging>(entity =>
            {
                entity.ToTable("ImagingRecords");

                entity.HasKey(i => i.Id);

                entity.Property(i => i.StudyName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(i => i.Finding)
                    .HasMaxLength(2000);

                entity.Property(i => i.IsActive)
                    .HasDefaultValue(true);

                entity.Property(i => i.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(i => i.Patient)
                    .WithMany()
                    .HasForeignKey(i => i.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(i => i.DiagnosticFile)
                    .WithMany()
                    .HasForeignKey(i => i.DiagnosticFileId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(i => new { i.PatientId, i.StudyDate });
            });

            builder.Entity<PatientJournalEntry>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.EntryType)
                    .HasConversion<string>()
                    .HasMaxLength(30);

                entity.Property(e => e.Content)
                    .IsRequired()
                    .HasMaxLength(2000);

                entity.Property(e => e.IsActive)
                    .HasDefaultValue(true);

                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(e => e.Patient)
                    .WithMany()
                    .HasForeignKey(e => e.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Author)
                    .WithMany()
                    .HasForeignKey(e => e.AuthorUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(e => new { e.PatientId, e.CreatedAt });
            });

            builder.Entity<PatientAppointment>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.Title)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(a => a.Location)
                    .HasMaxLength(300);

                entity.Property(a => a.IsActive)
                    .HasDefaultValue(true);

                entity.Property(a => a.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(a => a.Patient)
                    .WithMany()
                    .HasForeignKey(a => a.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Provider)
                    .WithMany()
                    .HasForeignKey(a => a.ProviderUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.CreatedBy)
                    .WithMany()
                    .HasForeignKey(a => a.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new
                {
                    a.PatientId,
                    a.AppointmentDate,
                    a.AppointmentTime
                });
            });

            // ---------- Daily check-ins (patient mobile app) ----------

            builder.Entity<DailyCheckIn>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.Property(c => c.CheckInDate)
                    .HasColumnType("date");

                entity.Property(c => c.SubmittedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(c => c.RiskLevel)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(c => c.SubmittedByRole)
                    .HasMaxLength(20);

                entity.Property(c => c.SubmittedByRelationship)
                    .HasMaxLength(30);

                entity.Property(c => c.LibraryVersion)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.HasOne(c => c.Patient)
                    .WithMany()
                    .HasForeignKey(c => c.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.SubmittedBy)
                    .WithMany()
                    .HasForeignKey(c => c.SubmittedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Symptoms belong to their check-in (saved and read together).
                entity.HasMany(c => c.Symptoms)
                    .WithOne(s => s.CheckIn)
                    .HasForeignKey(s => s.CheckInId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(c => new { c.PatientId, c.CheckInDate });

                entity.Property(c => c.Type).HasConversion<string>().HasMaxLength(20);

                entity.Property(c => c.FeelsFine).HasDefaultValue(false);
            });

            builder.Entity<CheckInSymptom>(entity =>
            {
                entity.HasKey(s => s.Id);

                entity.Property(s => s.SymptomCode)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(s => s.SymptomNameEn)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(s => s.SymptomNameAr)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(s => s.RiskLevel)
                    .IsRequired()
                    .HasMaxLength(20);

                // Answers belong to their symptom.
                entity.HasMany(s => s.Answers)
                    .WithOne(a => a.CheckInSymptom)
                    .HasForeignKey(a => a.CheckInSymptomId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(s => s.SymptomCode);
            });

            builder.Entity<CheckInAnswer>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.QuestionId)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(a => a.QuestionTextEn)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(a => a.QuestionTextAr)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(a => a.Value)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.AnswerLabelEn)
                    .IsRequired()
                    .HasMaxLength(300);

                entity.Property(a => a.AnswerLabelAr)
                    .IsRequired()
                    .HasMaxLength(300);
            });

            // ---------- Audit log (written by AuditActionFilter, read by the Admin) ----------

            builder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(a => a.UserId).HasMaxLength(450);
                entity.Property(a => a.UserName).HasMaxLength(256);
                entity.Property(a => a.FullName).HasMaxLength(200);
                entity.Property(a => a.Role).HasMaxLength(50);

                entity.Property(a => a.Action)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(a => a.Description)
                    .IsRequired()
                    .HasMaxLength(300);

                entity.Property(a => a.EntityType).HasMaxLength(100);
                entity.Property(a => a.EntityId).HasMaxLength(100);
                entity.Property(a => a.Details).HasMaxLength(500);

                entity.Property(a => a.HttpMethod)
                    .IsRequired()
                    .HasMaxLength(10);

                entity.Property(a => a.Path)
                    .IsRequired()
                    .HasMaxLength(300);

                entity.Property(a => a.IpAddress).HasMaxLength(64);
                entity.Property(a => a.UserAgent).HasMaxLength(300);

                // No foreign keys on purpose: the log must keep every entry even if a user,
                // patient or record changes, and must never block deleting / changing them.
                entity.HasIndex(a => new { a.HospitalId, a.CreatedAt });
                entity.HasIndex(a => a.UserId);
                entity.HasIndex(a => a.PatientId);
                entity.HasIndex(a => a.Action);
            });

            builder.Entity<PatientAlert>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.Severity)
                    .HasConversion<string>()
                    .HasMaxLength(20);

                entity.Property(a => a.Reason)
                    .IsRequired()
                    .HasMaxLength(1000);

                entity.Property(a => a.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(a => a.Patient)
                    .WithMany()
                    .HasForeignKey(a => a.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.CheckIn)
                    .WithMany()
                    .HasForeignKey(a => a.CheckInId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.AcknowledgedBy)
                    .WithMany()
                    .HasForeignKey(a => a.AcknowledgedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Dashboard: open alerts per patient, newest first.
                entity.HasIndex(a => new { a.PatientId, a.AcknowledgedAt, a.CreatedAt });
            });

            builder.Entity<PatientChemotherapy>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.Property(c => c.ProtocolName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(c => c.StartDate)
                    .HasColumnType("date");

                entity.Property(c => c.DoseAdjustment)
                    .HasMaxLength(500);

                entity.Property(c => c.TreatmentStatus)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(c => c.Notes)
                    .HasMaxLength(2000);

                entity.Property(c => c.IsActive)
                    .HasDefaultValue(true);

                entity.Property(c => c.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(c => c.Patient)
                    .WithMany()
                    .HasForeignKey(c => c.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => new { c.PatientId, c.StartDate });

                entity.Property(c => c.CurrentCycleStartDate).HasColumnType("date");

                entity.Property(c => c.UpdatedByUserId).HasMaxLength(450);

                entity.HasOne(c => c.Protocol)
                    .WithMany()
                    .HasForeignKey(c => c.ProtocolId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<PatientTreatment>(entity =>
            {
                entity.HasKey(t => t.Id);

                entity.Property(t => t.MedicationName)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(t => t.Dose)
                    .HasMaxLength(100);

                entity.Property(t => t.Frequency)
                    .HasMaxLength(100);

                entity.Property(t => t.Route)
                    .HasMaxLength(100);

                entity.Property(t => t.StartDate)
                    .HasColumnType("date");

                entity.Property(t => t.EndDate)
                    .HasColumnType("date");

                entity.Property(t => t.Instructions)
                    .HasMaxLength(1000);

                entity.Property(t => t.Status)
                    .IsRequired()
                    .HasMaxLength(30);

                entity.Property(t => t.IsActive)
                    .HasDefaultValue(true);

                entity.Property(t => t.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(t => t.Patient)
                    .WithMany()
                    .HasForeignKey(t => t.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(t => new { t.PatientId, t.Status, t.StartDate });

                entity.Property(t => t.UpdatedByUserId).HasMaxLength(450);
            });

            builder.Entity<TreatmentProtocol>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.Property(p => p.Code).IsRequired().HasMaxLength(50);
                entity.HasIndex(p => p.Code).IsUnique();

                entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Regimen).HasMaxLength(500);
                entity.Property(p => p.IsActive).HasDefaultValue(true);
                entity.Property(p => p.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            builder.Entity<VitalReading>(entity =>
            {
                entity.HasKey(v => v.Id);

                entity.Property(v => v.Type).HasConversion<string>().HasMaxLength(30);
                entity.Property(v => v.Value).HasPrecision(7, 2);
                entity.Property(v => v.Unit).IsRequired().HasMaxLength(20);
                entity.Property(v => v.Source).IsRequired().HasMaxLength(20);
                entity.Property(v => v.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(v => v.Patient)
                    .WithMany()
                    .HasForeignKey(v => v.PatientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(v => v.CheckIn)
                    .WithMany()
                    .HasForeignKey(v => v.CheckInId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(v => new { v.PatientId, v.Type, v.MeasuredAt });
            });
        }
    }
}