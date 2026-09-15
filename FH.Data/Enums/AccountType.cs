namespace FH.Data.Enums;

public enum AccountType
{
    /// <summary>Account is a standard debit account. Snapshots ask for balance</summary>
    Debit = 1,
    
    /// <summary>Account is a savings account. Snapshots ask for balance</summary>
    Savings = 2,
    
    /// <summary>Account is a credit card. Snapshots ask for the payment amount made</summary>
    Credit = 3
}

public enum SnapshotType
{
    Account = 1,
    Credit = 2
}

public static class AccountTypeExtensions
{
    public static bool IsCredit(this AccountType accountType) 
        => accountType == AccountType.Credit;
    
    public static bool IsAccount(this AccountType accountType) 
        => accountType is AccountType.Debit or AccountType.Savings;

    /// <summary>
    /// Whether the figure can go below zero. A current account can be overdrawn, but savings and what is owed on a card
    /// cannot.
    /// </summary>
    public static bool CanFallBelowZero(this AccountType accountType)
        => accountType == AccountType.Debit;
}