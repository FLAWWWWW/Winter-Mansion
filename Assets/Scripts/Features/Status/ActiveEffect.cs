[System.Serializable]
public class ActiveEffect
{
    public StatusEffectData data;

    public int roundsLeft;

    [System.NonSerialized] public EntityController target;
    [System.NonSerialized] public EntityController source;

    public ActiveEffect(
        StatusEffectData data,
        EntityController target,
        EntityController source)
    {
        this.data = data;
        this.target = target;
        this.source = source;

        roundsLeft = data.durationRounds;
    }

    public void AddRounds()
    {
        roundsLeft = data.durationRounds;
    }

    public void DropRounds()
    {
        roundsLeft--;
    }

    public bool CanBeRemoved()
    {
        return data.dispellable;
    }
}
