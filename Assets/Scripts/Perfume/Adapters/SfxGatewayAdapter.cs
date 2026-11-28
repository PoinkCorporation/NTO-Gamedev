public sealed class SfxGatewayAdapter : ISfxGateway
{
    readonly SfxPlayer sfx;

    public SfxGatewayAdapter(SfxPlayer sfx)
    {
        this.sfx = sfx;
    }

    public void PlayPour() => sfx?.PlayPour();
    public void PlayRemove() => sfx?.PlayRemove();
    public void PlayMoney() => sfx?.PlayMoney();
}
