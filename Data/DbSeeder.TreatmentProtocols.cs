using Microsoft.EntityFrameworkCore;
using RAQEEB.Entities;

namespace RAQEEB.Data
{
    // Protocol catalog + link of the demo chemotherapy records to it.
    // !! The cycle length and nadir days below are PLACEHOLDERS (nadir 7-10 comes from the
    // !! design). They must be approved by the oncologists; change them in the database
    // !! (the seeder never overwrites an existing protocol).
    public static partial class DbSeeder
    {
        public static async Task SeedTreatmentProtocolsAsync(ApplicationDbContext context)
        {
            var protocols = new List<TreatmentProtocol>
            {
                new()
                {
                    Id = G("a3c10001"),
                    Code = "AC",
                    Name = "AC Chemotherapy",
                    Regimen = "Doxorubicin + Cyclophosphamide",
                    CycleLengthDays = 21,
                    DefaultTotalCycles = 4,
                    NadirStartDay = 7,
                    NadirEndDay = 10
                },
                new()
                {
                    Id = G("a3c10002"),
                    Code = "AC-T",
                    Name = "AC-T",
                    Regimen = "Doxorubicin + Cyclophosphamide, then Paclitaxel",
                    CycleLengthDays = 21,
                    DefaultTotalCycles = 8,
                    NadirStartDay = 7,
                    NadirEndDay = 10
                },
                new()
                {
                    Id = G("a3c10003"),
                    Code = "WEEKLY-PACLITAXEL",
                    Name = "Weekly Paclitaxel",
                    Regimen = "Paclitaxel",
                    CycleLengthDays = 7,
                    DefaultTotalCycles = 6
                }
            };

            foreach (var protocol in protocols)
            {
                if (!await context.TreatmentProtocols.AnyAsync(p => p.Code == protocol.Code))
                {
                    context.TreatmentProtocols.Add(protocol);
                }
            }

            await context.SaveChangesAsync();

            // The two demo chemotherapy records were created before the catalog existed.
            // Only a missing link is filled in; nothing else is touched.
            var links = new Dictionary<Guid, string>
            {
                [G("d1a70001")] = "AC-T",
                [G("d1a70002")] = "WEEKLY-PACLITAXEL"
            };

            foreach (var (chemotherapyId, code) in links)
            {
                var record = await context.PatientChemotherapies
                    .FirstOrDefaultAsync(c => c.Id == chemotherapyId);

                if (record == null || record.ProtocolId != null)
                {
                    continue;
                }

                record.ProtocolId = await context.TreatmentProtocols
                    .Where(p => p.Code == code)
                    .Select(p => (Guid?)p.Id)
                    .FirstOrDefaultAsync();
            }

            await context.SaveChangesAsync();
        }
    }
}
