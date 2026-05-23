using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class AutoFillFields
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

    public int Order { get; set; }
}
