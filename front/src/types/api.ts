export type UserInfo = { id: string; userName: string; email?: string; roles: string[]; permissions: string[]; branches: string[] }
export type AuthResponse = { accessToken: string; expiresAt: string }
export type BranchOption = { id: string; name: string; code: string }
export type PageResult<T> = { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number }
export type Student = { id: string; firstName: string; lastName: string; email?: string; phone?: string; status: string; branchId: string }
export type Course = { id: string; name: string; description?: string; durationHours: number; price: number; status: string }
export type Grade = { id: string; assessmentId: string; studentId: string; score: number; letterGrade?: string; gpaPoints?: number }
export type Attendance = { id: string; lessonId: string; studentId: string; status: 'Present'|'Absent'|'Late'|'Excused'; comment?: string }
export type Award = { id: string; title: string; type: string; description?: string; awardedOn: string }
export type Notification = { id: string; title: string; body: string; createdAt: string; readAt?: string }
export type Schedule = { id: string; dayOfWeek: number; startTime: string; endTime: string; groupId: string; courseId: string; roomId: string }

// Enums are serialised as numbers by the API.
export const LeadStatus = { New: 0, Contacted: 1, TrialScheduled: 2, Won: 3, Lost: 4 } as const
export type LeadStatusValue = (typeof LeadStatus)[keyof typeof LeadStatus]
export const RiskLevel = { Low: 0, Medium: 1, High: 2 } as const
export type RiskLevelValue = (typeof RiskLevel)[keyof typeof RiskLevel]
export type Lead = { id: string; fullName: string; phone?: string; email?: string; source?: string; status: LeadStatusValue; branchId: string; interestedCourseId?: string; nextContactAt?: string; convertedStudentId?: string; version: number }
export type Debtor = { studentId: string; fullName: string; branchId: string; debt: number }
export type RiskTrendPoint = { day: string; students: number; averageScore: number; highRisk: number }
export type AtRiskStudent = { studentId: string; fullName: string; branchId: string; score: number; level: RiskLevelValue; factors: string[]; debt: number }
