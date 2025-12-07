using System.ComponentModel.DataAnnotations;

namespace BlitzDeutsch.Web.Models;

public class WordEntry
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string German { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Pronunciation { get; set; } = string.Empty;

    [Required]
    [MaxLength(400)]
    public string English { get; set; } = string.Empty;
}


