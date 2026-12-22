namespace Fantasy.Mobile.Core.Models;

// Copias mínimas de lo que devuelve el API. Los campos que la app no usa no se declaran.

public enum UserType
{
    Admin,
    User
}

public sealed class Country
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Image { get; set; }
}

public sealed class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Image { get; set; }
    public bool IsActive { get; set; }
}

public sealed class User
{
    public string Id { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Photo { get; set; }
    public UserType UserType { get; set; }
    public int CountryId { get; set; }
    public Country? Country { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}

public sealed class Group
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AdminId { get; set; } = string.Empty;
    public User? Admin { get; set; }
    public int TournamentId { get; set; }
    public Tournament? Tournament { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Image { get; set; }
    public bool IsActive { get; set; }
    public string? Remarks { get; set; }
    public int MembersCount { get; set; }
}

public sealed class UserGroup
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public int GroupId { get; set; }
    public bool IsActive { get; set; }
}

public sealed class Match
{
    public int Id { get; set; }
    public int TournamentId { get; set; }

    /// <summary>UTC. El API la envía sin zona; para mostrarla, usar <see cref="LocalDate"/>.</summary>
    public DateTime Date { get; set; }

    public bool IsActive { get; set; }
    public bool IsClosed { get; set; }
    public int LocalId { get; set; }
    public Team? Local { get; set; }
    public int VisitorId { get; set; }
    public Team? Visitor { get; set; }
    public int? GoalsLocal { get; set; }
    public int? GoalsVisitor { get; set; }

    public bool HasResult => IsClosed || GoalsLocal is not null || GoalsVisitor is not null;

    public DateTime LocalDate => DateTime.SpecifyKind(Date, DateTimeKind.Utc).ToLocalTime();
}

public sealed class Prediction
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public int GroupId { get; set; }
    public int MatchId { get; set; }
    public Match? Match { get; set; }
    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public int? GoalsLocal { get; set; }
    public int? GoalsVisitor { get; set; }
    public int? Points { get; set; }
}

public sealed class Position
{
    public User? User { get; set; }
    public int Points { get; set; }
}

public sealed class TokenResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime Expiration { get; set; }
}
