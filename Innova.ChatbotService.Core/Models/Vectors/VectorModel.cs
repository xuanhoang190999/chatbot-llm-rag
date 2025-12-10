namespace Innova.ChatbotService.Core.Models.Vectors;

public record VecPoint(string Id, float[] Vector, string Text, string? Source);
public record VecHit(string Id, float Score, string Text, string? Source);

