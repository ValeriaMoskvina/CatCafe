namespace CatCafe.CatsBrain.Domain.Enums;

/// <summary>
/// Фаза координации парного взаимодействия (бой, ласка) между двумя котами.
/// </summary>
public enum RendezvousState
{
    /// <summary>
    /// Автономное поведение, кот не участвует в парном взаимодействии.
    /// </summary>
    None = 0,

    /// <summary>
    /// Кот движется к согласованной точке встречи с партнером.
    /// </summary>
    MovingToRendezvous = 1,

    /// <summary>
    /// Оба кота достигли точки встречи и физически взаимодействуют (ласка / драка).
    /// </summary>
    InEngagement = 2
}
