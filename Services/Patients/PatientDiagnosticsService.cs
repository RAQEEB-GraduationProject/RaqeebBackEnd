using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RAQEEB.Data;
using RAQEEB.DTOs.Common;
using RAQEEB.DTOs.Diagnostics;
using RAQEEB.Entities;
using RAQEEB.Services.Diagnostics;

namespace RAQEEB.Services.Patients
{
    public class PatientDiagnosticsService : IPatientDiagnosticsService
    {
        private const long DefaultMaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB default
        private static readonly byte[] PdfMagicBytes = "%PDF-"u8.ToArray();

        private readonly ApplicationDbContext _context;
        private readonly IPatientAccessService _patientAccess;
        private readonly IDiagnosticFileStorage _fileStorage;
        private readonly long _maxFileSizeBytes;

        public PatientDiagnosticsService(
            ApplicationDbContext context,
            IPatientAccessService patientAccess,
            IDiagnosticFileStorage fileStorage,
            IConfiguration configuration)
        {
            _context = context;
            _patientAccess = patientAccess;
            _fileStorage = fileStorage;

            if (long.TryParse(configuration["DiagnosticsStorage:MaxFileSizeInBytes"], out var configuredMax) && configuredMax > 0)
            {
                _maxFileSizeBytes = configuredMax;
            }
            else
            {
                _maxFileSizeBytes = DefaultMaxFileSizeBytes;
            }
        }

        public async Task<List<LabResultResponseDto>?> GetLabResultsAsync(
            Guid patientId)
        {
            // 1. Make sure the patient exists and the current user can access it.
            if (!await CanAccessPatientAsync(patientId))
            {
                return null;
            }

            // 2. Active results, newest first.
            return await _context.LabResults
                .AsNoTracking()
                .Where(l => l.PatientId == patientId && l.IsActive)
                .OrderByDescending(l => l.RecordedAt)
                .ThenBy(l => l.TestName)
                .Select(l => new LabResultResponseDto
                {
                    LabResultId = l.Id,
                    PatientId = l.PatientId,
                    TestName = l.TestName,
                    ResultValue = l.ResultValue,
                    Unit = l.Unit,
                    Flag = l.Flag,
                    RecordedAt = l.RecordedAt,
                    DiagnosticFileId = l.DiagnosticFileId,
                    FileName = l.DiagnosticFile != null ? l.DiagnosticFile.FileName : null,
                    ContentType = l.DiagnosticFile != null ? l.DiagnosticFile.ContentType : null,
                    FileUrl = l.DiagnosticFileId != null
                        ? BuildFileUrl(l.PatientId, l.DiagnosticFileId.Value)
                        : null
                })
                .ToListAsync();
        }

        public async Task<List<ImagingResponseDto>?> GetImagingAsync(
            Guid patientId)
        {
            // 1. Make sure the patient exists and the current user can access it.
            if (!await CanAccessPatientAsync(patientId))
            {
                return null;
            }

            // 2. Active studies, newest first.
            return await _context.ImagingRecords
                .AsNoTracking()
                .Where(i => i.PatientId == patientId && i.IsActive)
                .OrderByDescending(i => i.StudyDate)
                .ThenBy(i => i.StudyName)
                .Select(i => new ImagingResponseDto
                {
                    ImagingId = i.Id,
                    PatientId = i.PatientId,
                    StudyName = i.StudyName,
                    StudyDate = i.StudyDate,
                    Finding = i.Finding,
                    DiagnosticFileId = i.DiagnosticFileId,
                    FileName = i.DiagnosticFile != null ? i.DiagnosticFile.FileName : null,
                    ContentType = i.DiagnosticFile != null ? i.DiagnosticFile.ContentType : null,
                    FileUrl = i.DiagnosticFileId != null
                        ? BuildFileUrl(i.PatientId, i.DiagnosticFileId.Value)
                        : null
                })
                .ToListAsync();
        }

        public async Task<(DiagnosticFileStatus Status, DiagnosticFileResult? File)>
            GetFileAsync(Guid patientId, Guid fileId)
        {
            // 1. Same access rule as the lab / imaging lists.
            if (!await CanAccessPatientAsync(patientId))
            {
                return (DiagnosticFileStatus.PatientNotFound, null);
            }

            // 2. The file must belong to this patient AND be attached to
            //    one of this patient's active lab results or imaging records.
            var file = await _context.DiagnosticFiles
                .AsNoTracking()
                .Where(f => f.Id == fileId && f.PatientId == patientId)
                .Where(f =>
                    _context.LabResults.Any(l =>
                        l.DiagnosticFileId == f.Id &&
                        l.PatientId == patientId &&
                        l.IsActive) ||
                    _context.ImagingRecords.Any(i =>
                        i.DiagnosticFileId == f.Id &&
                        i.PatientId == patientId &&
                        i.IsActive))
                .Select(f => new
                {
                    f.FileName,
                    f.ContentType,
                    f.StoredFileName
                })
                .FirstOrDefaultAsync();

            if (file == null)
            {
                return (DiagnosticFileStatus.FileNotFound, null);
            }

            // 3. Resolve the physical file inside the private storage root.
            var fullPath = _fileStorage.GetFullPath(file.StoredFileName);

            if (fullPath == null || !File.Exists(fullPath))
            {
                return (DiagnosticFileStatus.FileNotFound, null);
            }

            return (
                DiagnosticFileStatus.Found,
                new DiagnosticFileResult
                {
                    FullPath = fullPath,
                    FileName = file.FileName,
                    ContentType = file.ContentType
                });
        }

        public async Task<(CreateDiagnosticStatus Status, LabResultResponseDto? Result, List<ApiError>? Errors)>
            CreateLabResultAsync(Guid patientId, CreateLabResultDto dto)
        {
            // 1. Verify patient exists and caller has access
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (CreateDiagnosticStatus.PatientNotFound, null, null);
            }

            if (!patient.IsActive)
            {
                return (CreateDiagnosticStatus.PatientInactive, null, null);
            }

            // 2. Validate input fields
            var errors = new List<ApiError>();

            if (string.IsNullOrWhiteSpace(dto.TestName))
            {
                errors.Add(new ApiError { Field = "TestName", Message = "TestName is required." });
            }
            else if (dto.TestName.Trim().Length > 200)
            {
                errors.Add(new ApiError { Field = "TestName", Message = "TestName must not exceed 200 characters." });
            }

            if (dto.RecordedAt == null || dto.RecordedAt == default(DateTime))
            {
                errors.Add(new ApiError { Field = "RecordedAt", Message = "RecordedAt is required." });
            }

            if (!string.IsNullOrWhiteSpace(dto.ResultValue) && dto.ResultValue.Trim().Length > 50)
            {
                errors.Add(new ApiError { Field = "ResultValue", Message = "ResultValue must not exceed 50 characters." });
            }

            if (!string.IsNullOrWhiteSpace(dto.Unit) && dto.Unit.Trim().Length > 50)
            {
                errors.Add(new ApiError { Field = "Unit", Message = "Unit must not exceed 50 characters." });
            }

            if (!string.IsNullOrWhiteSpace(dto.Flag) && dto.Flag.Trim().Length > 20)
            {
                errors.Add(new ApiError { Field = "Flag", Message = "Flag must not exceed 20 characters." });
            }

            // 3. Validate PDF file
            var fileValidation = await ValidatePdfFileAsync(dto.File);
            if (fileValidation.Error != null)
            {
                errors.Add(fileValidation.Error);
            }

            if (errors.Count > 0)
            {
                return (CreateDiagnosticStatus.ValidationError, null, errors);
            }

            var fileBytes = fileValidation.Content!;
            var fileId = Guid.NewGuid();
            var originalFileName = Path.GetFileName(dto.File!.FileName);
            if (string.IsNullOrWhiteSpace(originalFileName) || !originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                originalFileName = $"{Slug(dto.TestName)}_{DateTime.UtcNow:yyyy-MM-dd}.pdf";
            }

            var storedFileName = $"{patientId}/{fileId}.pdf";

            var diagnosticFile = new DiagnosticFile
            {
                Id = fileId,
                PatientId = patientId,
                FileName = originalFileName,
                ContentType = "application/pdf",
                StoredFileName = storedFileName,
                FileSizeBytes = fileBytes.Length,
                CreatedAt = DateTime.UtcNow
            };

            var labResult = new LabResult
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                TestName = dto.TestName.Trim(),
                ResultValue = Clean(dto.ResultValue),
                Unit = Clean(dto.Unit),
                Flag = Clean(dto.Flag),
                RecordedAt = dto.RecordedAt!.Value,
                DiagnosticFileId = diagnosticFile.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.DiagnosticFiles.Add(diagnosticFile);
                _context.LabResults.Add(labResult);
                await _context.SaveChangesAsync();

                // Save physical file
                await _fileStorage.SaveAsync(storedFileName, fileBytes);

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                TryDeletePhysicalFile(storedFileName);
                throw;
            }

            var responseDto = new LabResultResponseDto
            {
                LabResultId = labResult.Id,
                PatientId = labResult.PatientId,
                TestName = labResult.TestName,
                ResultValue = labResult.ResultValue,
                Unit = labResult.Unit,
                Flag = labResult.Flag,
                RecordedAt = labResult.RecordedAt,
                DiagnosticFileId = diagnosticFile.Id,
                FileName = diagnosticFile.FileName,
                ContentType = diagnosticFile.ContentType,
                FileUrl = BuildFileUrl(patientId, diagnosticFile.Id)
            };

            return (CreateDiagnosticStatus.Created, responseDto, null);
        }

        public async Task<(CreateDiagnosticStatus Status, ImagingResponseDto? Result, List<ApiError>? Errors)>
            CreateImagingAsync(Guid patientId, CreateImagingDto dto)
        {
            // 1. Verify patient exists and caller has access
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (CreateDiagnosticStatus.PatientNotFound, null, null);
            }

            if (!patient.IsActive)
            {
                return (CreateDiagnosticStatus.PatientInactive, null, null);
            }

            // 2. Validate input fields
            var errors = new List<ApiError>();

            if (string.IsNullOrWhiteSpace(dto.StudyName))
            {
                errors.Add(new ApiError { Field = "StudyName", Message = "StudyName is required." });
            }
            else if (dto.StudyName.Trim().Length > 200)
            {
                errors.Add(new ApiError { Field = "StudyName", Message = "StudyName must not exceed 200 characters." });
            }

            if (dto.StudyDate == null || dto.StudyDate == default(DateTime))
            {
                errors.Add(new ApiError { Field = "StudyDate", Message = "StudyDate is required." });
            }

            if (!string.IsNullOrWhiteSpace(dto.Finding) && dto.Finding.Trim().Length > 2000)
            {
                errors.Add(new ApiError { Field = "Finding", Message = "Finding must not exceed 2000 characters." });
            }

            // 3. Validate PDF file
            var fileValidation = await ValidatePdfFileAsync(dto.File);
            if (fileValidation.Error != null)
            {
                errors.Add(fileValidation.Error);
            }

            if (errors.Count > 0)
            {
                return (CreateDiagnosticStatus.ValidationError, null, errors);
            }

            var fileBytes = fileValidation.Content!;
            var fileId = Guid.NewGuid();
            var originalFileName = Path.GetFileName(dto.File!.FileName);
            if (string.IsNullOrWhiteSpace(originalFileName) || !originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                originalFileName = $"{Slug(dto.StudyName)}_{DateTime.UtcNow:yyyy-MM-dd}.pdf";
            }

            var storedFileName = $"{patientId}/{fileId}.pdf";

            var diagnosticFile = new DiagnosticFile
            {
                Id = fileId,
                PatientId = patientId,
                FileName = originalFileName,
                ContentType = "application/pdf",
                StoredFileName = storedFileName,
                FileSizeBytes = fileBytes.Length,
                CreatedAt = DateTime.UtcNow
            };

            var imaging = new Imaging
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                StudyName = dto.StudyName.Trim(),
                StudyDate = dto.StudyDate!.Value,
                Finding = Clean(dto.Finding),
                DiagnosticFileId = diagnosticFile.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.DiagnosticFiles.Add(diagnosticFile);
                _context.ImagingRecords.Add(imaging);
                await _context.SaveChangesAsync();

                // Save physical file
                await _fileStorage.SaveAsync(storedFileName, fileBytes);

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                TryDeletePhysicalFile(storedFileName);
                throw;
            }

            var responseDto = new ImagingResponseDto
            {
                ImagingId = imaging.Id,
                PatientId = imaging.PatientId,
                StudyName = imaging.StudyName,
                StudyDate = imaging.StudyDate,
                Finding = imaging.Finding,
                DiagnosticFileId = diagnosticFile.Id,
                FileName = diagnosticFile.FileName,
                ContentType = diagnosticFile.ContentType,
                FileUrl = BuildFileUrl(patientId, diagnosticFile.Id)
            };

            return (CreateDiagnosticStatus.Created, responseDto, null);
        }

        public static string BuildFileUrl(Guid patientId, Guid fileId)
        {
            return $"/api/Patients/{patientId}/diagnostics/files/{fileId}";
        }

        public async Task<(ModifyDiagnosticStatus Status, LabResultResponseDto? Result, List<ApiError>? Errors)>
            UpdateLabResultAsync(Guid patientId, Guid id, UpdateLabResultDto dto)
        {
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (ModifyDiagnosticStatus.PatientNotFound, null, null);
            }

            if (!patient.IsActive)
            {
                return (ModifyDiagnosticStatus.PatientInactive, null, null);
            }

            var labResult = await _context.LabResults
                .Include(l => l.DiagnosticFile)
                .FirstOrDefaultAsync(l => l.Id == id && l.PatientId == patientId && l.IsActive);

            if (labResult == null)
            {
                return (ModifyDiagnosticStatus.RecordNotFound, null, null);
            }

            var errors = new List<ApiError>();

            if (string.IsNullOrWhiteSpace(dto.TestName))
            {
                errors.Add(new ApiError { Field = "TestName", Message = "TestName is required." });
            }
            else if (dto.TestName.Trim().Length > 200)
            {
                errors.Add(new ApiError { Field = "TestName", Message = "TestName must not exceed 200 characters." });
            }

            if (dto.RecordedAt == null || dto.RecordedAt == default(DateTime))
            {
                errors.Add(new ApiError { Field = "RecordedAt", Message = "RecordedAt is required." });
            }

            if (!string.IsNullOrWhiteSpace(dto.ResultValue) && dto.ResultValue.Trim().Length > 50)
            {
                errors.Add(new ApiError { Field = "ResultValue", Message = "ResultValue must not exceed 50 characters." });
            }

            if (!string.IsNullOrWhiteSpace(dto.Unit) && dto.Unit.Trim().Length > 50)
            {
                errors.Add(new ApiError { Field = "Unit", Message = "Unit must not exceed 50 characters." });
            }

            if (!string.IsNullOrWhiteSpace(dto.Flag) && dto.Flag.Trim().Length > 20)
            {
                errors.Add(new ApiError { Field = "Flag", Message = "Flag must not exceed 20 characters." });
            }

            byte[]? newFileBytes = null;
            if (dto.File != null)
            {
                var fileValidation = await ValidatePdfFileAsync(dto.File);
                if (fileValidation.Error != null)
                {
                    errors.Add(fileValidation.Error);
                }
                else
                {
                    newFileBytes = fileValidation.Content;
                }
            }

            if (errors.Count > 0)
            {
                return (ModifyDiagnosticStatus.ValidationError, null, errors);
            }

            labResult.TestName = dto.TestName.Trim();
            labResult.ResultValue = Clean(dto.ResultValue);
            labResult.Unit = Clean(dto.Unit);
            labResult.Flag = Clean(dto.Flag);
            labResult.RecordedAt = dto.RecordedAt!.Value;

            DiagnosticFile? activeFile = labResult.DiagnosticFile;

            if (newFileBytes != null && dto.File != null)
            {
                var fileId = Guid.NewGuid();
                var originalFileName = Path.GetFileName(dto.File.FileName);
                if (string.IsNullOrWhiteSpace(originalFileName) || !originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName = $"{Slug(dto.TestName)}_{DateTime.UtcNow:yyyy-MM-dd}.pdf";
                }

                var storedFileName = $"{patientId}/{fileId}.pdf";

                var newDiagnosticFile = new DiagnosticFile
                {
                    Id = fileId,
                    PatientId = patientId,
                    FileName = originalFileName,
                    ContentType = "application/pdf",
                    StoredFileName = storedFileName,
                    FileSizeBytes = newFileBytes.Length,
                    CreatedAt = DateTime.UtcNow
                };

                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    _context.DiagnosticFiles.Add(newDiagnosticFile);
                    labResult.DiagnosticFileId = newDiagnosticFile.Id;
                    await _context.SaveChangesAsync();

                    await _fileStorage.SaveAsync(storedFileName, newFileBytes);
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    TryDeletePhysicalFile(storedFileName);
                    throw;
                }

                activeFile = newDiagnosticFile;
            }
            else
            {
                await _context.SaveChangesAsync();
            }

            var responseDto = new LabResultResponseDto
            {
                LabResultId = labResult.Id,
                PatientId = labResult.PatientId,
                TestName = labResult.TestName,
                ResultValue = labResult.ResultValue,
                Unit = labResult.Unit,
                Flag = labResult.Flag,
                RecordedAt = labResult.RecordedAt,
                DiagnosticFileId = activeFile?.Id,
                FileName = activeFile?.FileName,
                ContentType = activeFile?.ContentType,
                FileUrl = activeFile != null ? BuildFileUrl(patientId, activeFile.Id) : null
            };

            return (ModifyDiagnosticStatus.Success, responseDto, null);
        }

        public async Task<(ModifyDiagnosticStatus Status, ImagingResponseDto? Result, List<ApiError>? Errors)>
            UpdateImagingAsync(Guid patientId, Guid id, UpdateImagingDto dto)
        {
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return (ModifyDiagnosticStatus.PatientNotFound, null, null);
            }

            if (!patient.IsActive)
            {
                return (ModifyDiagnosticStatus.PatientInactive, null, null);
            }

            var imaging = await _context.ImagingRecords
                .Include(i => i.DiagnosticFile)
                .FirstOrDefaultAsync(i => i.Id == id && i.PatientId == patientId && i.IsActive);

            if (imaging == null)
            {
                return (ModifyDiagnosticStatus.RecordNotFound, null, null);
            }

            var errors = new List<ApiError>();

            if (string.IsNullOrWhiteSpace(dto.StudyName))
            {
                errors.Add(new ApiError { Field = "StudyName", Message = "StudyName is required." });
            }
            else if (dto.StudyName.Trim().Length > 200)
            {
                errors.Add(new ApiError { Field = "StudyName", Message = "StudyName must not exceed 200 characters." });
            }

            if (dto.StudyDate == null || dto.StudyDate == default(DateTime))
            {
                errors.Add(new ApiError { Field = "StudyDate", Message = "StudyDate is required." });
            }

            if (!string.IsNullOrWhiteSpace(dto.Finding) && dto.Finding.Trim().Length > 2000)
            {
                errors.Add(new ApiError { Field = "Finding", Message = "Finding must not exceed 2000 characters." });
            }

            byte[]? newFileBytes = null;
            if (dto.File != null)
            {
                var fileValidation = await ValidatePdfFileAsync(dto.File);
                if (fileValidation.Error != null)
                {
                    errors.Add(fileValidation.Error);
                }
                else
                {
                    newFileBytes = fileValidation.Content;
                }
            }

            if (errors.Count > 0)
            {
                return (ModifyDiagnosticStatus.ValidationError, null, errors);
            }

            imaging.StudyName = dto.StudyName.Trim();
            imaging.StudyDate = dto.StudyDate!.Value;
            imaging.Finding = Clean(dto.Finding);

            DiagnosticFile? activeFile = imaging.DiagnosticFile;

            if (newFileBytes != null && dto.File != null)
            {
                var fileId = Guid.NewGuid();
                var originalFileName = Path.GetFileName(dto.File.FileName);
                if (string.IsNullOrWhiteSpace(originalFileName) || !originalFileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName = $"{Slug(dto.StudyName)}_{DateTime.UtcNow:yyyy-MM-dd}.pdf";
                }

                var storedFileName = $"{patientId}/{fileId}.pdf";

                var newDiagnosticFile = new DiagnosticFile
                {
                    Id = fileId,
                    PatientId = patientId,
                    FileName = originalFileName,
                    ContentType = "application/pdf",
                    StoredFileName = storedFileName,
                    FileSizeBytes = newFileBytes.Length,
                    CreatedAt = DateTime.UtcNow
                };

                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    _context.DiagnosticFiles.Add(newDiagnosticFile);
                    imaging.DiagnosticFileId = newDiagnosticFile.Id;
                    await _context.SaveChangesAsync();

                    await _fileStorage.SaveAsync(storedFileName, newFileBytes);
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    TryDeletePhysicalFile(storedFileName);
                    throw;
                }

                activeFile = newDiagnosticFile;
            }
            else
            {
                await _context.SaveChangesAsync();
            }

            var responseDto = new ImagingResponseDto
            {
                ImagingId = imaging.Id,
                PatientId = imaging.PatientId,
                StudyName = imaging.StudyName,
                StudyDate = imaging.StudyDate,
                Finding = imaging.Finding,
                DiagnosticFileId = activeFile?.Id,
                FileName = activeFile?.FileName,
                ContentType = activeFile?.ContentType,
                FileUrl = activeFile != null ? BuildFileUrl(patientId, activeFile.Id) : null
            };

            return (ModifyDiagnosticStatus.Success, responseDto, null);
        }

        public async Task<ModifyDiagnosticStatus> DeleteLabResultAsync(Guid patientId, Guid id)
        {
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return ModifyDiagnosticStatus.PatientNotFound;
            }

            if (!patient.IsActive)
            {
                return ModifyDiagnosticStatus.PatientInactive;
            }

            var labResult = await _context.LabResults
                .FirstOrDefaultAsync(l => l.Id == id && l.PatientId == patientId && l.IsActive);

            if (labResult == null)
            {
                return ModifyDiagnosticStatus.RecordNotFound;
            }

            labResult.IsActive = false;
            await _context.SaveChangesAsync();

            return ModifyDiagnosticStatus.Success;
        }

        public async Task<ModifyDiagnosticStatus> DeleteImagingAsync(Guid patientId, Guid id)
        {
            var patient = await _patientAccess.GetAccessiblePatients()
                .Where(p => p.Id == patientId)
                .Select(p => new { p.Id, p.IsActive })
                .FirstOrDefaultAsync();

            if (patient == null)
            {
                return ModifyDiagnosticStatus.PatientNotFound;
            }

            if (!patient.IsActive)
            {
                return ModifyDiagnosticStatus.PatientInactive;
            }

            var imaging = await _context.ImagingRecords
                .FirstOrDefaultAsync(i => i.Id == id && i.PatientId == patientId && i.IsActive);

            if (imaging == null)
            {
                return ModifyDiagnosticStatus.RecordNotFound;
            }

            imaging.IsActive = false;
            await _context.SaveChangesAsync();

            return ModifyDiagnosticStatus.Success;
        }

        private Task<bool> CanAccessPatientAsync(Guid patientId)
        {
            return _patientAccess.GetAccessiblePatients()
                .AnyAsync(p => p.Id == patientId);
        }

        private async Task<(ApiError? Error, byte[]? Content)> ValidatePdfFileAsync(Microsoft.AspNetCore.Http.IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return (new ApiError { Field = "File", Message = "A PDF file is required." }, null);
            }

            if (file.Length > _maxFileSizeBytes)
            {
                var maxMb = _maxFileSizeBytes / (1024 * 1024);
                return (new ApiError { Field = "File", Message = $"File size exceeds the allowed limit of {maxMb} MB." }, null);
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return (new ApiError { Field = "File", Message = "Only PDF documents (.pdf) are allowed." }, null);
            }

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                bytes = ms.ToArray();
            }

            if (bytes.Length < 5)
            {
                return (new ApiError { Field = "File", Message = "The file content is not a valid PDF document." }, null);
            }

            // PDF files start with %PDF- (or %PDF- within the first 1024 bytes)
            var headerSpan = bytes.AsSpan(0, Math.Min(bytes.Length, 1024));
            var hasPdfHeader = headerSpan.IndexOf(PdfMagicBytes) >= 0;

            if (!hasPdfHeader)
            {
                return (new ApiError { Field = "File", Message = "The file content is not a valid PDF document." }, null);
            }

            return (null, bytes);
        }

        private void TryDeletePhysicalFile(string storedFileName)
        {
            try
            {
                var fullPath = _fileStorage.GetFullPath(storedFileName);
                if (fullPath != null && File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
                // Suppress file delete failure during rollback
            }
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string Slug(string name)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var cleaned = string.Join("_", name.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
            return cleaned.ToLowerInvariant().Replace(' ', '_');
        }
    }
}
