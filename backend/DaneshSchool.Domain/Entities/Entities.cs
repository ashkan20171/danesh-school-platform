namespace DaneshSchool.Domain.Entities;

public abstract class AuditableEntity
{
    public int Id { get; set; }
    public int TenantId { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}




public sealed class SubscriptionPlan
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string NameFa { get; set; } = "";
    public string NameEn { get; set; } = "";
    public decimal MonthlyPrice { get; set; }
    public decimal AnnualPrice { get; set; }
    public string Currency { get; set; } = "EUR";
    public int MaxStudents { get; set; }
    public int MaxUsers { get; set; }
    public int MaxBranches { get; set; }
    public string FeaturesJson { get; set; } = "[]";
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TenantSubscription : AuditableEntity
{
    public int PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }
    public string Status { get; set; } = "Trial";
    public string BillingCycle { get; set; } = "Monthly";
    public DateTime StartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CurrentPeriodStartsAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CurrentPeriodEndsAtUtc { get; set; } = DateTime.UtcNow.AddDays(14);
    public DateTime? TrialEndsAtUtc { get; set; } = DateTime.UtcNow.AddDays(14);
    public DateTime? GracePeriodEndsAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public string? ProviderCustomerId { get; set; }
    public string? ProviderSubscriptionId { get; set; }
}

public sealed class SubscriptionInvoice : AuditableEntity
{
    public string InvoiceNumber { get; set; } = "";
    public int SubscriptionId { get; set; }
    public TenantSubscription? Subscription { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Status { get; set; } = "Draft";
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime DueAtUtc { get; set; } = DateTime.UtcNow.AddDays(7);
    public DateTime? PaidAtUtc { get; set; }
    public string? StripeCheckoutSessionId { get; set; }
    public string? ProviderInvoiceId { get; set; }
    public string? StripeCheckoutUrl { get; set; }
    public DateTime? StripeCheckoutExpiresAtUtc { get; set; }
}

public sealed class SubscriptionPayment : AuditableEntity
{
    public int InvoiceId { get; set; }
    public SubscriptionInvoice? Invoice { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Provider { get; set; } = "Manual";
    public string Status { get; set; } = "Pending";
    public string? ProviderReference { get; set; }
    public string? Notes { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
}

public sealed class Tenant
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Status { get; set; } = "Active";
    public string DefaultLanguage { get; set; } = "fa";
    public string TimeZone { get; set; } = "Europe/Berlin";
    public string Currency { get; set; } = "EUR";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SchoolBranch : AuditableEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsMain { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AcademicYear : AuditableEntity
{
    public string Name { get; set; } = "";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsClosed { get; set; }
}

public sealed class AcademicTerm : AuditableEntity
{
    public int AcademicYearId { get; set; }
    public AcademicYear? AcademicYear { get; set; }
    public string Name { get; set; } = "";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
}

public sealed class OrganizationUnit : AuditableEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string UnitType { get; set; } = "Department";
    public int? ParentUnitId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class SchoolUser : AuditableEntity
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Student";
    public bool IsActive { get; set; } = true;
    public bool MfaEnabled { get; set; }
    public string? MfaSecretProtected { get; set; }
    public long? MfaLastUsedStep { get; set; }
    public string PreferredLanguage { get; set; } = "fa";
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public Student? StudentProfile { get; set; }
    public Teacher? TeacherProfile { get; set; }
    public ICollection<StudentGuardian> GuardianLinks { get; set; } = new List<StudentGuardian>();
}

public sealed class RefreshToken : AuditableEntity
{
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
}

public sealed class Student : AuditableEntity
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string StudentNumber { get; set; } = "";
    public DateOnly? BirthDate { get; set; }
    public string? ParentName { get; set; }
    public string? ParentPhone { get; set; }
    public string? Email { get; set; }
    public string GradeLevel { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public int? UserId { get; set; }
    public SchoolUser? User { get; set; }
    public ICollection<StudentGuardian> Guardians { get; set; } = new List<StudentGuardian>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

public sealed class Teacher : AuditableEntity
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Subject { get; set; } = "";
    public string? Phone { get; set; }
    public int YearsOfExperience { get; set; }
    public bool IsActive { get; set; } = true;
    public int? UserId { get; set; }
    public SchoolUser? User { get; set; }
}

public sealed class StudentGuardian : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
    public string Relationship { get; set; } = "Parent";
}

public sealed class Course : AuditableEntity
{
    public string TitleFa { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string DescriptionFa { get; set; } = "";
    public string DescriptionEn { get; set; } = "";
    public string GradeRange { get; set; } = "";
    public bool IsPublished { get; set; }
}

public sealed class SchoolClass : AuditableEntity
{
    public string Name { get; set; } = "";
    public string GradeLevel { get; set; } = "";
    public int Capacity { get; set; }
    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

public sealed class Enrollment : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public DateOnly EnrollmentDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public string Status { get; set; } = "Active";
}

public sealed class AttendanceRecord : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public string Status { get; set; } = "Present";
    public string? Note { get; set; }
}

public sealed class GradeRecord : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }
    public decimal Score { get; set; }
    public decimal MaximumScore { get; set; } = 20;
    public string? Term { get; set; }
    public string? Note { get; set; }
}

public sealed class NewsArticle : AuditableEntity
{
    public string TitleFa { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string Slug { get; set; } = "";
    public string SummaryFa { get; set; } = "";
    public string SummaryEn { get; set; } = "";
    public string BodyFa { get; set; } = "";
    public string BodyEn { get; set; } = "";
    public bool IsPublished { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}

public sealed class ContactRequest : AuditableEntity
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string Message { get; set; } = "";
    public string Status { get; set; } = "New";
}


public sealed class Exam : AuditableEntity
{
    public string TitleFa { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string? Description { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }
    public int ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public int CreatedByUserId { get; set; }
    public SchoolUser? CreatedBy { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public int MaximumAttempts { get; set; } = 1;
    public decimal MaximumScore { get; set; } = 20;
    public string Status { get; set; } = "Draft";
    public ICollection<ExamQuestion> Questions { get; set; } = new List<ExamQuestion>();
    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}

public sealed class ExamQuestion : AuditableEntity
{
    public int ExamId { get; set; }
    public Exam? Exam { get; set; }
    public string TextFa { get; set; } = "";
    public string TextEn { get; set; } = "";
    public string Type { get; set; } = "SingleChoice";
    public decimal Score { get; set; } = 1;
    public int SortOrder { get; set; }
    public ICollection<ExamOption> Options { get; set; } = new List<ExamOption>();
}

public sealed class ExamOption : AuditableEntity
{
    public int QuestionId { get; set; }
    public ExamQuestion? Question { get; set; }
    public string TextFa { get; set; } = "";
    public string TextEn { get; set; } = "";
    public bool IsCorrect { get; set; }
}

public sealed class ExamAttempt : AuditableEntity
{
    public int ExamId { get; set; }
    public Exam? Exam { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public decimal Score { get; set; }
    public decimal MaximumScore { get; set; }
    public string Status { get; set; } = "InProgress";
    public ICollection<ExamAnswer> Answers { get; set; } = new List<ExamAnswer>();
}

public sealed class ExamAnswer : AuditableEntity
{
    public int AttemptId { get; set; }
    public ExamAttempt? Attempt { get; set; }
    public int QuestionId { get; set; }
    public ExamQuestion? Question { get; set; }
    public int? SelectedOptionId { get; set; }
    public ExamOption? SelectedOption { get; set; }
    public string? TextAnswer { get; set; }
    public decimal AwardedScore { get; set; }
    public bool IsManuallyGraded { get; set; }
}

public sealed class FeeInvoice : AuditableEntity
{
    public string InvoiceNumber { get; set; } = "";
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Status { get; set; } = "Issued";
    public string? Notes { get; set; }
    public int CreatedByUserId { get; set; }
    public SchoolUser? CreatedBy { get; set; }
    public ICollection<FeeInvoiceLine> Lines { get; set; } = new List<FeeInvoiceLine>();
    public ICollection<FeePayment> Payments { get; set; } = new List<FeePayment>();
}

public sealed class FeeInvoiceLine : AuditableEntity
{
    public int InvoiceId { get; set; }
    public FeeInvoice? Invoice { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
}

public sealed class FeePayment : AuditableEntity
{
    public int InvoiceId { get; set; }
    public FeeInvoice? Invoice { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
    public string Method { get; set; } = "Cash";
    public string Reference { get; set; } = "";
    public string Status { get; set; } = "Confirmed";
    public int RecordedByUserId { get; set; }
    public SchoolUser? RecordedBy { get; set; }
    public string? Notes { get; set; }
}

public sealed class TransportVehicle : AuditableEntity
{
    public string PlateNumber { get; set; } = "";
    public string Model { get; set; } = "";
    public int Capacity { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<TransportRoute> Routes { get; set; } = new List<TransportRoute>();
}

public sealed class TransportRoute : AuditableEntity
{
    public string Name { get; set; } = "";
    public string Direction { get; set; } = "Both";
    public string DriverName { get; set; } = "";
    public string DriverPhone { get; set; } = "";
    public int VehicleId { get; set; }
    public TransportVehicle? Vehicle { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<TransportStop> Stops { get; set; } = new List<TransportStop>();
    public ICollection<StudentTransportAssignment> Assignments { get; set; } = new List<StudentTransportAssignment>();
    public ICollection<TransportTrip> Trips { get; set; } = new List<TransportTrip>();
}

public sealed class TransportStop : AuditableEntity
{
    public int RouteId { get; set; }
    public TransportRoute? Route { get; set; }
    public string Name { get; set; } = "";
    public int Sequence { get; set; }
    public string PickupTime { get; set; } = "07:30";
    public string? Address { get; set; }
}

public sealed class StudentTransportAssignment : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int RouteId { get; set; }
    public TransportRoute? Route { get; set; }
    public int StopId { get; set; }
    public TransportStop? Stop { get; set; }
    public string Direction { get; set; } = "Both";
    public DateOnly StartsOn { get; set; }
    public DateOnly? EndsOn { get; set; }
    public string Status { get; set; } = "Active";
    public string? Notes { get; set; }
}

public sealed class TransportTrip : AuditableEntity
{
    public int RouteId { get; set; }
    public TransportRoute? Route { get; set; }
    public DateOnly TripDate { get; set; }
    public string Direction { get; set; } = "Pickup";
    public string Status { get; set; } = "Planned";
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? Notes { get; set; }
}


public sealed class LibraryBook : AuditableEntity
{
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Category { get; set; } = "";
    public string Language { get; set; } = "fa";
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<BookLoan> Loans { get; set; } = new List<BookLoan>();
}

public sealed class BookLoan : AuditableEntity
{
    public int BookId { get; set; }
    public LibraryBook? Book { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public DateOnly BorrowedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? ReturnedOn { get; set; }
    public string Status { get; set; } = "Borrowed";
    public int IssuedByUserId { get; set; }
    public SchoolUser? IssuedBy { get; set; }
}

public sealed class InventoryItem : AuditableEntity
{
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Unit { get; set; } = "pcs";
    public decimal QuantityOnHand { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal UnitCost { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();
}

public sealed class InventoryMovement : AuditableEntity
{
    public int ItemId { get; set; }
    public InventoryItem? Item { get; set; }
    public string MovementType { get; set; } = "Receipt";
    public decimal Quantity { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reference { get; set; } = "";
    public string? Notes { get; set; }
    public int RecordedByUserId { get; set; }
    public SchoolUser? RecordedBy { get; set; }
}


public sealed class SchoolNotification : AuditableEntity
{
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Category { get; set; } = "General";
    public string? TargetUrl { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}

public sealed class SchoolMessage : AuditableEntity
{
    public int SenderUserId { get; set; }
    public SchoolUser? Sender { get; set; }
    public int RecipientUserId { get; set; }
    public SchoolUser? Recipient { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime? ReadAtUtc { get; set; }
}

public sealed class SchoolAnnouncement : AuditableEntity
{
    public int CreatedByUserId { get; set; }
    public SchoolUser? CreatedBy { get; set; }
    public string TitleFa { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string BodyFa { get; set; } = "";
    public string BodyEn { get; set; } = "";
    public string TargetRole { get; set; } = "All";
    public bool IsPublished { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
}


public sealed class SchoolCalendarEvent : AuditableEntity
{
    public string TitleFa { get; set; } = "";
    public string TitleEn { get; set; } = "";
    public string DescriptionFa { get; set; } = "";
    public string DescriptionEn { get; set; } = "";
    public string Category { get; set; } = "Academic";
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string? Location { get; set; }
    public string TargetRole { get; set; } = "All";
    public bool IsPublished { get; set; } = true;
    public int CreatedByUserId { get; set; }
    public SchoolUser? CreatedBy { get; set; }
}

public sealed class EmployeeProfile : AuditableEntity
{
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
    public string EmployeeNumber { get; set; } = "";
    public string Department { get; set; } = "";
    public string Position { get; set; } = "";
    public DateOnly HireDate { get; set; }
    public string ContractType { get; set; } = "Permanent";
    public decimal MonthlyBaseSalary { get; set; }
    public string Currency { get; set; } = "EUR";
    public bool IsActive { get; set; } = true;
    public ICollection<EmploymentContract> Contracts { get; set; } = new List<EmploymentContract>();
    public ICollection<StaffAttendance> Attendance { get; set; } = new List<StaffAttendance>();
    public ICollection<EmployeeLeaveRequest> LeaveRequests { get; set; } = new List<EmployeeLeaveRequest>();
    public ICollection<PayrollSlip> PayrollSlips { get; set; } = new List<PayrollSlip>();
}

public sealed class EmploymentContract : AuditableEntity
{
    public int EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public string ContractNumber { get; set; } = "";
    public string ContractType { get; set; } = "Permanent";
    public DateOnly StartsOn { get; set; }
    public DateOnly? EndsOn { get; set; }
    public decimal MonthlySalary { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Status { get; set; } = "Active";
}

public sealed class StaffAttendance : AuditableEntity
{
    public int EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public DateOnly AttendanceDate { get; set; }
    public DateTime? CheckInUtc { get; set; }
    public DateTime? CheckOutUtc { get; set; }
    public string Status { get; set; } = "Present";
    public string? Notes { get; set; }
}

public sealed class EmployeeLeaveRequest : AuditableEntity
{
    public int EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public string LeaveType { get; set; } = "Annual";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
    public decimal RequestedDays { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public int? ReviewedByUserId { get; set; }
    public SchoolUser? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNote { get; set; }
}

public sealed class PayrollPeriod : AuditableEntity
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string Status { get; set; } = "Draft";
    public int CreatedByUserId { get; set; }
    public SchoolUser? CreatedBy { get; set; }
    public ICollection<PayrollSlip> Slips { get; set; } = new List<PayrollSlip>();
}

public sealed class PayrollSlip : AuditableEntity
{
    public int PeriodId { get; set; }
    public PayrollPeriod? Period { get; set; }
    public int EmployeeId { get; set; }
    public EmployeeProfile? Employee { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal Allowances { get; set; }
    public decimal Deductions { get; set; }
    public decimal GrossPay { get; set; }
    public decimal NetPay { get; set; }
    public string Currency { get; set; } = "EUR";
    public DateTime? PaidAtUtc { get; set; }
    public string? PaymentReference { get; set; }
}



public sealed class LearningKnowledgeDocument : AuditableEntity
{
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    public string Title { get; set; } = "";
    public string GradeLevel { get; set; } = "";
    public string Language { get; set; } = "fa";
    public string Content { get; set; } = "";
    public bool IsApproved { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
}

public sealed class PersonalizedLearningPlan : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int CreatedByUserId { get; set; }
    public string Title { get; set; } = "";
    public string FocusSummary { get; set; } = "";
    public string GoalsJson { get; set; } = "[]";
    public string Status { get; set; } = "Active";
    public DateOnly ReviewOn { get; set; }
}

public sealed class LearningExercise : AuditableEntity
{
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    public int CreatedByUserId { get; set; }
    public string Title { get; set; } = "";
    public string Language { get; set; } = "fa";
    public string Difficulty { get; set; } = "Foundational";
    public string QuestionsJson { get; set; } = "[]";
    public string Status { get; set; } = "Assigned";
    public DateTime? DueAtUtc { get; set; }
}

public sealed class LearningSubmission : AuditableEntity
{
    public int ExerciseId { get; set; }
    public LearningExercise? Exercise { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public string AnswersJson { get; set; } = "[]";
    public string? AiFeedback { get; set; }
    public string? TeacherFeedback { get; set; }
    public decimal? TeacherScore { get; set; }
    public int? ReviewedByUserId { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string Status { get; set; } = "Submitted";
}

public sealed class AiInteraction : AuditableEntity
{
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
    public string Role { get; set; } = "";
    public string Provider { get; set; } = "OpenAICompatible";
    public string Model { get; set; } = "";
    public int PromptLength { get; set; }
    public int ResponseLength { get; set; }
    public string Status { get; set; } = "Succeeded";
}


public sealed class MobileDevice : AuditableEntity
{
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
    public string ExpoPushToken { get; set; } = "";
    public string Platform { get; set; } = "unknown";
    public string? DeviceName { get; set; }
    public DateTime LastSeenAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAtUtc { get; set; }
}


public sealed class AuditLog : AuditableEntity
{
    public int? ActorUserId { get; set; }
    public string Action { get; set; } = "Updated";
    public string EntityName { get; set; } = "";
    public string EntityKey { get; set; } = "";
    public string ChangedFields { get; set; } = "";
    public string? RequestPath { get; set; }
    public string? HttpMethod { get; set; }
    public string? IpAddress { get; set; }
    public string? TraceId { get; set; }
}


public sealed class AccessRole : AuditableEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AccessPermission
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Module { get; set; } = "";
    public string Action { get; set; } = "";
    public string NameFa { get; set; } = "";
    public string NameEn { get; set; } = "";
}

public sealed class AccessRolePermission : AuditableEntity
{
    public int RoleId { get; set; }
    public AccessRole? Role { get; set; }
    public int PermissionId { get; set; }
    public AccessPermission? Permission { get; set; }
}

public sealed class UserRoleAssignment : AuditableEntity
{
    public int UserId { get; set; }
    public SchoolUser? User { get; set; }
    public int RoleId { get; set; }
    public AccessRole? Role { get; set; }
    public int? BranchId { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
}


public sealed class PaymentWebhookEvent
{
    public int Id { get; set; }
    public string Provider { get; set; } = "Stripe";
    public string EventId { get; set; } = "";
    public string EventType { get; set; } = "";
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
    public string Status { get; set; } = "Received";
}


public sealed class SubscriptionRefundRequest : AuditableEntity
{
    public int InvoiceId { get; set; }
    public SubscriptionInvoice? Invoice { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Requested";
    public string? ProviderRefundId { get; set; }
    public string? ResolutionNote { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
}

public sealed class SubscriptionDispute : AuditableEntity
{
    public int InvoiceId { get; set; }
    public SubscriptionInvoice? Invoice { get; set; }
    public string Provider { get; set; } = "Stripe";
    public string ProviderDisputeId { get; set; } = "";
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Status { get; set; } = "NeedsResponse";
    public DateTime? EvidenceDueAtUtc { get; set; }
    public string? ResolutionNote { get; set; }
}
