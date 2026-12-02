namespace MentorDesk.Domain.Entities;

public class CardProgress
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid StudentId { get; set; }
    public Student? Student { get; set; }

    public Guid CardId { get; set; }
    public Card? Card { get; set; }

    public int LastScore { get; set; }
    public TimeSpan CurrentInterval { get; set; }
    public DateTimeOffset NextReviewAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
