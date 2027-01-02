namespace StudentGradeManagement.Models;

public class DashboardSummary
{
    public int TotalStudents { get; set; }
    public int TotalProgrammes { get; set; }
    public int TotalSubjects { get; set; }
    public int TotalSemesters { get; set; }
    public int TotalEnrollments { get; set; }
    public int TotalAssessments { get; set; }
    public int TotalMarks { get; set; }

    public int CompletedResults { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }

    public decimal ClassAverage { get; set; }
    public decimal PassPercentage { get; set; }
    public decimal FailPercentage { get; set; }

    public string MostCommonGrade { get; set; } = "N/A";

    public List<GradeDistributionItem> GradeDistribution { get; set; } = new();

    public List<SubjectPerformanceItem> SubjectPerformance { get; set; } = new();

    public List<DashboardStudentPerformanceItem> TopPerformers { get; set; } = new();

    public List<DashboardStudentPerformanceItem> LowestPerformers { get; set; } = new();

    public List<DashboardStudentPerformanceItem> StudentsNeedingSupport { get; set; } = new();

    public int StudentsWithCompletedResults { get; set; }

    public int StudentsWithFailures { get; set; }
}

public class GradeDistributionItem
{
    public string Grade { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Percentage { get; set; }
}

public class SubjectPerformanceItem
{
    public string SubjectCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public decimal AveragePercentage { get; set; }
    public int PassCount { get; set; }
    public int FailCount { get; set; }
}

public class DashboardStudentPerformanceItem
{
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;

    public decimal AveragePercentage { get; set; }

    public int CompletedSubjects { get; set; }
    public int PassedSubjects { get; set; }
    public int FailedSubjects { get; set; }
}