using RAQEEB.DTOs.Symptoms;

namespace RAQEEB.Services.Symptoms
{
    // The daily check-in symptom library (loaded once from Data/SymptomLibrary/raqeeb_symptoms.json).
    public interface ISymptomLibrary
    {
        // Patient-facing questions for the mobile app - no grading data.
        SymptomLibraryResponseDto GetPatientView();

        // Full definition (with gradeHint / urgent) for grading answers on the server (Part 2).
        // Returns null when the code does not exist. Not case-sensitive.
        SymptomDefinition? FindSymptom(string code);
    }
}
