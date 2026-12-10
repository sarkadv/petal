namespace Petal;

/// <summary>How a day in the shop went (GAMEPLAY.md §6), kept for the day-over screen.</summary>
public readonly record struct DayResult(int Day, int CustomersServed, int Earned);
