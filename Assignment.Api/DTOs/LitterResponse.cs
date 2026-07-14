namespace Assignment.Api.DTOs;

public class LitterResponse
{
    public int Id { get; set; }

    public int BreederId { get; set; }

    public required string Status { get; set; }

    public DateTime CreatedAt { get; set; }
}
