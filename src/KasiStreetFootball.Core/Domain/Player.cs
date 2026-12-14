using System.ComponentModel.DataAnnotations;

namespace KasiStreetFootball.Core.Domain;

public sealed class Player : BaseEntity
{
    [Required, StringLength(60, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(60, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(30, MinimumLength = 1)]
    public string Position { get; set; } = string.Empty;

    [Range(1, 99)]
    public int JerseyNumber { get; set; }

    [Range(0, int.MaxValue)]
    public int Goals { get; set; }

    public Guid TeamId { get; set; }
    public Team Team { get; set; } = null!;
}
