using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Models;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;
    public CoursesController(UniversityTasksDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetCourses(bool activeOnly = true)
    {
        var q = _context.Courses.AsNoTracking();
        if (activeOnly) q = q.Where(c => c.IsActive);
        
        var res = await q.Select(c => new CourseDto {
            CourseId = c.CourseId, Code = c.Code, Name = c.Name, Credits = c.Credits, AssignmentCount = c.Assignments.Count
        }).ToListAsync();
        return Ok(res);
    }

    [HttpGet("{idCourse}/assignments")]
    public async Task<IActionResult> GetAssignments(int idCourse, bool publishedOnly = true)
    {
        if (!await _context.Courses.AnyAsync(c => c.CourseId == idCourse)) return NotFound();

        var q = _context.Assignments.AsNoTracking().Where(a => a.CourseId == idCourse);
        if (publishedOnly) q = q.Where(a => a.IsPublished);

        var res = await q.Select(a => new AssignmentDto {
            AssignmentId = a.AssignmentId, Title = a.Title, DueDate = a.DueDate, MaxPoints = a.MaxPoints, IsPublished = a.IsPublished, SubmissionCount = a.Submissions.Count
        }).ToListAsync();
        return Ok(res);
    }
}

[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;
    public StudentsController(UniversityTasksDbContext context) => _context = context;

    [HttpGet("{idStudent}/dashboard")]
    public async Task<IActionResult> GetDashboard(int idStudent)
    {
        var s = await _context.Students.AsNoTracking()
            .Include(x => x.Enrollments).ThenInclude(e => e.Course)
            .Include(x => x.Submissions).ThenInclude(sub => sub.Assignment)
            .FirstOrDefaultAsync(x => x.StudentId == idStudent);
        
        if (s == null) return NotFound();

        return Ok(new StudentDashboardDto {
            StudentId = s.StudentId, IndexNumber = s.IndexNumber, FullName = s.FullName, IsActive = s.IsActive,
            Enrollments = s.Enrollments.Select(e => e.Course.Name).ToList(),
            Submissions = s.Submissions.Select(sub => new SubmissionDto {
                SubmissionId = sub.SubmissionId, Student = s.FullName, Assignment = sub.Assignment.Title, RepositoryUrl = sub.RepositoryUrl, Status = sub.Status, Score = sub.Score, Feedback = sub.Feedback
            }).ToList()
        });
    }
}

[ApiController]
[Route("api/[controller]")]
public class SubmissionsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;
    public SubmissionsController(UniversityTasksDbContext context) => _context = context;

    [HttpPost]
    public async Task<IActionResult> Create(CreateSubmissionDto dto)
    {
        var student = await _context.Students.FindAsync(dto.StudentId);
        if (student == null || !student.IsActive) return BadRequest("Bad student");
        var assignment = await _context.Assignments.FindAsync(dto.AssignmentId);
        if (assignment == null || !assignment.IsPublished) return BadRequest("Bad assignment");
        var enrolled = await _context.Enrollments.AnyAsync(e => e.StudentId == dto.StudentId && e.CourseId == assignment.CourseId && (e.Status == "Active" || e.Status == "Completed"));
        if (!enrolled) return BadRequest("Not enrolled");
        if (await _context.Submissions.AnyAsync(s => s.StudentId == dto.StudentId && s.AssignmentId == dto.AssignmentId)) return BadRequest("Already submitted");
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl) || !dto.RepositoryUrl.StartsWith("https://")) return BadRequest("Bad URL");

        var sub = new Submission {
            AssignmentId = dto.AssignmentId, StudentId = dto.StudentId, RepositoryUrl = dto.RepositoryUrl, SubmittedAt = DateTime.Now,
            Status = assignment.IsOverdue(DateTime.Now) ? "Late" : "Submitted"
        };
        _context.Submissions.Add(sub);
        await _context.SaveChangesAsync();
        return Created("", sub.SubmissionId);
    }

    [HttpPut("{idSubmission}/grade")]
    public async Task<IActionResult> Grade(int idSubmission, GradeSubmissionDto dto)
    {
        var sub = await _context.Submissions.Include(s => s.Assignment).FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);
        if (sub == null) return NotFound();
        if (dto.Score < 0 || dto.Score > sub.Assignment.MaxPoints) return BadRequest("Bad score");
        
        sub.Score = dto.Score;
        sub.Feedback = dto.Feedback;
        sub.Status = "Graded";
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{idSubmission}")]
    public async Task<IActionResult> Delete(int idSubmission)
    {
        var sub = await _context.Submissions.FindAsync(idSubmission);
        if (sub == null) return NotFound();
        if (sub.Status == "Graded") return BadRequest("Graded");
        
        _context.Submissions.Remove(sub);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
