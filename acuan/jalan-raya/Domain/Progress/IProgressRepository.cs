namespace Acuan.Domain.Progress
{
    public interface IProgressRepository
    {
        PlayerProgress Load();
        void Save(PlayerProgress progress);
    }
}
