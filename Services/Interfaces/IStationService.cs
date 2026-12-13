using ProjektReklamelyd.Models;

namespace ProjektReklamelyd.Services.Interfaces
{
    public interface IStationService
    {
        List<Station> GetAllStations();
        List<Musikgenre> GetAllMusikgenrer();
        List<Emne> GetAllEmner();

        string ValidateStation(Station station);
        void SaveStation(Station station);
        void DeleteStation(int stationId);
    }
}
