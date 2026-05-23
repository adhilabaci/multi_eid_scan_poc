using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class PostingResultLogs
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string PostedEndpoint { get; set; }

    [Required]
    public string PostedData { get; set; }

    [Required]
    public DateTime PostedTime { get; set; } = DateTime.UtcNow;

    [Required]
    public bool ResponseStatus { get; set; }

    public string ServerResponse { get; set; }
}