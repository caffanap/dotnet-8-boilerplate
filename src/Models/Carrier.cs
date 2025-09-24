using System.ComponentModel.DataAnnotations;

namespace Contact.Models;

public class Carrier
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(100)]
    public string CompanyName { get; set; } = string.Empty;
    
    [Required]
    [StringLength(100)]
    public string Position { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    [Required]
    public DateTime StartDate { get; set; }
    
    public DateTime? EndDate { get; set; }
    
    // Calculated property for duration
    public int DurationInDays => EndDate.HasValue 
        ? (EndDate.Value - StartDate).Days 
        : (DateTime.Now - StartDate).Days;
    
    public bool IsCurrentJob => !EndDate.HasValue;
    
    // Foreign key
    [Required]
    public int UserId { get; set; }
    
    // Navigation property
    public User User { get; set; } = null!;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}