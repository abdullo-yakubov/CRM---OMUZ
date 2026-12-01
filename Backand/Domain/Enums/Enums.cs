namespace Domain.Enums;

public enum StudentStatus { Enrolled, Active, Transferred, Left, Finished, Suspended, Expelled }
public enum CourseStatus { Draft, Active, Completed, Archived }
public enum EnrollmentStatus { Active, Completed, Cancelled, Transferred }
public enum AttendanceStatus { Present, Absent, Late, Excused }
public enum PaymentType { Charge, Receipt, Refund, Discount, Adjustment, Reversal }
public enum PaymentStatus { Draft, Posted, Reversed }
public enum NotificationStatus { Queued, Sent, Delivered, Failed, Read }
public enum NotificationChannel { InApp, Email, Telegram, Sms, Push }
public enum DataScope { AllBranches, AssignedBranches, OwnRecords }
public enum EmployeeStatus { Active, OnLeave, Terminated }
