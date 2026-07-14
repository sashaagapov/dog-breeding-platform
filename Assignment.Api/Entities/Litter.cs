namespace Assignment.Api.Entities;

public class Litter
{
    public int Id { get; set; }

    public int BreederId { get; set; }

    public LitterStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
}
