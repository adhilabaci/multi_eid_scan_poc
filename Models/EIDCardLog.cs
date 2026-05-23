using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

public class EIDCardLog
{
    [Key]
    public int Id { get; set; } // Primary Key

    [Required]
    public int EIDCardId { get; set; } // Foreign Key

    [ForeignKey("EIDCardId")]
    public EIDCard EIDCard { get; set; } // Navigation Property

    [Required]
    public DateTime InsertedAt { get; set; } = DateTime.UtcNow; // Auto-set timestamp
}
