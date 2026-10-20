using CatCafe.Server.Domain.ValueObjects;

namespace CatCafe.Server.Domain.CatActions;

public class WalkCatAction : ICatAction
{
    public Position TargetPosition;
    public int Speed;
    
    public void Start()
    {
        throw new System.NotImplementedException();
    }

    public void Update()
    {
        throw new System.NotImplementedException();
    }

    public void Cancel()
    {
        throw new System.NotImplementedException();
    }

    public bool IsFinished()
    {
        throw new System.NotImplementedException();
    }
}
