namespace CatCafeAPI;

public interface IAction
{
    void Start();
    void Update();
    void Cancel();
    bool IsFinished();
}