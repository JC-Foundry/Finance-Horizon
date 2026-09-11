using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Finance_Horizon.Models.InputModels;

public class SnapshotInputModel
{
    // The page labels this for the account on screen, a balance or the amount to clear a card, so the
    // message avoids naming either.
    [Required(ErrorMessage = "Enter an amount.")]
    [DisplayName("Amount")]
    public decimal? Amount { get; set; }

    [MaxLength(10240)]
    [DisplayName("Note (optional)")]
    public string? Note { get; set; }
}
