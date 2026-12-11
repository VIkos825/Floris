namespace Floris.Helpers
{
    /// <summary>Работа с местным временем магазина (часовой пояс города).</summary>
    public static class StoreTime
    {
        /// <summary>Возвращает текущее местное время для часового пояса города.</summary>
        /// <param name="timezoneId">Идентификатор часового пояса (например, Asia/Yekaterinburg).</param>
        /// <returns>Местное время. Если пояс не найден в системе, возвращается время сервера.</returns>
        public static DateTime LocalNow(string timezoneId)
        {
            try
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById(timezoneId);
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
            }
            catch (TimeZoneNotFoundException)
            {
                return DateTime.Now;
            }
            catch (InvalidTimeZoneException)
            {
                return DateTime.Now;
            }
        }
    }
}
