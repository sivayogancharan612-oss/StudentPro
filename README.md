# StudentPro: Student Management System

A high-performance, modern desktop application built using **WPF (Windows Presentation Foundation)** and **.NET 8.0**. It serves as an institutional tool for managing student records, course enrollments, attendance, tuition finance, and academic progress with built-in role-based security and an advanced audit tracking engine.

---

## 🚀 Key Features

*   **Security & Authentication**: Dual-role support (**Admin** and **Staff**) powered by secure, local credential verification. Passwords are encrypted using **BCrypt.Net-Next**.
*   **Student Registry**: Comprehensive CRUD operations for student profiles, searchable indexing (by name, email, department), and CSV export capabilities.
*   **Academic Module**: Manage course directories and assign grades. Supports a transactional **Bulk Promotion** feature that increments years of study in a safe batch.
*   **Financial Tracking**: Monitor tuition balances, set dues, track payments, and filter records by status (Paid, Partial, Pending).
*   **Attendance Registry**: Track course-by-course daily attendance with detailed notes.
*   **Black Box Auditing & Analytics**: Transparent change logs tracking who performed what action, including **Before/After data state capture** for administrative oversight.
*   **Interactive Dashboard**: Provides instant telemetry on enrollment figures, academic warning states (probation counts), and departmental breakdowns.

---

## 🛠️ Tech Stack & Dependencies

*   **Framework**: WPF (.NET 8.0-windows)
*   **Database**: SQL Server LocalDB (`MSSQLLocalDB`)
*   **Data Access**: Direct ADO.NET client (`Microsoft.Data.SqlClient`)
*   **Libraries**:
    *   `BCrypt.Net-Next` (Password hashing)
*   **Pattern/Architecture**: Repository Pattern with decoupled Views and Helpers.

---

## 📂 Project Architecture

```
StudentPro/
├── Database/
│   ├── DatabaseHelper.cs   # Handles connection management and creates the DB/schema automatically on first run
│   ├── AuditEngine.cs      # Core logging module that captures user transactions and data diffs
│   └── Session.cs          # Active logged-in user state session
├── Models/
│   ├── Student.cs          # Student entity model
│   ├── SystemUser.cs       # Admin/Staff login model
│   ├── Course.cs           # Course catalog entity
│   ├── Grade.cs            # Enrollment grades
│   ├── AttendanceRecord.cs # Attendance log
│   ├── FeeRecord.cs        # Invoice and payment track
│   └── AuditEntry.cs       # Schema for audit logs
├── Utility/
│   ├── StudentRepository.cs# Isolated database commands for students
│   ├── UserRepository.cs   # Authenticate and query users
│   ├── AppLogger.cs        # Diagnostic application logs
│   └── ViewHelper.cs       # WPF helpers (validation, CSV exports)
└── Views/
    ├── LoginWindow.xaml    # User login panel
    ├── MainShell.xaml      # Core application Shell layout and navigation
    ├── DashboardView.xaml  # System status dashboard
    ├── StudentsView.xaml   # Student Registry management
    ├── AcademicView.xaml   # Courses and grades management
    ├── AttendanceView.xaml # Daily attendance records
    ├── FinanceView.xaml    # Tuition fees tracking
    ├── UsersView.xaml      # Staff accounts management
    └── AuditView.xaml      # Auditing and logs viewer
```

---

## 🔧 Database Setup & Seeding

No manual SQL Server installation or database attachment is required! The application bootstraps itself on startup:
1. It connects to SQL Server LocalDB.
2. If `StudentProDB` is missing, it creates the database programmatically.
3. It constructs the schema (`Users`, `Students`, `Courses`, `Grades`, `Attendance`, `Fees`, `AuditLogs`).
4. It seeds initial default values, including two sample user logins:
   * **Admin Login**: `admin` / `admin123`
   * **Staff Login**: `staff` / `staff123`

---

## ⚙️ How to Run locally

### Prerequisites
*   [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
*   [Visual Studio 2022](https://visualstudio.microsoft.com/) with the **.NET Desktop Development** workload installed (includes LocalDB).

### Instructions
1. Clone the repository.
2. Open the solution file `StudentPro.sln` in Visual Studio 2022.
3. Click **Start** (or press `F5`) to run the application.
4. Log in using `admin` / `admin123` to access all features.
