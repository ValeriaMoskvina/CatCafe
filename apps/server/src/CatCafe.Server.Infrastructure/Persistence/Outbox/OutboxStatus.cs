namespace CatCafe.Server.Infrastructure.Persistence.Outbox;

public enum OutboxStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    DeadLetter = 4
}
