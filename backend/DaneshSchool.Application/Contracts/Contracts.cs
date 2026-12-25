namespace DaneshSchool.Application.Contracts;

public record LoginRequest(string Email, string Password, string? MfaCode = null, string? TenantSlug = null);
public record RefreshRequest(string RefreshToken);
public record AuthResponse(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc, string FullName, string Role);
public record CreateStudentRequest(string FirstName, string LastName, string StudentNumber, string GradeLevel, DateOnly? BirthDate, string? ParentName, string? ParentPhone, string? Email);
public record CreateTeacherRequest(string FullName, string Email, string Subject, string? Phone, int YearsOfExperience);
public record CreateCourseRequest(string TitleFa, string TitleEn, string DescriptionFa, string DescriptionEn, string GradeRange, bool IsPublished);
public record CreateClassRequest(string Name, string GradeLevel, int Capacity, int? TeacherId);
public record EnrollmentRequest(int StudentId, int ClassId);
public record AttendanceRequest(int StudentId, int ClassId, DateOnly AttendanceDate, string Status, string? Note);
public record GradeRequest(int StudentId, int CourseId, decimal Score, decimal MaximumScore, string? Term, string? Note);
public record NewsRequest(string TitleFa, string TitleEn, string Slug, string SummaryFa, string SummaryEn, string BodyFa, string BodyEn, bool IsPublished);
public record ContactRequestDto(string FullName, string Email, string? Phone, string Message);

public record CreateUserRequest(string FullName, string Email, string Password, string Role, string PreferredLanguage, int? RelatedStudentId = null, int? RelatedTeacherId = null);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record CreateExamRequest(string TitleFa, string TitleEn, string? Description, int CourseId, int ClassId, DateTime StartsAtUtc, DateTime EndsAtUtc, int DurationMinutes, int MaximumAttempts, decimal MaximumScore);
public record CreateExamQuestionRequest(string TextFa, string TextEn, string Type, decimal Score, int SortOrder, List<CreateExamOptionRequest> Options);
public record CreateExamOptionRequest(string TextFa, string TextEn, bool IsCorrect);
public record SubmitExamRequest(List<SubmitExamAnswerRequest> Answers);
public record SubmitExamAnswerRequest(int QuestionId, int? SelectedOptionId, string? TextAnswer);
public record GradeExamAnswerRequest(decimal AwardedScore);

public record CreateInvoiceLineRequest(string Description, decimal Quantity, decimal UnitPrice);
public record CreateInvoiceRequest(int StudentId, DateOnly IssueDate, DateOnly DueDate, string Currency, string? Notes, List<CreateInvoiceLineRequest> Lines);
public record RecordPaymentRequest(decimal Amount, string Method, string Reference, string? Notes);
