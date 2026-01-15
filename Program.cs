using house_training_tracking.Data;
using house_training_tracking.Models;
using house_training_tracking.Seeders;
using house_training_tracking.Services;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddAuthorization();
builder.Services.AddAuthentication();
builder.Services.AddControllers();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddScoped<EmailService>();


builder.Services.AddDbContext<TrainingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();
    context.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

}

if (app.Environment.IsDevelopment() && args.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();

    var csvPath = Path.Combine(Directory.GetCurrentDirectory(), "Data/forTrainingApp.csv");
    if (File.Exists(csvPath))
    {
        var seeder = new CsvTraineeSeeder(context);
        seeder.SeedFromCsv(csvPath);
    }
    else
    {
        context.Trainings.AddRange(
            new Training
            {
                Id = 1,
                Name = "MANDATORY:Staff Policy & Resource Guide",
                Description = "Active Aggressor, No Harassment, Discrimination, and SPRG Video",
                StartDateTime = new DateTime(2025, 7, 1),
                EndDateTime = new DateTime(2025, 7, 1)
            },
            new Training
            {
                Id = 2,
                Name = "MANDATORY:In-District Day",
                Description = "In-District Day training session",
                StartDateTime = new DateTime(2025, 7, 1),
                EndDateTime = new DateTime(2025, 7, 1)
            },
            new Training
            {
                Id = 3,
                Name = "MANDATORY:Meet the Constituents",
                Description = "Improving generational understanding for better serving Ohioans",
                StartDateTime = new DateTime(2025, 7, 17),
                EndDateTime = new DateTime(2025, 7, 17)
            },
            new Training
            {
                Id = 4,
                Name = "NCSL:Personal Productivity",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 21),
                EndDateTime = new DateTime(2025, 7, 21)
            },
            new Training
            {
                Id = 5,
                Name = "NCSL:Presentation Skills",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 21),
                EndDateTime = new DateTime(2025, 7, 21)
            },
            new Training
            {
                Id = 6,
                Name = "NCSL: Management Mini Video",
                Description = "Two Ears, One Mouth: Listening as a Manager",
                StartDateTime = new DateTime(2025, 7, 1),
                EndDateTime = new DateTime(2025, 7, 1)
            },
            new Training
            {
                Id = 7,
                Name = "'Power-Mapping' the District & Best Practices Presentation from Current Legislative Aides",
                Description = "With Representatives Oelslager and Jarrells",
                StartDateTime = new DateTime(2025, 7, 1),
                EndDateTime = new DateTime(2025, 7, 1)
            },
            new Training
            {
                Id = 8,
                Name = "How to get from here to there: A panel discussion with current members who are former Legislative Aides",
                Description = "With Representatives Lear, Craig, Jarrells, & Glassburn",
                StartDateTime = new DateTime(2025, 7, 1),
                EndDateTime = new DateTime(2025, 7, 1)
            },
            new Training
            {
                Id = 9,
                Name = "Ohio Access to Justice Foundation Lunch & Learn",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 8, 7),
                EndDateTime = new DateTime(2025, 8, 7)
            },
            new Training
            {
                Id = 10,
                Name = "Legislative Service Commision Trivia",
                Description = "With LSC Staff",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 11,
                Name = "Department of Children & Youth Virtual Reality Training",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 12,
                Name = "Trip with the OH Attorney General's Office",
                Description = "to OPATA & BCI & Virtual Reality Training",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 13,
                Name = "Ohio Department of Developmental Disabilities & the Treasurer's Office",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 14,
                Name = "CPR & Defibrillator Certification",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 15,
                Name = "Ohio's Department of Jobs & Family Services",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 8, 7),
                EndDateTime = new DateTime(2025, 8, 7)
            },
            new Training
            {
                Id = 16,
                Name = "A conversation on leadership & public service",
                Description = "with Lieutenant Govenor Jim Tressel",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 17,
                Name = "Meyers Briggs Psychological Type Indicator Course",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 15),
                EndDateTime = new DateTime(2025, 7, 15)
            },
            new Training
            {
                Id = 18,
                Name = "Ohio Department of Taxation",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 3),
                EndDateTime = new DateTime(2025, 7, 3)
            },
            new Training
            {
                Id = 19,
                Name = "QPR Training",
                Description = "N/A",
                StartDateTime = new DateTime(2025, 7, 29),
                EndDateTime = new DateTime(2025, 7, 29)
            },
            new Training
            {
                Id = 20,
                Name = "University of Akron Ray C. Bliss Public Plicy Institute's Certificate Course in Civility & Deliberation",
                Description = "with Lieutenant Govenor Jim Tressel",
                StartDateTime = new DateTime(2025, 7, 12),
                EndDateTime = new DateTime(2025, 7, 12)
            }
        );
        context.SaveChanges();
    }
    return;
}

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();
app.MapControllers();
app.UseSession();

app.Run();
