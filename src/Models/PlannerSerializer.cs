using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
namespace Weekly_Planner.Models
{
    /// <summary>
    /// Provides JSON-based persistence for weekly planner data.
    /// </summary>
    public static class PlannerSerializer
    {

        private static readonly JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        /// <summary>
        /// Imports weekly planner data from a JSON file.
        /// </summary>
        /// <param name="path">The full path of the JSON file.</param>
        /// <returns>An array of planner days, or <see langword="null"/> when the path is invalid or the file does not exist.</returns>


        public static PlannerDay[] Import(string path)
        {
            // 1. Read file
            string json = File.ReadAllText(path);

            // 2. Handle completely empty file
            if (json.Length == 0)
                return Array.Empty<PlannerDay>();


            // 3. Deserialize
            PlannerDay[]? days =
                JsonSerializer.Deserialize<PlannerDay[]>(json, options);

            if (days is null)
                throw new NullReferenceException();

            Validate(days);

            // 4. Ensure successful deserialization
            return days;
        }


        /// <summary>
        /// Exports weekly planner data to a JSON file.
        /// </summary>
        /// <param name="path">The full destination file path.</param>
        /// <param name="days">The planner days to serialize.</param>
        /// <returns><see langword="true"/> when the file is written successfully; otherwise, <see langword="false"/>.</returns>
        public static bool Export(string path , PlannerDay[] days)
        {
            if (string.IsNullOrWhiteSpace(path) || days is null)
                return false;

            var directory = Path.GetDirectoryName(path);

            if (string.IsNullOrWhiteSpace(directory))
                return false;

            Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(days,options);

            File.WriteAllText(path,json);
            
            return true;
        }

        private static void Validate(PlannerDay[] days)
        {
            var usedDays = new HashSet<DayName>();

            foreach(var day in days)
            {
                if(day is null)
                    throw new JsonException();

                if (!Enum.IsDefined<DayName>(day.DayName))
                    throw new JsonException("Dayname value is invalid .");

                if(!usedDays.Add(day.DayName))
                    throw new JsonException($"There's a duplicate is the days .");         

                //day.ActivitiesList =  day.ActivitiesList?.Where(activity => activity is not null).ToList() ?? new();

                if(day.ActivitiesList is null)
                {
                    day.ActivitiesList = new();
                    continue;
                }

                int size = day.ActivitiesList.Count;

                for (int i = 0; i < size; i++)
                {
                    var activity = day.ActivitiesList[i];
                    if (activity is null)
                    {
                        (activity, day.ActivitiesList[size - 1]) = (day.ActivitiesList[size - 1] , activity);
                        day.ActivitiesList.RemoveAt(size--);
                        continue;
                    }
                    if (activity.Duration < 0)
                        activity.Duration = 0;

                    if (activity.Duration > 1440)
                        throw new JsonException("The total duration of the activities of that day is greater than 1440 min (24 hours) .");
                }

                if (day.ActivitiesList.Sum(activity =>(long)activity.Duration) > 1440)
                    throw new JsonException("The total duration of the activities of that day is greater than 1440 min (24 hours) .");
            
                
            }
       
        }
      
    }
}
