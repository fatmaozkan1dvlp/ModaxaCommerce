using System.ComponentModel.DataAnnotations;

namespace Modaxa.Application.DTOs.Marketplace;

public sealed class ReconcileListingRequestDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string RemoteProductId { get; set; } = string.Empty;
}
