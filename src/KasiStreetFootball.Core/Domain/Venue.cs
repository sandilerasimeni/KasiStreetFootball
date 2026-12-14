using System.ComponentModel.DataAnnotations;

namespace KasiStreetFootball.Core.Domain;

public sealed class Venue : BaseEntity
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int Capacity { get; set; }

    public ICollection<Match> Matches { get; set; } = new List<Match>();
}
