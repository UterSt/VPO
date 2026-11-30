namespace Wordition.Application.DTO.Decks;

public class DeckResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public int CountCardsLearning { get; set; }
    public int CountCardsReview { get; set; }
    public int CountCardsRelearning { get; set; }
    public int CountAllCards { get; set; }
}