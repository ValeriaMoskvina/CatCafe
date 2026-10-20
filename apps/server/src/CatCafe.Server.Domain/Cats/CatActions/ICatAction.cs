namespace CatCafe.Server.Domain.CatActions;

public interface ICatAction
{
    void Start();
    void Update();
    void Cancel();
    bool IsFinished();
}
