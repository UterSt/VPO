namespace Wordition.Domain.Entities;

public class Deck
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; }
    public List<WorditionCard> Cards { get; set; } = new();
}