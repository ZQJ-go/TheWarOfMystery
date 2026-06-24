using System.Collections;
using CampSystem;
using Unity.VisualScripting;

public class GameViewModel: ModelBase<GameViewModel>
{
    public Camp camp;
    public GameViewModel()
    {
        camp = CampDb.Instance.playerCamp;
        camp.OnChanged += OnCampChanged;
    }

    public void Dispose()
    {
        if (camp != null)
        {
            camp.OnChanged -= OnCampChanged;
        }
    }

    public void OnCampChanged()
    {
        Update();
    }

}