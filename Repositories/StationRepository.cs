using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ProjektReklamelyd.Models;
using ProjektReklamelyd.Repositories.Interfaces;

namespace ProjektReklamelyd.Repositories
{
    // Henter og gemmer stationer i databasen (tabellerne Station, StationMusikgenre og StationEmne)
    public class StationRepository : IStationRepository
    {
        private readonly string _connectionString;

        public StationRepository()
        {
            // Connection string hentes fra appsettings.json
            IConfigurationRoot config = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
            _connectionString = config.GetConnectionString("DefaultConnection") ?? "";
        }

        public List<Station> GetAll()
        {
            List<Station> stationer = new List<Station>();
            string query = "SELECT StationId, Navn, ReklameHvert, TaleindslagHvert, IngenGentagelse " +
                           "FROM Station ORDER BY Navn";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Station station = new Station();
                        station.StationId = (int)reader["StationId"];
                        station.Navn = (string)reader["Navn"];
                        station.ReklameHvert = (int)reader["ReklameHvert"];
                        station.TaleindslagHvert = (int)reader["TaleindslagHvert"];
                        station.IngenGentagelse = (int)reader["IngenGentagelse"];
                        stationer.Add(station);
                    }
                }
            }

            foreach (Station station in stationer)
            {
                station.Genrer = HentGenrer(station.StationId);
                station.Emner = HentEmner(station.StationId);
            }

            return stationer;
        }

        public void Add(Station station)
        {
            // OUTPUT INSERTED.StationId giver os det nye id, som databasen har lavet
            string query = "INSERT INTO Station (Navn, ReklameHvert, TaleindslagHvert, IngenGentagelse) " +
                           "OUTPUT INSERTED.StationId " +
                           "VALUES (@Navn, @ReklameHvert, @TaleindslagHvert, @IngenGentagelse)";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                TilfoejParametre(command, station);
                connection.Open();
                station.StationId = Convert.ToInt32(command.ExecuteScalar());
            }

            GemKategorier(station);
        }

        public void Update(Station station)
        {
            string query = "UPDATE Station SET Navn = @Navn, ReklameHvert = @ReklameHvert, " +
                           "TaleindslagHvert = @TaleindslagHvert, IngenGentagelse = @IngenGentagelse " +
                           "WHERE StationId = @StationId";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                TilfoejParametre(command, station);
                command.Parameters.AddWithValue("@StationId", station.StationId);
                connection.Open();
                command.ExecuteNonQuery();
            }

            GemKategorier(station);
        }

        public void Delete(int stationId)
        {
            // Genrerne og emnerne slettes først - ellers må vi ikke slette stationen (fremmednøgle)
            string query = "DELETE FROM StationMusikgenre WHERE StationId = @StationId; " +
                           "DELETE FROM StationEmne WHERE StationId = @StationId; " +
                           "DELETE FROM Station WHERE StationId = @StationId";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@StationId", stationId);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        // Henter de genrer, som stationen bruger
        private List<Musikgenre> HentGenrer(int stationId)
        {
            List<Musikgenre> genrer = new List<Musikgenre>();
            string query = "SELECT Musikgenre.MusikgenreId, Musikgenre.Navn FROM StationMusikgenre " +
                           "JOIN Musikgenre ON StationMusikgenre.MusikgenreId = Musikgenre.MusikgenreId " +
                           "WHERE StationMusikgenre.StationId = @StationId " +
                           "ORDER BY Musikgenre.Navn";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@StationId", stationId);
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Musikgenre genre = new Musikgenre();
                        genre.MusikgenreId = (int)reader["MusikgenreId"];
                        genre.Navn = (string)reader["Navn"];
                        genrer.Add(genre);
                    }
                }
            }

            return genrer;
        }

        // Henter de emner, som stationen bruger
        private List<Emne> HentEmner(int stationId)
        {
            List<Emne> emner = new List<Emne>();
            string query = "SELECT Emne.EmneId, Emne.Navn FROM StationEmne " +
                           "JOIN Emne ON StationEmne.EmneId = Emne.EmneId " +
                           "WHERE StationEmne.StationId = @StationId " +
                           "ORDER BY Emne.Navn";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@StationId", stationId);
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Emne emne = new Emne();
                        emne.EmneId = (int)reader["EmneId"];
                        emne.Navn = (string)reader["Navn"];
                        emner.Add(emne);
                    }
                }
            }

            return emner;
        }

        // Gemmer hvilke genrer og emner stationen bruger (tabellerne StationMusikgenre og StationEmne)
        private void GemKategorier(Station station)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                // Først slettes de gamle valg (vigtigt, når en station bliver redigeret)
                SqlCommand sletCommand = new SqlCommand(
                    "DELETE FROM StationMusikgenre WHERE StationId = @StationId; " +
                    "DELETE FROM StationEmne WHERE StationId = @StationId", connection);
                sletCommand.Parameters.AddWithValue("@StationId", station.StationId);
                sletCommand.ExecuteNonQuery();

                foreach (Musikgenre genre in station.Genrer)
                {
                    SqlCommand command = new SqlCommand(
                        "INSERT INTO StationMusikgenre (StationId, MusikgenreId) VALUES (@StationId, @MusikgenreId)", connection);
                    command.Parameters.AddWithValue("@StationId", station.StationId);
                    command.Parameters.AddWithValue("@MusikgenreId", genre.MusikgenreId);
                    command.ExecuteNonQuery();
                }

                foreach (Emne emne in station.Emner)
                {
                    SqlCommand command = new SqlCommand(
                        "INSERT INTO StationEmne (StationId, EmneId) VALUES (@StationId, @EmneId)", connection);
                    command.Parameters.AddWithValue("@StationId", station.StationId);
                    command.Parameters.AddWithValue("@EmneId", emne.EmneId);
                    command.ExecuteNonQuery();
                }
            }
        }

        // Parametrene som både Add og Update bruger
        private void TilfoejParametre(SqlCommand command, Station station)
        {
            command.Parameters.AddWithValue("@Navn", station.Navn);
            command.Parameters.AddWithValue("@ReklameHvert", station.ReklameHvert);
            command.Parameters.AddWithValue("@TaleindslagHvert", station.TaleindslagHvert);
            command.Parameters.AddWithValue("@IngenGentagelse", station.IngenGentagelse);
        }
    }
}
