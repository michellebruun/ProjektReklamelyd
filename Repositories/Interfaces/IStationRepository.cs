using ProjektReklamelyd.Models;

namespace ProjektReklamelyd.Repositories.Interfaces
{
    public interface IStationRepository
    {
        List<Station> GetAll();
        void Add(Station station);
        void Update(Station station);
        void Delete(int stationId);
    }
}
