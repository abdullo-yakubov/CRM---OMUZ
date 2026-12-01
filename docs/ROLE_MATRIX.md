# Role and permission matrix

| Area | SuperAdmin | Admin | Director | Manager | Teacher | Student/Parent |
|---|---|---|---|---|---|---|
| Global configuration, roles, permissions | Full | Assigned operations | None | None | None | None |
| Branches | All | Assigned | Assigned read | Assigned read | Own branch | Own records |
| Students and enrollment | Full | Assigned CRUD | Read/report | Assigned CRUD | Assigned groups | Own/linked |
| Attendance and grades | Full | Assigned | Read/report | Assigned | Assigned groups edit | Own/linked read |
| Payments | Full | Assigned | Read/report | Assigned operations | None | Own read |
| Audit | All | Assigned scope | None | None | None | None |
| Reports | All | Assigned | Assigned | Assigned | Assigned academic | Own records |

The seed includes granular permission names such as `Students.Read`, `Students.Edit`, `Groups.OverrideCapacity`, `Grades.Edit`, `Payments.Edit`, `Reports.Export`, and `Admin.Audit`.
