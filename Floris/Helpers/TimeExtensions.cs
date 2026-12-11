using System.Globalization;

namespace Floris.Helpers
{
    /// <summary>Расширения для вывода времени.</summary>
    public static class TimeExtensions
    {
        /// <summary>Форматирует время суток как «10:00».</summary>
        /// <param name="time">Время суток.</param>
        /// <returns>Строка «чч:мм».</returns>
        public static string ToTimeText(this TimeSpan time)
        {
            return time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
        }
    }
}
