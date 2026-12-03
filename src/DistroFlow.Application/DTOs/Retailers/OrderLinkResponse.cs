namespace DistroFlow.Application.DTOs.Retailers;

// Shown once: only the hash is stored, so the link can't be looked up again later.
public class OrderLinkResponse
{
    public string Url { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
