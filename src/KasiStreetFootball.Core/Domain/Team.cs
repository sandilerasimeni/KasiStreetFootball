using System.ComponentModel.DataAnnotations;

namespace KasiStreetFootball.Core.Domain;

public sealed class Team : BaseEntity
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(5, MinimumLength = 2)]
    public string ShortName { get; set; } = string.Empty;

    public ICollection<Player> Players { get; set; } = new List<Player>();
    public ICollection<Match> HomeMatches { get; set; } = new List<Match>();
    public ICollection<Match> AwayMatches { get; set; } = new List<Match>();
}
