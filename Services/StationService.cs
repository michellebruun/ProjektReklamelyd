using ProjektReklamelyd.Models;
using ProjektReklamelyd.Repositories;
using ProjektReklamelyd.Repositories.Interfaces;
using ProjektReklamelyd.Services.Interfaces;

namespace ProjektReklamelyd.Services
{
    // Servicen holder reglerne for funktion 2 og bruger repositories til at snakke med databasen
    public class StationService : IStationService
    {
        private IStationRepository _stationRepository;
        private IMusikgenreRepository _musikgenreRepository;
        private IEmneRepository _emneRepository;

        public StationService()
        {
            _stationRepository = new StationRepository();
            _musikgenreRepository = new MusikgenreRepository();
            _emneRepository = new EmneRepository();
        }

        public List<Station> GetAllStations()
        {
            return _stationRepository.GetAll();
        }

        public List<Musikgenre> GetAllMusikgenrer()
        {
            return _musikgenreRepository.GetAll();
        }

        public List<Emne> GetAllEmner()
        {
            return _emneRepository.GetAll();
        }

        // Tjekker reglerne, før en station gemmes.
        // Returnerer en fejlbesked - eller en tom tekst ("") hvis alt er i orden.
        public string ValidateStation(Station station)
        {
            if (station.Navn == "")
            {
                return "Skriv et navn til stationen.";
            }
            if (station.Genrer.Count == 0)
            {
                return "Vælg mindst én musikgenre. Ellers har stationen ingen musik at spille.";
            }

            // Reklamer og taleindslag bliver valgt ud fra deres emner
            if ((station.ReklameHvert > 0 || station.TaleindslagHvert > 0) && station.Emner.Count == 0)
            {
                return "Vælg mindst ét emne, hvis stationen skal spille reklamer eller taleindslag.";
            }

            foreach (Station andenStation in _stationRepository.GetAll())
            {
                if (andenStation.StationId != station.StationId &&
                    andenStation.Navn.ToLower() == station.Navn.ToLower())
                {
                    return "Der findes allerede en station, der hedder \"" + andenStation.Navn + "\".";
                }
            }

            return "";
        }

        public void SaveStation(Station station)
        {
            // Negative tal bliver regnet som 0 (aldrig)
            station.ReklameHvert = Math.Max(0, station.ReklameHvert);
            station.TaleindslagHvert = Math.Max(0, station.TaleindslagHvert);
            station.IngenGentagelse = Math.Max(0, station.IngenGentagelse);

            if (station.StationId == 0)
            {
                _stationRepository.Add(station);
            }
            else
            {
                _stationRepository.Update(station);
            }
        }

        public void DeleteStation(int stationId)
        {
            _stationRepository.Delete(stationId);
        }
    }
}
