namespace WordPuzzle
{
    internal static class ReminderHours
    {
        // Morning 05–10, midday 11–13, afternoon 14–17, evening/night 18–04.
        static readonly int[] DefaultHours = { 9, 12, 15, 20 };

        internal static (int First, int Second) Choose(int[] visits)
        {
            var preferred = (int[])DefaultHours.Clone();
            var totals = new int[preferred.Length];
            if (visits != null)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    if (visits[hour] == 0)
                        continue;

                    int period = PeriodOf(hour);
                    totals[period] += visits[hour];
                    if (visits[hour] > visits[preferred[period]])
                        preferred[period] = hour;
                }
            }

            int first = MostActive(totals, -1);
            if (first < 0)
                return (9, 20);

            int second = MostActive(totals, first);
            if (second < 0)
                second = (first + 2) % preferred.Length;

            int a = preferred[first];
            int b = preferred[second];
            return a < b ? (a, b) : (b, a);
        }

        static int MostActive(int[] totals, int excluded)
        {
            int best = -1;
            for (int period = 0; period < totals.Length; period++)
            {
                if (period != excluded && totals[period] > 0 &&
                    (best < 0 || totals[period] > totals[best]))
                    best = period;
            }
            return best;
        }

        static int PeriodOf(int hour)
        {
            if (hour >= 5 && hour < 11) return 0;
            if (hour >= 11 && hour < 14) return 1;
            if (hour >= 14 && hour < 18) return 2;
            return 3;
        }
    }
}
