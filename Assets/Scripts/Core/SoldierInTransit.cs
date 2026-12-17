namespace Game.Core
{
    /// <summary>Yo'lda ketayotgan askar (harakat keyingi bosqichda qo'shiladi).</summary>
    public sealed class SoldierInTransit
    {
        public int OwnerId;
        public int FromId;
        public int ToId;
        public int ElapsedTicks;
        public int TotalTicks;
    }
}
