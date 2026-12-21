namespace WiseClothes.Domain;

/// <summary>Purpose of a single-use emailed action token.</summary>
public enum UserActionPurpose
{
    /// <summary>Confirm ownership of the account email.</summary>
    EmailVerification,

    /// <summary>Choose a new password after "forgot password".</summary>
    PasswordReset,
}
