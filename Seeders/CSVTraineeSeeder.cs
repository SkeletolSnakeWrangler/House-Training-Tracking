using CsvHelper;
using CsvHelper.Configuration;
using house_training_tracking.Data;
using house_training_tracking.Models;
using System.Globalization;

namespace house_training_tracking.Seeders
{
    public class CsvTraineeSeeder
    {
        private readonly TrainingDbContext _context;

        public CsvTraineeSeeder(TrainingDbContext context)
        {
            _context = context;
        }

        public void SeedFromCsv(string filePath)
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,
                MissingFieldFound = null
            };

            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, config);

            var records = csv.GetRecords<TraineeCsvRecord>().ToList();

            foreach (var record in records)
            {
                if (!_context.Trainees.Any(t => t.Id == record.ID))
                {
                    _context.Trainees.Add(new Trainee
                    {
                        Id = record.ID,
                        UserName = record.UserName,
                        Email = record.Email,
                        IsEnrolled = false
                    });
                }
            }

            _context.SaveChanges();
        }
    }

    public class TraineeCsvRecord
    {
        public int ID { get; set; }
        public string Email { get; set; }
        public string UserName { get; set; }
    }
}
