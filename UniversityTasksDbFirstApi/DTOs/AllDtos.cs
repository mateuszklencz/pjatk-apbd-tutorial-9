using System.Collections.Generic;

namespace UniversityTasksDbFirstApi.DTOs;

public class CourseDto
{
    public int CourseId { get; set; }
    public string Code { get; set; }
    public string Name { get; set; }
    public int Credits { get; set; }
    public int AssignmentCount { get; set; }
}

public class AssignmentDto
{
    public int AssignmentId { get; set; }
    public string Title { get; set; }
    public System.DateTime DueDate { get; set; }
    public int MaxPoints { get; set; }
    public bool IsPublished { get; set; }
    public int SubmissionCount { get; set; }
}

public class StudentDashboardDto
{
    public int StudentId { get; set; }
    public string IndexNumber { get; set; }
    public string FullName { get; set; }
    public bool IsActive { get; set; }
    public List<string> Enrollments { get; set; }
    public List<SubmissionDto> Submissions { get; set; }
}

public class SubmissionDto
{
    public int SubmissionId { get; set; }
    public string Student { get; set; }
    public string Assignment { get; set; }
    public string RepositoryUrl { get; set; }
    public string Status { get; set; }
    public int? Score { get; set; }
    public string Feedback { get; set; }
}

public class CreateSubmissionDto
{
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }
    public string RepositoryUrl { get; set; }
}

public class GradeSubmissionDto
{
    public int Score { get; set; }
    public string Feedback { get; set; }
}
