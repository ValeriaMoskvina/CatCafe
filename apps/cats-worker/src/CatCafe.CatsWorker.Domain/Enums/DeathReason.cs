namespace CatCafe.CatsWorker.Domain.Enums;

/// <summary>
/// Причина смерти кота.
/// </summary>
public enum DeathReason
{
    /// <summary>
    /// Смерть от истощения (Hunger достигло 100% и здоровье упало до 0).
    /// </summary>
    Starvation = 0,

    /// <summary>
    /// Смерть от тоски / депрессии (Happiness упало до 0% и здоровье истощилось).
    /// </summary>
    Depression = 1,

    /// <summary>
    /// Смерть от повреждений в драках с другими котами.
    /// </summary>
    Injuries = 2
}
