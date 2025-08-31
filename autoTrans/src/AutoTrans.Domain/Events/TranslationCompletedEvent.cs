using AutoTrans.Domain.Entities;

namespace AutoTrans.Domain.Events;

/// <summary>
/// Domain event raised when translation is completed
/// Lightweight event for loose coupling
/// </summary>
public record TranslationCompletedEvent
{
    public TranslationRequest Request { get; init; } = null!;
    public TranslationResult Result { get; init; } = null!;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    
    public static TranslationCompletedEvent Create(TranslationRequest request, TranslationResult result)
    {
        return new TranslationCompletedEvent
        {
            Request = request,
            Result = result
        };
    }
}
