using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class APIFields
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string JsonKey { get; set; }

    [Required]
    [MaxLength(255)]
    public string FriendlyName { get; set; }

    [MaxLength(255)]
    public string CustomJsonKey { get; set; }

    public int Order { get; set; }
}
