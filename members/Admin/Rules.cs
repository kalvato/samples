namespace Members.Admin;

/// <summary>The names of the policies. Program.cs says which roles they stand for.</summary>
public static class Rules
{
    /// <summary>May open the panel.</summary>
    public const string Staff = "Staff";

    /// <summary>Sees and changes everybody, with pay and private notes.</summary>
    public const string Office = "Office";

    /// <summary>Invites people to the panel, and gives them roles.</summary>
    public const string Accounts = "Accounts";
}
