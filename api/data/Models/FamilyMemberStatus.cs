namespace api.Data.Models;

/// <summary>Om workeren henter data for medlemmet. Gemmes som tekst.</summary>
public enum FamilyMemberStatus
{
    /// <summary>Login virker, og data hentes.</summary>
    Active,

    /// <summary>Login er afvist eller kontoen låst. Der hentes ikke data, før login virker igen.</summary>
    Passive
}
