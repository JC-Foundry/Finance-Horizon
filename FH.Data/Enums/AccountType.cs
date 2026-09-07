namespace FH.Data.Enums;

public enum AccountType
{
    /// <summary>Account is a standard debit account. Snapshots ask for balance</summary>
    Debit,
    
    /// <summary>Account is a savings account. Snapshots ask for balance</summary>
    Savings,
    
    /// <summary>Account is a credit card. Snapshots ask for the payment amount made</summary>
    Credit
}