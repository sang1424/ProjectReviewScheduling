using Microsoft.AspNetCore.Identity;
using ProjectReviewScheduling.Domain.Enums;

namespace ProjectReviewScheduling.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Lecturer? Lecturer { get; set; }
    public Student? Student { get; set; }
}
